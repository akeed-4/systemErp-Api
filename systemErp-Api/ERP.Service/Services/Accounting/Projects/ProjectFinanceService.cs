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
            var settings = await _db.Set<ProjectFinancialSettings>().AsNoTracking().Where(s => s.ProjectId == id)
                .OrderByDescending(s => s.VersionNumber).FirstOrDefaultAsync(token)
                ?? throw new ValidationFailedException("Save the project's financial settings before adding an advance.");
            if (!settings.AdvanceEnabled) throw new ValidationFailedException("Advances are disabled in this project's financial settings.");
            if (settings.DefaultVatRate is null) throw new ValidationFailedException("Configure the project VAT rate before adding an advance.");
            if (dto.AmountBeforeVat <= 0) throw new ValidationFailedException("Advance amount must be positive.");
            var advance = new ProjectAdvance
            {
                ProjectId = id,
                AdvanceNumber = await _numbers.NextAsync(AdvanceNumberKey, "PA-", token),
                AdvanceDate = dto.AdvanceDate == default ? DateTime.Today : dto.AdvanceDate.Date,
                AmountBeforeVat = Round(dto.AmountBeforeVat),
                VatAmount = Round(dto.AmountBeforeVat * settings.DefaultVatRate.Value / 100m),
                TotalAmount = Round(dto.AmountBeforeVat + dto.AmountBeforeVat * settings.DefaultVatRate.Value / 100m),
                Status = "draft", Notes = Clean(dto.Notes),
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
        return links.Join(invoices, l => l.InvoiceId, i => i.Id, (l, i) =>
        {
            var paid = collected.GetValueOrDefault(i.Id);
            return new ProjectInvoiceDto
            {
                Id = i.Id, InvoiceNumber = i.InvoiceNumber, IssueDate = i.IssueDate,
                Subtotal = i.Subtotal, VatTotal = i.VatTotal, GrandTotal = i.GrandTotal,
                CollectedAmount = paid, Balance = Math.Max(0, i.GrandTotal - paid), Status = i.Status, Purpose = l.Purpose,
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
        RemainingBalance = Math.Max(0, a.TotalAmount - a.RecoveredAmount - a.RefundedAmount), Status = a.Status, Notes = a.Notes,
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

