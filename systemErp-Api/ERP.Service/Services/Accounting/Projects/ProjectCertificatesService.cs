using ERP.Core.DTOs.Accounting.Projects;
using ERP.Core.Models.Accounting.Projects;
using ERP.Core.DTOs.Shared;
using Microsoft.EntityFrameworkCore;
using ERP.Service.Services.Shared;
using A = ERP.Core.DTOs.Shared.ScreenAction;

namespace ERP.Service.Services.Accounting;

/// <summary>
/// المستخلص: القياس والحساب ودورة المراجعة والاعتماد.
/// <list type="bullet">
/// <item>استرداد الدفعة المقدمة (قاعدة advance_recovery) قبل الضريبة: يُخصم من صافي أسطر نسبة ضريبة الدفعة، فالضريبة على الصافي بعده
/// (ضريبة الدفعة حُصّلت في فاتورتها). يُوزَّع على الدفعات المفوترة بالأقدم، ولا يتجاوز المتبقي منها بعد استرداد المستخلصات المعتمدة.</item>
/// <item>بقية الاستقطاعات بعد الضريبة: تُقتطع من الإجمالي شامل الضريبة ولا تتجاوزه، فالصافي المستحق لا يكون سالباً.</item>
/// <item>الدورة حسب إصدار الإعدادات الذي حُسب به المستخلص: المراجعة والاعتماد كل منهما اختياري (تقديم ← مراجعة ← اعتماد).</item>
/// </list>
/// </summary>
public sealed partial class ProjectService
{
    private const string BeforeTax = "before_tax";

    public async Task<List<ProjectCertificateDto>> CertificatesAsync(Guid id, CancellationToken ct = default)
    {
        await EnsureProjectExistsAsync(id, ct);
        var certs = await _db.Set<ProgressCertificate>().AsNoTracking().Include(c => c.Deductions).Where(c => c.ProjectId == id)
            .OrderByDescending(c => c.SequenceNumber).ToListAsync(ct);
        return certs.Select(ToCertificateDto).ToList();
    }

    /// <summary>
    /// مستخلصات كل المشاريع المتاحة للمستخدم (نطاق المشاريع عبر الربط بجدولها) بأحدثها، مع رقم المشروع واسمه:
    /// شاشة «المستخلصات» في الصفحة الرئيسية لإدارة المشاريع.
    /// </summary>
    public async Task<List<ProjectCertificateDto>> AllCertificatesAsync(CancellationToken ct = default)
    {
        var rows = await (from c in _db.Set<ProgressCertificate>().AsNoTracking().Include(c => c.Deductions)
                          join p in _db.Set<Project>().AsNoTracking() on c.ProjectId equals p.Id
                          orderby c.CertificateDate descending, c.SequenceNumber descending
                          select new { c, p.Id, p.ProjectNumber, p.Name, p.NameEn }).ToListAsync(ct);
        return rows.Select(r =>
        {
            var dto = ToCertificateDto(r.c);
            dto.ProjectId = r.Id; dto.ProjectNumber = r.ProjectNumber; dto.ProjectName = r.Name; dto.ProjectNameEn = r.NameEn;
            return dto;
        }).ToList();
    }

    public async Task<ProjectCertificateDto> GetCertificateAsync(Guid id, Guid certificateId, CancellationToken ct = default)
    {
        var cert = await _db.Set<ProgressCertificate>().AsNoTracking()
            .Include(c => c.Items).Include(c => c.Deductions)
            .FirstOrDefaultAsync(c => c.ProjectId == id && c.Id == certificateId, ct)
            ?? throw new NotFoundException("Certificate not found.");
        var dto = ToCertificateDto(cert);
        var flow = await _db.Set<ProjectFinancialSettings>().AsNoTracking()
            .Where(s => s.ProjectId == id && s.VersionNumber == cert.SettingsVersionNumber)
            .Select(s => new { s.RequireCertificateReview, s.RequireCertificateApproval }).FirstOrDefaultAsync(ct);
        if (flow != null) { dto.RequiresReview = flow.RequireCertificateReview; dto.RequiresApproval = flow.RequireCertificateApproval; }
        return dto;
    }

    public Task<ProjectCertificateDto> CreateCertificateAsync(Guid id, SaveCertificateDto dto, CancellationToken ct = default)
        => _tx.RunAsync(async token =>
        {
            var project = await LoadProjectAsync(id, token); EnsureProjectEditable(project);
            if (await _db.Set<ProgressCertificate>().AnyAsync(c => c.ProjectId == id &&
                (c.Status == ProjectCertificateStatuses.Draft || c.Status == ProjectCertificateStatuses.Submitted || c.Status == ProjectCertificateStatuses.UnderReview || c.Status == ProjectCertificateStatuses.Returned), token))
                throw new ConflictException("This project already has an open certificate.");
            // مشروع سابق للتأسيس الآلي: يُنشأ إعداده الافتراضي وحساباته الآن
            var settings = await EnsureDefaultSettingsAsync(project, token);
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

    // الدورة: التقديم يذهب للمراجعة إن لزمت، وإلا للاعتماد، وإلا يُعتمد مباشرة. المراجعة تنتهي بالاعتماد إن لم يلزم اعتماد مستقل.
    private static readonly string[] Editable = { ProjectCertificateStatuses.Draft, ProjectCertificateStatuses.Returned };
    private static readonly string[] Pending = { ProjectCertificateStatuses.Submitted, ProjectCertificateStatuses.UnderReview };

    public Task<ProjectCertificateDto> SubmitCertificateAsync(Guid id, Guid certificateId, CancellationToken ct = default)
        => TransitionAsync(id, certificateId, "submit", s => (Editable,
            s.RequireCertificateReview || s.RequireCertificateApproval ? ProjectCertificateStatuses.Submitted : ProjectCertificateStatuses.Approved), null, ct);

    public Task<ProjectCertificateDto> ReviewCertificateAsync(Guid id, Guid certificateId, CancellationToken ct = default)
        => TransitionAsync(id, certificateId, "review", s => s.RequireCertificateReview
            ? (new[] { ProjectCertificateStatuses.Submitted }, s.RequireCertificateApproval ? ProjectCertificateStatuses.UnderReview : ProjectCertificateStatuses.Approved)
            : throw new ConflictException("This certificate does not require a review step."), null, ct);

    public Task<ProjectCertificateDto> ApproveCertificateAsync(Guid id, Guid certificateId, CancellationToken ct = default)
        => TransitionAsync(id, certificateId, "approve", s => s.RequireCertificateApproval
            ? (new[] { s.RequireCertificateReview ? ProjectCertificateStatuses.UnderReview : ProjectCertificateStatuses.Submitted }, ProjectCertificateStatuses.Approved)
            : throw new ConflictException("This certificate is approved by its review; no separate approval step."), null, ct);

    public Task<ProjectCertificateDto> ReturnCertificateAsync(Guid id, Guid certificateId, CertificateActionDto dto, CancellationToken ct = default)
        => TransitionAsync(id, certificateId, "return", _ => (Pending, ProjectCertificateStatuses.Returned), dto.Note, ct);

    public Task<ProjectCertificateDto> RejectCertificateAsync(Guid id, Guid certificateId, CertificateActionDto dto, CancellationToken ct = default)
        => TransitionAsync(id, certificateId, "reject", _ => (Pending, ProjectCertificateStatuses.Rejected), dto.Note, ct);

    private Task<ProjectCertificateDto> TransitionAsync(Guid projectId, Guid certId, string action,
        Func<ProjectFinancialSettings, (string[] From, string To)> rule, string? note, CancellationToken ct)
        => _tx.RunAsync(async token =>
        {
            var cert = await _db.Set<ProgressCertificate>().Include(c => c.Items).Include(c => c.Deductions)
                .FirstOrDefaultAsync(c => c.ProjectId == projectId && c.Id == certId, token) ?? throw new NotFoundException("Certificate not found.");
            var settings = await SettingsVersionAsync(projectId, cert.SettingsVersionNumber, token);
            var (from, to) = rule(settings);
            if (!from.Contains(cert.Status, StringComparer.Ordinal)) throw new ConflictException($"Certificate cannot move from {cert.Status} to {to}.");
            if ((to is ProjectCertificateStatuses.Submitted or ProjectCertificateStatuses.UnderReview or ProjectCertificateStatuses.Approved) && cert.Items.Count == 0)
                throw new ValidationFailedException("A certificate must contain measured work before submission.");
            if ((action is "return" or "reject") && string.IsNullOrWhiteSpace(note))
                throw new ValidationFailedException(action == "return" ? "A return reason is required." : "A rejection reason is required.");
            var prior = cert.Status; cert.Status = to; cert.Version = Guid.NewGuid();
            var now = DateTime.UtcNow;
            if (action == "submit") { cert.SubmittedAt = now; cert.SubmittedByUserId = _user.UserId; }
            if (action == "review") { cert.ReviewedAt = now; cert.ReviewedByUserId = _user.UserId; }
            if (to == ProjectCertificateStatuses.Approved) { cert.ApprovedAt = now; cert.ApprovedByUserId = _user.UserId; }
            if (to == ProjectCertificateStatuses.Returned) cert.ReturnNote = note!.Trim();
            _db.Add(new ProjectCertificateTransition { CertificateId = cert.Id, FromStatus = prior, ToStatus = to, UserId = _user.UserId, UserName = UserName, At = now, Note = Clean(note) });
            await _db.SaveChangesAsync(token); await _audit.LogAsync("PROJECT_CERTIFICATE_" + to.ToUpperInvariant(), nameof(ProgressCertificate), cert.Id.ToString(), cert.CertificateNumber, token);
            return await GetCertificateAsync(projectId, certId, token);
        }, ct);

    private async Task ReplaceCertificateLinesAsync(ProgressCertificate cert, SaveCertificateDto dto, ProjectFinancialSettings settings, CancellationToken ct)
    {
        if (dto.Items.Select(i => i.ProjectItemId).Distinct().Count() != dto.Items.Count) throw new ValidationFailedException("Certificate lines must be unique.");
        if (dto.PeriodFrom.HasValue && dto.PeriodTo.HasValue && dto.PeriodFrom.Value.Date > dto.PeriodTo.Value.Date) throw new ValidationFailedException("Certificate period is invalid.");
        _db.RemoveRange(cert.Items); _db.RemoveRange(cert.Deductions); cert.Items.Clear(); cert.Deductions.Clear();
        var itemIds = dto.Items.Select(x => x.ProjectItemId).ToList();
        var projectItems = await _db.Set<ProjectItem>().Where(i => i.ProjectId == cert.ProjectId && i.IsActive && itemIds.Contains(i.Id)).ToListAsync(ct);
        if (projectItems.Count != dto.Items.Count) throw new ValidationFailedException("One or more selected project items are unavailable.");
        decimal previousTotal = 0, currentTotal = 0;
        // صافي الأعمال لكل فئة ونسبة ضريبة: عليه تُحسب الضريبة كما ستحسبها فاتورة المستخلص (سطر لكل مجموعة)
        var groups = new Dictionary<(string Category, decimal Rate), decimal>();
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
            var key = VatGroup(item.VatCategory, item.VatRate);
            groups[key] = groups.GetValueOrDefault(key) + currAmt;
            previousTotal += prevAmt; currentTotal += currAmt;
        }

        var rules = await _db.Set<ProjectDeductionRule>().Where(r => r.SettingsId == settings.Id && r.IsEnabled).ToListAsync(ct);
        var contractValue = await _db.Set<Project>().Where(p => p.Id == cert.ProjectId).Select(p => p.ContractValue).FirstAsync(ct);
        decimal Basis(string kind, decimal taxableNow, decimal withVat) => kind switch
        {
            "current_work" => currentTotal, "cumulative_work" => previousTotal + currentTotal, "taxable_amount" => taxableNow,
            "total_with_vat" => withVat, "contract_value" => contractValue, _ => 0m,
        };
        decimal RuleAmount(ProjectDeductionRule r, decimal on)
        {
            var value = r.CalculationMode == "fixed" ? r.FixedAmount : Round(on * r.Rate / 100m);
            if (r.MaximumAmount.HasValue) value = Math.Min(value, r.MaximumAmount.Value);
            if (r.MaximumPercent.HasValue) value = Math.Min(value, Round(currentTotal * r.MaximumPercent.Value / 100m));
            return Math.Max(0m, value);
        }

        // استرداد الدفعة المقدمة قبل الضريبة: من أسطر نسبة ضريبة الدفعة، وبما بقي من كل دفعة مفوترة (الأقدم أولاً)
        if (rules.FirstOrDefault(r => r.Type == ProjectDeductionTypes.AdvanceRecovery) is { } recoveryRule)
        {
            var basis = Basis(recoveryRule.CalculationBasis, currentTotal, currentTotal + VatOf(groups));
            var target = RuleAmount(recoveryRule, basis);
            foreach (var (advance, open) in await OutstandingAdvancesAsync(cert.ProjectId, cert.Id, ct))
            {
                if (target <= 0) break;
                var key = VatGroup("standard", AdvanceVatRate(advance));
                var take = Round(Math.Min(Math.Min(target, open), groups.GetValueOrDefault(key)));
                if (take <= 0) continue;
                groups[key] -= take; target -= take;
                cert.Deductions.Add(new ProgressCertificateDeduction
                {
                    Type = ProjectDeductionTypes.AdvanceRecovery, AdvanceId = advance.Id, Description = advance.AdvanceNumber,
                    CalculationBasis = recoveryRule.CalculationBasis, BasisAmount = basis, Rate = recoveryRule.Rate, Amount = take,
                    AccountId = recoveryRule.AccountId, TaxTreatment = BeforeTax,
                });
            }
        }

        var taxable = Round(groups.Values.Sum());
        var vatTotal = VatOf(groups);
        var totalWithVat = Round(taxable + vatTotal);
        decimal settled = 0;
        // بقية الاستقطاعات من الإجمالي شامل الضريبة، ولا تتجاوز ما بقي منه
        foreach (var rule in rules.Where(r => r.Type != ProjectDeductionTypes.AdvanceRecovery).OrderBy(r => r.Type, StringComparer.Ordinal))
        {
            var basis = Basis(rule.CalculationBasis, taxable, totalWithVat);
            var amount = Math.Min(RuleAmount(rule, basis), totalWithVat - settled);
            if (amount <= 0) continue;
            settled += amount;
            cert.Deductions.Add(new ProgressCertificateDeduction { Type = rule.Type, Description = rule.Type, CalculationBasis = rule.CalculationBasis, BasisAmount = basis, Rate = rule.Rate, Amount = amount, AccountId = rule.AccountId, TaxTreatment = rule.TaxTreatment });
        }
        if (dto.ManualDeductions.Count > 0)
        {
            await _permissions.AuthorizeRecordAsync(ManualDeductionPermission, A.Approve, ScopedRecordTypes.ProjectKey, cert.ProjectId, ct: ct);
            foreach (var d in dto.ManualDeductions)
            {
                if (!ProjectDeductionTypes.All.Contains(d.Type, StringComparer.Ordinal) || d.Amount <= 0 || string.IsNullOrWhiteSpace(d.Description) || string.IsNullOrWhiteSpace(d.ManualReason)) throw new ValidationFailedException("Manual deductions require a valid type, positive amount, description and reason.");
                if (d.Type == ProjectDeductionTypes.AdvanceRecovery) throw new ValidationFailedException("Advance recovery is calculated from the project settings and cannot be entered manually.");
                var amount = Round(d.Amount);
                if (settled + amount > totalWithVat) throw new ValidationFailedException("Deductions cannot exceed the certificate total including VAT.");
                settled += amount;
                // الاستقطاع اليدوي على حساب قاعدة نوعه في الإعدادات (حساب المشروع الآلي)
                var account = await _db.Set<ProjectDeductionRule>().Where(r => r.SettingsId == settings.Id && r.Type == d.Type).Select(r => r.AccountId).FirstOrDefaultAsync(ct);
                cert.Deductions.Add(new ProgressCertificateDeduction { Type = d.Type, Description = d.Description.Trim(), CalculationBasis = "manual", BasisAmount = currentTotal, Amount = amount, AccountId = account, TaxTreatment = "after_tax", ManualReason = d.ManualReason.Trim(), EnteredByUserId = _user.UserId });
            }
        }
        cert.PreviousWorkValue = Round(previousTotal); cert.CurrentWorkValue = Round(currentTotal); cert.CumulativeWorkValue = Round(previousTotal + currentTotal);
        cert.TaxableAmount = taxable; cert.VatAmount = vatTotal; cert.TotalWithVat = totalWithVat;
        cert.TotalDeductions = Round(settled); cert.NetPayable = Round(totalWithVat - settled);
        cert.VatRate = cert.TaxableAmount == 0 ? 0 : Round(cert.VatAmount / cert.TaxableAmount * 100m);
    }

    /// <summary>الدفعات المفوترة بما بقي منها قبل الضريبة بعد استرداد المستخلصات المعتمدة والمفوترة (غير المستخلص الحالي)، الأقدم أولاً.</summary>
    private async Task<List<(ProjectAdvance Advance, decimal Open)>> OutstandingAdvancesAsync(Guid projectId, Guid excludeCertificateId, CancellationToken ct)
    {
        var advances = await _db.Set<ProjectAdvance>().AsNoTracking()
            .Where(a => a.ProjectId == projectId && a.Status == ProjectAdvanceStatuses.Invoiced)
            .OrderBy(a => a.AdvanceDate).ThenBy(a => a.AdvanceNumber).ToListAsync(ct);
        if (advances.Count == 0) return new();
        var used = await RecoveredByAdvanceAsync(advances.Select(a => a.Id).ToList(), excludeCertificateId, includeApproved: true, ct);
        return advances.Select(a => (a, Math.Max(0m, a.AmountBeforeVat - used.GetValueOrDefault(a.Id)))).Where(x => x.Item2 > 0).ToList();
    }

    /// <summary>المسترد من كل دفعة (قبل الضريبة) في المستخلصات المفوترة، ومعها المعتمدة غير المفوترة عند الحجز.</summary>
    private async Task<Dictionary<Guid, decimal>> RecoveredByAdvanceAsync(List<Guid> advanceIds, Guid? excludeCertificateId, bool includeApproved, CancellationToken ct)
        => await _db.Set<ProgressCertificateDeduction>().AsNoTracking()
            .Where(d => d.Type == ProjectDeductionTypes.AdvanceRecovery && d.AdvanceId != null && advanceIds.Contains(d.AdvanceId.Value)
                && (excludeCertificateId == null || d.CertificateId != excludeCertificateId)
                && _db.Set<ProgressCertificate>().Any(c => c.Id == d.CertificateId
                    && (c.Status == ProjectCertificateStatuses.Invoiced || (includeApproved && c.Status == ProjectCertificateStatuses.Approved))))
            .GroupBy(d => d.AdvanceId!.Value)
            .Select(g => new { Id = g.Key, Amount = g.Sum(d => d.Amount) })
            .ToDictionaryAsync(x => x.Id, x => x.Amount, ct);

    /// <summary>نسبة ضريبة الدفعة كما فُوترت (ضريبتها ÷ صافيها).</summary>
    private static decimal AdvanceVatRate(ProjectAdvance a) => a.AmountBeforeVat > 0 ? Math.Round(a.VatAmount * 100m / a.AmountBeforeVat, 2) : 0m;
    private static (string Category, decimal Rate) VatGroup(string category, decimal rate) => (category, category == "standard" ? decimal.Round(rate, 2) : 0m);
    private static decimal VatOf(Dictionary<(string Category, decimal Rate), decimal> groups)
        => groups.Where(g => g.Key.Category == "standard").Sum(g => Round(g.Value * g.Key.Rate / 100m));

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
        AdvanceRecovery = c.Deductions.Where(d => d.Type == ProjectDeductionTypes.AdvanceRecovery).Sum(d => d.Amount),
        Items = c.Items.Select(i => new ProgressCertificateItemDto { ProjectItemId = i.ProjectItemId, Code = i.Code, Description = i.Description, Unit = i.Unit, ContractQuantity = i.ContractQuantity,
            UnitPrice = i.UnitPrice, PreviousQuantity = i.PreviousQuantity, CurrentQuantity = i.CurrentQuantity, CumulativeQuantity = i.CumulativeQuantity, PreviousAmount = i.PreviousAmount,
            CurrentAmount = i.CurrentAmount, CumulativeAmount = i.CumulativeAmount, CompletionPercent = i.CompletionPercent, VatRate = i.VatRate, VatCategory = i.VatCategory, VatAmount = i.VatAmount }).ToList(),
        Deductions = c.Deductions.Select(d => new ProgressCertificateDeductionDto { Type = d.Type, Description = d.Description, BasisAmount = d.BasisAmount, Rate = d.Rate, Amount = d.Amount, TaxTreatment = d.TaxTreatment, ManualReason = d.ManualReason }).ToList()
    };
}
