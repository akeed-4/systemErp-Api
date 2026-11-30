using ERP.Core.DTOs.Accounting.Projects;
using ERP.Core.Models.Accounting.Projects;
using ERP.Core.DTOs.Shared;
using Microsoft.EntityFrameworkCore;
using ERP.Service.Services.Shared;
using A = ERP.Core.DTOs.Shared.ScreenAction;

namespace ERP.Service.Services.Accounting;

public sealed partial class ProjectService
{
    public async Task<List<ProjectCertificateDto>> CertificatesAsync(Guid id, CancellationToken ct = default)
    {
        await EnsureProjectExistsAsync(id, ct);
        var certs = await _db.Set<ProgressCertificate>().AsNoTracking().Where(c => c.ProjectId == id)
            .OrderByDescending(c => c.SequenceNumber).ToListAsync(ct);
        return certs.Select(ToCertificateDto).ToList();
    }

    public async Task<ProjectCertificateDto> GetCertificateAsync(Guid id, Guid certificateId, CancellationToken ct = default)
    {
        var cert = await _db.Set<ProgressCertificate>().AsNoTracking()
            .Include(c => c.Items).Include(c => c.Deductions)
            .FirstOrDefaultAsync(c => c.ProjectId == id && c.Id == certificateId, ct)
            ?? throw new NotFoundException("Certificate not found.");
        return ToCertificateDto(cert);
    }

    public Task<ProjectCertificateDto> CreateCertificateAsync(Guid id, SaveCertificateDto dto, CancellationToken ct = default)
        => _tx.RunAsync(async token =>
        {
            var project = await LoadProjectAsync(id, token); EnsureProjectEditable(project);
            if (await _db.Set<ProgressCertificate>().AnyAsync(c => c.ProjectId == id &&
                (c.Status == ProjectCertificateStatuses.Draft || c.Status == ProjectCertificateStatuses.Submitted || c.Status == ProjectCertificateStatuses.UnderReview || c.Status == ProjectCertificateStatuses.Returned), token))
                throw new ConflictException("This project already has an open certificate.");
            var settings = await CurrentSettingsAsync(id, token);
            var cert = new ProgressCertificate
            {
                ProjectId = id, SequenceNumber = (await _db.Set<ProgressCertificate>().Where(c => c.ProjectId == id).Select(c => (int?)c.SequenceNumber).MaxAsync(token) ?? 0) + 1,
                CertificateNumber = await _numbers.NextAsync(CertificateNumberKey, "PC-", token), CertificateDate = dto.CertificateDate == default ? DateTime.Today : dto.CertificateDate.Date,
                PeriodFrom = dto.PeriodFrom?.Date, PeriodTo = dto.PeriodTo?.Date, Status = ProjectCertificateStatuses.Draft,
                SettingsVersionNumber = settings.VersionNumber, Notes = Clean(dto.Notes), Version = Guid.NewGuid()
            };
            _db.Add(cert); await ReplaceCertificateLinesAsync(cert, dto, settings, token); await _db.SaveChangesAsync(token);
            return await GetCertificateAsync(id, cert.Id, token);
        }, ct);

    public Task<ProjectCertificateDto> UpdateCertificateAsync(Guid id, Guid certificateId, SaveCertificateDto dto, CancellationToken ct = default)
        => _tx.RunAsync(async token =>
        {
            var cert = await _db.Set<ProgressCertificate>().Include(c => c.Items).Include(c => c.Deductions)
                .FirstOrDefaultAsync(c => c.ProjectId == id && c.Id == certificateId, token) ?? throw new NotFoundException("Certificate not found.");
            if (cert.Status is not (ProjectCertificateStatuses.Draft or ProjectCertificateStatuses.Returned)) throw new ConflictException("Only draft or returned certificates can be edited.");
            var settings = await SettingsVersionAsync(id, cert.SettingsVersionNumber, token);
            cert.CertificateDate = dto.CertificateDate == default ? cert.CertificateDate : dto.CertificateDate.Date;
            cert.PeriodFrom = dto.PeriodFrom?.Date; cert.PeriodTo = dto.PeriodTo?.Date; cert.Notes = Clean(dto.Notes); cert.ReturnNote = null; cert.Version = Guid.NewGuid();
            await ReplaceCertificateLinesAsync(cert, dto, settings, token); await _db.SaveChangesAsync(token);
            return await GetCertificateAsync(id, certificateId, token);
        }, ct);

    public Task<ProjectCertificateDto> SubmitCertificateAsync(Guid id, Guid certificateId, CancellationToken ct = default)
        => TransitionAsync(id, certificateId, new[] { ProjectCertificateStatuses.Draft, ProjectCertificateStatuses.Returned }, ProjectCertificateStatuses.Submitted, null, ct);
    public Task<ProjectCertificateDto> ReviewCertificateAsync(Guid id, Guid certificateId, CancellationToken ct = default)
        => TransitionAsync(id, certificateId, ProjectCertificateStatuses.Submitted, ProjectCertificateStatuses.UnderReview, null, ct);
    public Task<ProjectCertificateDto> ReturnCertificateAsync(Guid id, Guid certificateId, CertificateActionDto dto, CancellationToken ct = default)
        => TransitionAsync(id, certificateId, new[] { ProjectCertificateStatuses.Submitted, ProjectCertificateStatuses.UnderReview }, ProjectCertificateStatuses.Returned, dto.Note, ct);
    public Task<ProjectCertificateDto> ApproveCertificateAsync(Guid id, Guid certificateId, CancellationToken ct = default)
        => TransitionAsync(id, certificateId, ProjectCertificateStatuses.UnderReview, ProjectCertificateStatuses.Approved, null, ct);
    public Task<ProjectCertificateDto> RejectCertificateAsync(Guid id, Guid certificateId, CertificateActionDto dto, CancellationToken ct = default)
        => TransitionAsync(id, certificateId, new[] { ProjectCertificateStatuses.Submitted, ProjectCertificateStatuses.UnderReview }, ProjectCertificateStatuses.Rejected, dto.Note, ct);

    private Task<ProjectCertificateDto> TransitionAsync(Guid projectId, Guid certId, string from, string to, string? note, CancellationToken ct)
        => TransitionAsync(projectId, certId, new[] { from }, to, note, ct);

    private Task<ProjectCertificateDto> TransitionAsync(Guid projectId, Guid certId, string[] from, string to, string? note, CancellationToken ct)
        => _tx.RunAsync(async token =>
        {
            var cert = await _db.Set<ProgressCertificate>().Include(c => c.Items).Include(c => c.Deductions)
                .FirstOrDefaultAsync(c => c.ProjectId == projectId && c.Id == certId, token) ?? throw new NotFoundException("Certificate not found.");
            if (!from.Contains(cert.Status, StringComparer.Ordinal)) throw new ConflictException($"Certificate cannot move from {cert.Status} to {to}.");
            if ((to is ProjectCertificateStatuses.Submitted or ProjectCertificateStatuses.UnderReview or ProjectCertificateStatuses.Approved) && cert.Items.Count == 0)
                throw new ValidationFailedException("A certificate must contain measured work before submission.");
            var prior = cert.Status; cert.Status = to; cert.Version = Guid.NewGuid();
            if (to == ProjectCertificateStatuses.Submitted) { cert.SubmittedAt = DateTime.UtcNow; cert.SubmittedByUserId = _user.UserId; }
            if (to == ProjectCertificateStatuses.UnderReview) { cert.ReviewedAt = DateTime.UtcNow; cert.ReviewedByUserId = _user.UserId; }
            if (to == ProjectCertificateStatuses.Approved) { cert.ApprovedAt = DateTime.UtcNow; cert.ApprovedByUserId = _user.UserId; }
            if (to == ProjectCertificateStatuses.Returned) cert.ReturnNote = string.IsNullOrWhiteSpace(note) ? throw new ValidationFailedException("A return reason is required.") : note.Trim();
            _db.Add(new ProjectCertificateTransition { CertificateId = cert.Id, FromStatus = prior, ToStatus = to, UserId = _user.UserId, UserName = UserName, At = DateTime.UtcNow, Note = Clean(note) });
            await _db.SaveChangesAsync(token); await _audit.LogAsync("PROJECT_CERTIFICATE_" + to.ToUpperInvariant(), nameof(ProgressCertificate), cert.Id.ToString(), cert.CertificateNumber, token);
            return await GetCertificateAsync(projectId, certId, token);
        }, ct);

    private async Task ReplaceCertificateLinesAsync(ProgressCertificate cert, SaveCertificateDto dto, ProjectFinancialSettings settings, CancellationToken ct)
    {
        if (dto.Items.Select(i => i.ProjectItemId).Distinct().Count() != dto.Items.Count) throw new ValidationFailedException("Certificate lines must be unique.");
        if (dto.PeriodFrom.HasValue && dto.PeriodTo.HasValue && dto.PeriodFrom.Value.Date > dto.PeriodTo.Value.Date) throw new ValidationFailedException("Certificate period is invalid.");
        _db.RemoveRange(cert.Items); _db.RemoveRange(cert.Deductions); cert.Items.Clear(); cert.Deductions.Clear();
        var projectItems = await _db.Set<ProjectItem>().Where(i => i.ProjectId == cert.ProjectId && i.IsActive && dto.Items.Select(x => x.ProjectItemId).Contains(i.Id)).ToListAsync(ct);
        if (projectItems.Count != dto.Items.Count) throw new ValidationFailedException("One or more selected project items are unavailable.");
        decimal previousTotal = 0, currentTotal = 0, vatTotal = 0;
        foreach (var input in dto.Items)
        {
            var item = projectItems.Single(i => i.Id == input.ProjectItemId);
            var previousQuantity = await _db.Set<ProgressCertificateItem>().Where(i => i.ProjectItemId == item.Id && i.CertificateId != cert.Id)
                .Where(i => _db.Set<ProgressCertificate>().Any(c => c.Id == i.CertificateId && (c.Status == ProjectCertificateStatuses.Approved || c.Status == ProjectCertificateStatuses.Invoiced)))
                .SumAsync(i => (decimal?)i.CurrentQuantity, ct) ?? 0m;
            var currentQuantity = input.CurrentQuantity;
            if (currentQuantity <= 0) throw new ValidationFailedException("Measured quantities must be positive.");
            var cap = item.MeasurementMethod == ProjectMeasurementMethods.Percent ? 100m : item.MeasurementMethod == ProjectMeasurementMethods.LumpSum ? 1m : item.ContractQuantity;
            if (previousQuantity + currentQuantity > cap) throw new ValidationFailedException($"Measured quantity exceeds the contracted amount for line {item.LineNumber}.");
            var prevAmt = Amount(item, previousQuantity); var currAmt = Amount(item, currentQuantity); var cumAmt = Round(prevAmt + currAmt);
            var vat = item.VatCategory == "standard" ? Round(currAmt * item.VatRate / 100m) : 0m;
            cert.Items.Add(new ProgressCertificateItem { ProjectItemId = item.Id, Code = item.Code, Description = item.Description, Unit = item.Unit, MeasurementMethod = item.MeasurementMethod,
                ContractQuantity = cap, UnitPrice = item.UnitPrice, PreviousQuantity = previousQuantity, CurrentQuantity = currentQuantity, CumulativeQuantity = previousQuantity + currentQuantity,
                PreviousAmount = prevAmt, CurrentAmount = currAmt, CumulativeAmount = cumAmt, CompletionPercent = cap > 0 ? Math.Min(100m, (previousQuantity + currentQuantity) / cap * 100m) : 0,
                VatRate = item.VatRate, VatCategory = item.VatCategory, VatAmount = vat });
            previousTotal += prevAmt; currentTotal += currAmt; vatTotal += vat;
        }
        var rules = await _db.Set<ProjectDeductionRule>().Where(r => r.SettingsId == settings.Id && r.IsEnabled).ToListAsync(ct);
        foreach (var rule in rules)
        {
            var basis = rule.CalculationBasis switch { "current_work" => currentTotal, "cumulative_work" => previousTotal + currentTotal, "taxable_amount" => currentTotal, "total_with_vat" => currentTotal + vatTotal, "contract_value" => (await LoadProjectAsync(cert.ProjectId, ct)).ContractValue, _ => 0m };
            var amount = rule.CalculationMode == "fixed" ? rule.FixedAmount : Round(basis * rule.Rate / 100m);
            if (rule.MaximumAmount.HasValue) amount = Math.Min(amount, rule.MaximumAmount.Value);
            if (rule.MaximumPercent.HasValue) amount = Math.Min(amount, Round(currentTotal * rule.MaximumPercent.Value / 100m));
            if (amount <= 0) continue;
            cert.Deductions.Add(new ProgressCertificateDeduction { Type = rule.Type, Description = rule.Type, CalculationBasis = rule.CalculationBasis, BasisAmount = basis, Rate = rule.Rate, Amount = amount, AccountId = rule.AccountId, TaxTreatment = rule.TaxTreatment });
        }
        if (dto.ManualDeductions.Count > 0)
        {
            await _permissions.AuthorizeRecordAsync(ManualDeductionPermission, A.Approve, ScopedRecordTypes.ProjectKey, cert.ProjectId, ct: ct);
            foreach (var d in dto.ManualDeductions)
            {
                if (!ProjectDeductionTypes.All.Contains(d.Type, StringComparer.Ordinal) || d.Amount <= 0 || string.IsNullOrWhiteSpace(d.Description) || string.IsNullOrWhiteSpace(d.ManualReason)) throw new ValidationFailedException("Manual deductions require a valid type, positive amount, description and reason.");
                cert.Deductions.Add(new ProgressCertificateDeduction { Type = d.Type, Description = d.Description.Trim(), CalculationBasis = "manual", BasisAmount = currentTotal, Amount = Round(d.Amount), TaxTreatment = "after_tax", ManualReason = d.ManualReason.Trim(), EnteredByUserId = _user.UserId });
            }
        }
        cert.PreviousWorkValue = Round(previousTotal); cert.CurrentWorkValue = Round(currentTotal); cert.CumulativeWorkValue = Round(previousTotal + currentTotal);
        cert.TaxableAmount = Round(currentTotal); cert.VatAmount = Round(vatTotal); cert.TotalWithVat = Round(currentTotal + vatTotal);
        cert.TotalDeductions = Round(cert.Deductions.Sum(d => d.Amount)); cert.NetPayable = Round(Math.Max(0, cert.TotalWithVat - cert.TotalDeductions));
        cert.VatRate = cert.TaxableAmount == 0 ? 0 : Round(cert.VatAmount / cert.TaxableAmount * 100m);
    }

    private async Task<ProjectFinancialSettings> CurrentSettingsAsync(Guid projectId, CancellationToken ct)
        => await _db.Set<ProjectFinancialSettings>().Include(s => s.DeductionRules).Where(s => s.ProjectId == projectId).OrderByDescending(s => s.VersionNumber).FirstOrDefaultAsync(ct)
           ?? throw new ValidationFailedException("Configure project financial settings before creating certificates.");
    private async Task<ProjectFinancialSettings> SettingsVersionAsync(Guid projectId, int version, CancellationToken ct)
        => await _db.Set<ProjectFinancialSettings>().Include(s => s.DeductionRules).FirstOrDefaultAsync(s => s.ProjectId == projectId && s.VersionNumber == version, ct)
           ?? throw new ConflictException("The financial settings version used by this certificate is unavailable.");
    private static decimal Amount(ProjectItem item, decimal quantity) => Round(item.MeasurementMethod switch
    {
        ProjectMeasurementMethods.Quantity => quantity * item.UnitPrice,
        ProjectMeasurementMethods.Percent => item.ContractAmount * quantity / 100m,
        ProjectMeasurementMethods.LumpSum => item.ContractAmount * quantity,
        _ => throw new ValidationFailedException("Unsupported measurement method.")
    });
    private static ProjectCertificateDto ToCertificateDto(ProgressCertificate c) => new()
    {
        Id = c.Id, SequenceNumber = c.SequenceNumber, CertificateNumber = c.CertificateNumber, CertificateDate = c.CertificateDate, PeriodFrom = c.PeriodFrom, PeriodTo = c.PeriodTo,
        Status = c.Status, SettingsVersionNumber = c.SettingsVersionNumber, PreviousWorkValue = c.PreviousWorkValue, CurrentWorkValue = c.CurrentWorkValue, CumulativeWorkValue = c.CumulativeWorkValue,
        TaxableAmount = c.TaxableAmount, VatRate = c.VatRate, VatAmount = c.VatAmount, TotalWithVat = c.TotalWithVat, TotalDeductions = c.TotalDeductions, NetPayable = c.NetPayable,
        InvoiceId = c.InvoiceId, InvoiceNumber = c.InvoiceNumber, Notes = c.Notes, ReturnNote = c.ReturnNote,
        Items = c.Items.Select(i => new ProgressCertificateItemDto { ProjectItemId = i.ProjectItemId, Code = i.Code, Description = i.Description, Unit = i.Unit, ContractQuantity = i.ContractQuantity,
            UnitPrice = i.UnitPrice, PreviousQuantity = i.PreviousQuantity, CurrentQuantity = i.CurrentQuantity, CumulativeQuantity = i.CumulativeQuantity, PreviousAmount = i.PreviousAmount,
            CurrentAmount = i.CurrentAmount, CumulativeAmount = i.CumulativeAmount, CompletionPercent = i.CompletionPercent, VatRate = i.VatRate, VatCategory = i.VatCategory, VatAmount = i.VatAmount }).ToList(),
        Deductions = c.Deductions.Select(d => new ProgressCertificateDeductionDto { Type = d.Type, Description = d.Description, BasisAmount = d.BasisAmount, Rate = d.Rate, Amount = d.Amount, TaxTreatment = d.TaxTreatment, ManualReason = d.ManualReason }).ToList()
    };
}
