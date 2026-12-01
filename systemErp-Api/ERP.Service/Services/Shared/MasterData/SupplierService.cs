using ERP.Core.Contracts.Accounting;
using ERP.Service.Data;
using ERP.Service.Services.Accounting;

namespace ERP.Service.Services.Shared;

public class SupplierService : CrudService<Supplier, SupplierDto, CreateSupplierDto, UpdateSupplierDto>, ISupplierService
{
    private readonly IAccountService _accounts;
    private readonly INumberSequenceService _numbers;
    private readonly IAccountingPostingService _posting;

    public SupplierService(ErpDbContext db, IAccountService accounts, INumberSequenceService numbers, IAccountingPostingService posting) : base(db)
    {
        _accounts = accounts; _numbers = numbers; _posting = posting;
    }

    protected override string Label => Messages.PartySupplier;
    protected override bool Transactional => true;

    protected override IQueryable<Supplier> ApplySearch(IQueryable<Supplier> q, string t)
        => q.Where(s => s.Code.Contains(t) || s.NameAr.Contains(t) || s.NameEn.Contains(t) || (s.Phone != null && s.Phone.Contains(t)) || (s.VatNumber != null && s.VatNumber.Contains(t)));

    protected override IQueryable<Supplier> ApplyFilters(IQueryable<Supplier> q, PaginationParams p)
        => string.IsNullOrWhiteSpace(p.Status) ? q : q.Where(s => s.Status == p.Status);

    protected override async Task ValidateAsync(CreateSupplierDto d, Supplier? existing, CancellationToken ct)
    {
        var extra = new List<string>();
        if (d.PaymentTermsDays < 0) extra.Add(Messages.PaymentTermsCannotBeNegative);
        PartyValidation.AddAddressErrors(extra, d.Country, d.BuildingNo, d.PostalCode, d.AdditionalNo);
        d.ShortAddress = NationalAddressLinks.NormalizeShortAddress(d.ShortAddress);
        if (!NationalAddressLinks.IsValidShortAddress(d.ShortAddress)) extra.Add(Messages.ShortAddressInvalid);
        PartyValidation.AddIdentificationErrors(extra, d.IdType, d.IdNumber);
        if (d.IsVatRegistered && string.IsNullOrWhiteSpace(d.VatNumber)) extra.Add(Messages.VatRegisteredPartyNeedsVatNumber);
        PartyValidation.Validate(d.NameAr, d.VatNumber, d.Email, d.OpeningBalance, extra, d.Country);
        if (!string.IsNullOrWhiteSpace(d.Code)
            && await Db.Set<Supplier>().AnyAsync(s => s.Code == d.Code && (existing == null || s.Id != existing.Id), ct))
            throw new ConflictException(Messages.SupplierCodeInUse);
    }

    // ---------- الاستيراد من Excel ----------
    public async Task<PartyImportPreviewDto> PreviewImportAsync(List<PartyImportRowInput<CreateSupplierDto>> rows, CancellationToken ct = default)
        => PartyImport.Summarize(await CheckImportAsync(rows, ct));

    public async Task<ImportResultDto> ImportRowsAsync(List<PartyImportRowInput<CreateSupplierDto>> rows, CancellationToken ct = default)
        => await PartyImport.SaveAsync(rows, await CheckImportAsync(rows, ct), CreateAsync, s => s.Id, Label, ct);

    /// <summary>الهاتف اختياري للمورد (وما أُدخل يُفحص)، والآيبان بصيغته وخانتي تحققه.</summary>
    private async Task<List<PartyImportRowDto>> CheckImportAsync(List<PartyImportRowInput<CreateSupplierDto>> rows, CancellationToken ct)
    {
        var existing = await Db.Set<Supplier>().AsNoTracking()
            .Select(s => new PartyImport.PartyRecord(s.Code, s.NameAr, s.NameEn, s.VatNumber, s.CrNumber, s.Phone)).ToListAsync(ct);
        return PartyImport.Check(rows, existing,
            d =>
            {
                d.Code = d.Code?.Trim() ?? string.Empty; d.NameAr = d.NameAr?.Trim() ?? string.Empty;
                d.VatNumber = d.VatNumber?.Trim(); d.CrNumber = d.CrNumber?.Trim();
                return new PartyImport.PartyRecord(d.Code, d.NameAr, d.NameEn, d.VatNumber, d.CrNumber, d.Phone);
            },
            (d, phone) => d.Phone = phone,
            d =>
            {
                var errors = PartyImport.CommonErrors(d.NameAr, d.VatNumber, d.Email, d.OpeningBalance, d.Country, d.BuildingNo, d.PostalCode, d.AdditionalNo, d.IdType, d.IdNumber);
                if (d.PaymentTermsDays < 0) errors.Add(Messages.PaymentTermsCannotBeNegative);
                if (!string.IsNullOrWhiteSpace(d.Iban))
                {
                    d.Iban = PartyImport.NormalizeIban(d.Iban);
                    if (!PartyImport.IsValidIban(d.Iban)) errors.Add(string.Format(Messages.ImportIbanInvalid, d.Iban));
                }
                return errors;
            },
            phoneRequired: false);
    }

    protected override async Task OnCreatingAsync(Supplier e, CreateSupplierDto d, CancellationToken ct)
    {
        e.Country = PartyValidation.NormalizeCountry(e.Country);
        if (string.IsNullOrWhiteSpace(e.Code)) e.Code = await _numbers.NextAsync("supplier", "SUP-");
        e.CurrentBalance = e.OpeningBalance;
        e.AccountCode = await _accounts.EnsureLinkedAccountAsync(LinkedEntityType.Supplier, e.Id, e.NameAr, e.NameEn, d.AccountCode, ct);
        e.AccountId = await LinkedPartyAccounts.LinkedIdAsync(Db, LinkedEntityType.Supplier, e.Id, e.AccountCode, ct) ?? e.AccountId;
        await OpeningBalances.ApplyAsync(_posting, Db, null, id => e.OpeningEntryId = id, () => new AccountRef(e.AccountCode!, e.AccountId), e.OpeningBalance, debitNature: false, e.NameAr, e.Id, ct);
    }

    protected override async Task OnUpdatingAsync(Supplier e, UpdateSupplierDto d, CancellationToken ct)
    {
        e.Country = PartyValidation.NormalizeCountry(e.Country);
        var o = Db.Entry(e).OriginalValues;
        e.AccountCode = o.GetValue<string>(nameof(Supplier.AccountCode));
        // حساب الأستاذ لا يتغيّر إلا عبر قواعد الحساب المرتبط (بلا تاريخ محاسبي)
        e.AccountCode = await _accounts.ChangeLinkedAccountCodeAsync(LinkedEntityType.Supplier, e.Id, e.AccountCode, d.AccountCode, ct) ?? e.AccountCode;
        e.CurrentBalance = o.GetValue<decimal>(nameof(Supplier.CurrentBalance));
        if (string.IsNullOrWhiteSpace(e.Code)) e.Code = o.GetValue<string>(nameof(Supplier.Code));
        // الرصيد الافتتاحي قيد في الدفاتر: تغييره يعكس قيده ويرحّل الجديد، والطرف القديم يُقيَّد افتتاحيه عند أول تعديل
        e.OpeningEntryId = o.GetValue<Guid?>(nameof(Supplier.OpeningEntryId));
        if (e.OpeningBalance != o.GetValue<decimal>(nameof(Supplier.OpeningBalance)) || (e.OpeningEntryId == null && e.OpeningBalance != 0))
            await OpeningBalances.ApplyAsync(_posting, Db, e.OpeningEntryId, id => e.OpeningEntryId = id, () => new AccountRef(e.AccountCode!, e.AccountId), e.OpeningBalance, debitNature: false, e.NameAr, e.Id, ct);
        if (await LinkedPartyAccounts.OwnedAccountAsync(Db, LinkedPartyAccounts.Of(e), ct) is { } acc)
        {
            acc.NameAr = e.NameAr; acc.NameEn = string.IsNullOrWhiteSpace(e.NameEn) ? e.NameAr : e.NameEn;
        }
    }

    /// <summary>المورد وحسابه المملوك يُحذفان معاً، أو يُرفض الحذف كله إن كان له قيود أو مستندات أو سجلات تشير إليه أو إلى حسابه.</summary>
    protected override async Task OnDeletingAsync(Supplier e, CancellationToken ct)
    {
        if (await Db.Set<CarProcurementOrder>().AnyAsync(o => o.SupplierId == e.Id, ct))
            throw new ConflictException(Messages.CannotDeleteSupplierWithRequisitions);
        if (await LinkedPartyAccounts.PrepareDeleteAsync(Db, LinkedPartyAccounts.Of(e), Messages.CannotDeleteSupplierWithEntries, ct) is { } acc)
            Db.Remove(acc);
    }
}
