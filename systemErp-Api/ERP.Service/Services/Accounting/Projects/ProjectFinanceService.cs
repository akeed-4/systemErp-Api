using ERP.Core.DTOs.Accounting.Projects;
using ERP.Core.Models.Accounting.Projects;
using ERP.Core.Models.Shared;
using Microsoft.EntityFrameworkCore;

namespace ERP.Service.Services.Accounting;

public sealed partial class ProjectService
{
    public async Task<List<ProjectAdvanceDto>> AdvancesAsync(Guid id, CancellationToken ct = default)
    {
        await EnsureProjectExistsAsync(id, ct);
        var advances = await _db.Set<ProjectAdvance>().AsNoTracking().Where(a => a.ProjectId == id).OrderBy(a => a.AdvanceDate).ToListAsync(ct);
        var invoiceIds = advances.Where(a => a.InvoiceId.HasValue).Select(a => a.InvoiceId!.Value).Distinct().ToList();
        var collected = await CollectedByInvoiceAsync(invoiceIds, ct);
        return advances.Select(a => ToAdvanceDto(a, a.InvoiceId is Guid invoiceId ? collected.GetValueOrDefault(invoiceId) : 0m)).ToList();
    }

    public Task<ProjectAdvanceDto> CreateAdvanceAsync(Guid id, SaveProjectAdvanceDto dto, CancellationToken ct = default)
        => _tx.RunAsync(async token =>
        {
            var project = await LoadProjectAsync(id, token);
            EnsureProjectEditable(project);
            var settings = await EnsureDefaultSettingsAsync(project, token);
            if (!settings.AdvanceEnabled) throw new ValidationFailedException("Advances are disabled in the project financial settings.");
            if (settings.DefaultVatRate is null) throw new ValidationFailedException("Configure the project VAT rate before adding an advance.");
            if (dto.AmountBeforeVat <= 0) throw new ValidationFailedException("Advance amount must be positive.");
            // سقف الدفعات من الإعدادات (نسبة من قيمة العقد أو مبلغ ثابت) على مجموع الدفعات غير الملغاة قبل الضريبة
            var cap = settings.AdvanceFixedAmount is > 0 ? settings.AdvanceFixedAmount.Value
                : settings.AdvancePercent is > 0 ? Round(project.ContractValue * settings.AdvancePercent.Value / 100m) : (decimal?)null;
            if (cap is decimal limit)
            {
                var used = await _db.Set<ProjectAdvance>().Where(a => a.ProjectId == id && a.Status != ProjectAdvanceStatuses.Cancelled)
                    .SumAsync(a => (decimal?)a.AmountBeforeVat, token) ?? 0m;
                if (used + Round(dto.AmountBeforeVat) > limit + 0.005m)
                    throw new ValidationFailedException($"Advances before VAT ({used + Round(dto.AmountBeforeVat):0.00}) would exceed the project advance limit ({limit:0.00}).");
            }
            var advance = new ProjectAdvance
            {
                ProjectId = id,
                AdvanceNumber = await _numbers.NextAsync(AdvanceNumberKey, "PA-", token),
                AdvanceDate = dto.AdvanceDate == default ? DateTime.Today : dto.AdvanceDate.Date,
                AmountBeforeVat = Round(dto.AmountBeforeVat),
                VatAmount = Round(dto.AmountBeforeVat * settings.DefaultVatRate.Value / 100m),
                TotalAmount = Round(dto.AmountBeforeVat + dto.AmountBeforeVat * settings.DefaultVatRate.Value / 100m),
                Status = ProjectAdvanceStatuses.Draft, Notes = Clean(dto.Notes),
            };
            _db.Add(advance);
            await _db.SaveChangesAsync(token);
            return ToAdvanceDto(advance, 0m);
        }, ct);

    public async Task<List<ProjectInvoiceDto>> InvoicesAsync(Guid id, CancellationToken ct = default)
    {
        await EnsureProjectExistsAsync(id, ct);
        var links = await _db.Set<ProjectInvoiceLink>().AsNoTracking().Where(l => l.ProjectId == id).OrderBy(l => l.LinkedAt).ToListAsync(ct);
        var ids = links.Select(l => l.InvoiceId).Distinct().ToList();
        var invoices = ids.Count == 0 ? new List<InvoiceBase>() : await _db.Set<InvoiceBase>().AsNoTracking().Where(i => ids.Contains(i.Id)).ToListAsync(ct);
        var collected = await CollectedByInvoiceAsync(ids, ct);
        // المتبقي من المصدر الواحد الذي يتحقق به السند (الجزء الآجل − التوزيعات − المرتجعات): فلا تعرض الشاشة مستحقاً يرفضه التحصيل
        var balances = ids.Count == 0 ? new Dictionary<Guid, InvoiceBalances.Balance>() : await InvoiceBalances.ForAsync(_db, ids, null, ct);
        return links.Join(invoices, l => l.InvoiceId, i => i.Id, (l, i) =>
        {
            var paid = collected.GetValueOrDefault(i.Id);
            var due = balances.TryGetValue(i.Id, out var b) ? b.AmountDue : Math.Max(0, i.GrandTotal - paid);
            return new ProjectInvoiceDto
            {
                Id = i.Id, InvoiceNumber = i.InvoiceNumber, IssueDate = i.IssueDate,
                Subtotal = i.Subtotal, VatTotal = i.VatTotal, GrandTotal = i.GrandTotal,
                CollectedAmount = paid, Balance = Math.Max(0, due), Status = i.Status, Purpose = l.Purpose,
            };
        }).ToList();
    }

    public async Task<List<ProjectCollectionDto>> CollectionsAsync(Guid id, CancellationToken ct = default)
    {
        await EnsureProjectExistsAsync(id, ct);
        var invoiceIds = await _db.Set<ProjectInvoiceLink>().AsNoTracking().Where(l => l.ProjectId == id).Select(l => l.InvoiceId).Distinct().ToListAsync(ct);
        if (invoiceIds.Count == 0) return new List<ProjectCollectionDto>();
        return await (from allocation in _db.Set<VoucherAllocation>().AsNoTracking()
                      join voucher in _db.Set<Voucher>().AsNoTracking() on allocation.VoucherId equals voucher.Id
                      join link in _db.Set<ProjectInvoiceLink>().AsNoTracking() on allocation.InvoiceId equals link.InvoiceId
                      where invoiceIds.Contains(allocation.InvoiceId) && link.ProjectId == id && voucher.Type == VoucherType.Receipt
                      orderby voucher.Date descending
                      select new ProjectCollectionDto
                      {
                          VoucherId = voucher.Id, VoucherNumber = voucher.VoucherNumber, InvoiceId = allocation.InvoiceId,
                          InvoiceNumber = allocation.InvoiceNumber, Date = voucher.Date, Amount = allocation.Amount,
                          PaymentMethod = voucher.PaymentMethod, ReceivedOrPaidBy = voucher.ReceivedOrPaidBy,
                      }).ToListAsync(ct);
    }

    public async Task<List<ProjectRetentionSettlement>> RetentionSettlementsAsync(Guid id, CancellationToken ct = default)
    {
        await EnsureProjectExistsAsync(id, ct);
        return await _db.Set<ProjectRetentionSettlement>().AsNoTracking().Where(s => s.ProjectId == id)
            .OrderBy(s => s.SettlementDate).ToListAsync(ct);
    }

    private static ProjectAdvanceDto ToAdvanceDto(ProjectAdvance a, decimal collected) => new()
    {
        Id = a.Id, AdvanceNumber = a.AdvanceNumber, AdvanceDate = a.AdvanceDate, AmountBeforeVat = a.AmountBeforeVat,
        VatAmount = a.VatAmount, TotalAmount = a.TotalAmount, InvoiceId = a.InvoiceId, InvoiceNumber = a.InvoiceNumber,
        CollectedAmount = collected, RecoveredAmount = a.RecoveredAmount, RefundedAmount = a.RefundedAmount,
        // المتبقي للاسترداد للمفوترة فقط: المسودة لم تُقيَّد، والملغاة لا أثر لها
        RemainingBalance = a.Status == ProjectAdvanceStatuses.Invoiced ? Math.Max(0, a.TotalAmount - a.RecoveredAmount - a.RefundedAmount) : 0m,
        Status = a.Status, Notes = a.Notes,
    };

    private static ProjectFinancialSettingsDto ToSettingsDto(ProjectFinancialSettings s, List<ProjectDeductionRule> rules) => new()
    {
        VersionNumber = s.VersionNumber, EffectiveAt = s.EffectiveAt, VatTreatment = s.VatTreatment, DefaultVatRate = s.DefaultVatRate,
        AdvanceEnabled = s.AdvanceEnabled, AdvancePercent = s.AdvancePercent, AdvanceFixedAmount = s.AdvanceFixedAmount,
        AdvanceRecoveryPercent = s.AdvanceRecoveryPercent, AdvanceRecoveryCap = s.AdvanceRecoveryCap,
        AdvanceRecoveryMethod = s.AdvanceRecoveryMethod, CustomerAccountId = s.CustomerAccountId, RevenueAccountId = s.RevenueAccountId,
        AdvanceAccountId = s.AdvanceAccountId, AdvanceRecoveryAccountId = s.AdvanceRecoveryAccountId,
        RequireCertificateReview = s.RequireCertificateReview, RequireCertificateApproval = s.RequireCertificateApproval,
        AllowContractValueOverride = s.AllowContractValueOverride,
        DeductionRules = rules.OrderBy(r => r.Type).Select(r => new SaveDeductionRuleDto
        {
            Type = r.Type, IsEnabled = r.IsEnabled, CalculationMode = r.CalculationMode, Rate = r.Rate,
            FixedAmount = r.FixedAmount, CalculationBasis = r.CalculationBasis, MaximumAmount = r.MaximumAmount,
            MaximumPercent = r.MaximumPercent, AccountId = r.AccountId, SettlementMode = r.SettlementMode,
            TaxTreatment = r.TaxTreatment, AllowManualAmount = r.AllowManualAmount,
        }).ToList(),
    };
}

