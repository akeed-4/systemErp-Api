using ERP.Core.Contracts.Accounting;
using ERP.Core.Contracts.Shared;
using ERP.Core.DTOs.Accounting;
using ERP.Service.Data;
using ERP.Service.Services.Shared;

namespace ERP.Service.Services.Accounting;

public class FixedAssetService : CrudService<FixedAsset, FixedAssetDto, CreateFixedAssetDto, UpdateFixedAssetDto>, IFixedAssetService
{
    private readonly IAuditService _audit;
    private readonly IAccountingPostingService _posting;
    private Guid? _costCenterFilter;
    private Guid? _warehouseFilter;
    private readonly IAccountService _accounts;
    private Guid? _previousCostCenterId;
    /// <summary>
    /// حسابا الإهلاك من فئة الأصل (FixedAssetAccounts): الأصل الجديد بلا حسابين محددين، أو تغيّرت فئته وبقي حساباه كما هما.
    /// الحساب العام (122/523) احتياطي إن كان مستخدماً مباشرة فلا تُنشأ تحته فروع.
    /// </summary>
    private bool _categoryAccumulated, _categoryExpense;
    private Guid _generalAccumulated, _generalExpense;
    private List<Account> _accountsToDelete = new();

    public FixedAssetService(ErpDbContext db, IAuditService audit, IAccountingPostingService posting, IAccountService accounts) : base(db)
    {
        _audit = audit; _posting = posting; _accounts = accounts;
    }
    protected override string Label => Messages.LabelFixedAsset;
    protected override bool Transactional => true; // الأصل وقيد اقتنائه معاً أو لا شيء

    public Task<PagedResult<FixedAssetDto>> ListAsync(Guid? costCenterId, Guid? warehouseId, PaginationParams p, CancellationToken ct = default)
    {
        _costCenterFilter = costCenterId;
        _warehouseFilter = warehouseId;
        return ListAsync(p, ct);
    }

    protected override IQueryable<FixedAsset> ApplyFilters(IQueryable<FixedAsset> q, PaginationParams p)
    {
        if (_costCenterFilter.HasValue) q = q.Where(a => a.CostCenterId == _costCenterFilter);
        if (_warehouseFilter.HasValue) q = q.Where(a => a.WarehouseId == _warehouseFilter);
        return q;
    }

    protected override IQueryable<FixedAsset> ApplySearch(IQueryable<FixedAsset> q, string t)
        => q.Where(a => a.AssetCode.Contains(t) || a.NameAr.Contains(t) || a.NameEn.Contains(t));

    protected override async Task ValidateAsync(CreateFixedAssetDto dto, FixedAsset? existing, CancellationToken ct)
    {
        if (existing?.DisposedAt != null) throw new ConflictException(string.Format(Messages.AssetAlreadyDisposed, existing.AssetCode));
        // بعد أول إهلاك مرحَّل: التكلفة ثابتة، ومجمع الإهلاك والقيمة الدفترية يديرهما ترحيل الإهلاك وحده.
        if (existing != null && await Db.Set<FixedAssetDepreciation>().AnyAsync(d => d.FixedAssetId == existing.Id, ct))
        {
            if (dto.PurchaseCost != existing.PurchaseCost) throw new ConflictException(Messages.CannotChangeCostAfterDepreciation);
            dto.CurrentBookValue = existing.CurrentBookValue;
            dto.AccumulatedDepreciation = existing.AccumulatedDepreciation;
        }

        // أصل له قيد اقتناء: تكلفته في الدفاتر، فلا تتغيّر من نموذج الأصل
        if (existing?.AcquisitionJournalEntryId != null && dto.PurchaseCost != existing.PurchaseCost)
            throw new ConflictException(Messages.CannotChangeCostAfterAcquisitionEntry);

        var errors = new List<string>();
        if (string.IsNullOrWhiteSpace(dto.AssetCode)) errors.Add(Messages.AssetCodeRequired);
        if (string.IsNullOrWhiteSpace(dto.NameAr)) errors.Add(Messages.AssetArabicNameRequired);
        if (dto.PurchaseCost < 0) errors.Add(Messages.PurchaseCostCannotBeNegative);
        if (dto.DepreciationRate is < 0 or > 100) errors.Add(Messages.DepreciationRateRange);
        if (dto.SalvageValue < 0 || dto.SalvageValue > dto.PurchaseCost) errors.Add(Messages.SalvageValueRange);
        if (dto.CurrentBookValue < 0 || dto.CurrentBookValue > dto.PurchaseCost) errors.Add(Messages.BookValueRange);
        // مركز التكلفة إلزامي للأصل الجديد؛ الأصل القديم يبقى بلا مركز حتى يُحدَّد له، ولا يُفرَّغ بعد تحديده.
        if (dto.CostCenterId == null && (existing == null || existing.CostCenterId != null)) errors.Add(Messages.AssetCostCenterRequired);
        if (errors.Count > 0) throw new ValidationFailedException(errors[0], errors);

        if (dto.CostCenterId != null && dto.CostCenterId != existing?.CostCenterId)
        {
            var active = await Db.Set<CostCenter>().Where(c => c.Id == dto.CostCenterId).Select(c => (bool?)c.IsActive).FirstOrDefaultAsync(ct)
                ?? throw new ValidationFailedException(string.Format(Messages.EntityNotFound, Messages.LabelCostCenter));
            if (!active) throw new ValidationFailedException(Messages.CostCenterInactive);
        }
        _previousCostCenterId = existing?.CostCenterId;

        // الموقع (المعرض) اختياري؛ عند تحديده أو تغييره يجب أن يكون موقعاً نشطاً للمنشأة.
        if (dto.WarehouseId != null && dto.WarehouseId != existing?.WarehouseId)
        {
            var status = await Db.Set<Warehouse>().Where(w => w.Id == dto.WarehouseId).Select(w => w.Status).FirstOrDefaultAsync(ct)
                ?? throw new ValidationFailedException(Messages.WarehouseNotFound);
            if (status != "active") throw new ValidationFailedException(Messages.WarehouseInactive);
        }

        // حسابات النظام: الأصول الثابتة المادية ومجمع الإهلاك ومصروف الإهلاك (تُنشأ إن نقصت)، برموزها الحالية المربوطة بمعرّفها
        var defaults = new[] { DefaultAccounts.FixedAssets, DefaultAccounts.AccumulatedDepreciation, DefaultAccounts.DepreciationExpense };
        await DefaultAccounts.EnsureAsync(Db, ct, defaults);
        var current = await SystemAccounts.CodesAsync(Db, ct, defaults);
        var byCode = await Db.Set<Account>().Where(a => current.Contains(a.Code)).ToDictionaryAsync(a => a.Code, a => a.Id, ct);
        var ids = defaults.Zip(current).ToDictionary(x => x.First, x => byCode[x.Second]);
        (_generalAccumulated, _generalExpense) = (ids[DefaultAccounts.AccumulatedDepreciation], ids[DefaultAccounts.DepreciationExpense]);

        // حساب الأصل (فئته): المرسَل، أو الحالي عند التعديل، أو الأصول الثابتة المادية للأصل الجديد إن بقيت حساب حركة (منشأة قديمة)
        if (dto.AssetAccountId == Guid.Empty) dto.AssetAccountId = existing?.AssetAccountId ?? ids[DefaultAccounts.FixedAssets];
        var categoryChanged = existing == null || dto.AssetAccountId != existing.AssetAccountId;
        var noExpenseAccount = dto.DepreciationExpenseAccountId is null || dto.DepreciationExpenseAccountId == Guid.Empty;
        _categoryAccumulated = categoryChanged && (dto.AccumulatedDepreciationAccountId == Guid.Empty || dto.AccumulatedDepreciationAccountId == existing?.AccumulatedDepreciationAccountId);
        // الأصل القديم بلا حساب مصروف إهلاك يأخذ مصروف إهلاك فئته عند تعديله
        _categoryExpense = (categoryChanged && (noExpenseAccount || dto.DepreciationExpenseAccountId == existing?.DepreciationExpenseAccountId))
            || (noExpenseAccount && existing is { DepreciationExpenseAccountId: null });
        if (dto.AccumulatedDepreciationAccountId == Guid.Empty) dto.AccumulatedDepreciationAccountId = existing?.AccumulatedDepreciationAccountId ?? _generalAccumulated;
        if (noExpenseAccount) dto.DepreciationExpenseAccountId = existing?.DepreciationExpenseAccountId ?? _generalExpense;

        var assetAccount = await Db.Set<Account>().AsNoTracking().FirstOrDefaultAsync(a => a.Id == dto.AssetAccountId, ct)
            ?? throw new ValidationFailedException(Messages.AssetAccountNotFound);
        if (categoryChanged)
        {
            // 121 رئيسي (الشجرة الافتراضية): الأصل يُسجَّل على فئة يختارها المستخدم تحته
            if (assetAccount.Id == ids[DefaultAccounts.FixedAssets] && !await FixedAssetAccounts.IsAssetAccountAsync(Db, assetAccount, ct))
                throw new ValidationFailedException(string.Format(Messages.FixedAssetCategoryRequired, assetAccount.Code));
            // فئة جديدة: حساب حركة تحت الأصول الثابتة المادية. أصل له قيد اقتناء أو إهلاك مرحَّل لا تتغير فئته (رصيده على حسابها)
            if (!await FixedAssetAccounts.IsAssetAccountAsync(Db, assetAccount, ct))
                throw new ValidationFailedException(string.Format(Messages.FixedAssetCategoryAccountInvalid, assetAccount.Code));
            if (existing != null && (existing.AcquisitionJournalEntryId != null || await Db.Set<FixedAssetDepreciation>().AnyAsync(d => d.FixedAssetId == existing.Id, ct)))
                throw new ConflictException(Messages.CannotChangeAssetAccountAfterEntries);
        }
        if (!await Db.Set<Account>().AnyAsync(a => a.Id == dto.AccumulatedDepreciationAccountId, ct))
            throw new ValidationFailedException(Messages.AccumulatedDepreciationAccountNotFound);
        if (!await Db.Set<Account>().AnyAsync(a => a.Id == dto.DepreciationExpenseAccountId, ct))
            throw new ValidationFailedException(Messages.DepreciationExpenseAccountNotFound);
        if (await Db.Set<FixedAsset>().AnyAsync(a => a.AssetCode == dto.AssetCode && (existing == null || a.Id != existing.Id), ct))
            throw new ConflictException(Messages.AssetCodeInUse);
    }

    /// <summary>
    /// قيد الاقتناء عند التسجيل إن حُدِّد حساب التمويل: مدين حساب الأصل بتكلفته، دائن مجمع الإهلاك بما أُهلك سابقاً
    /// (أصل قائم يُدخَل بقيمته الدفترية)، ودائن حساب التمويل بالقيمة الدفترية.
    /// </summary>
    protected override async Task OnCreatingAsync(FixedAsset e, CreateFixedAssetDto dto, CancellationToken ct)
    {
        await ResolveCategoryAccountsAsync(e, ct);
        if (AccountRef.Of(dto.AcquisitionAccountCode, dto.AcquisitionAccountId) is not { } funding) return;
        var ids = new[] { e.AssetAccountId, e.AccumulatedDepreciationAccountId };
        var codes = await Db.Set<Account>().AsNoTracking().Where(a => ids.Contains(a.Id)).ToDictionaryAsync(a => a.Id, a => a.Code, ct);
        var accumulated = e.PurchaseCost - e.CurrentBookValue;
        var note = $"اقتناء الأصل {e.AssetCode}";
        var lines = new List<PostingLine> { new(codes[e.AssetAccountId], e.PurchaseCost, 0, note, null, e.AssetAccountId) };
        if (accumulated > 0) lines.Add(new(codes[e.AccumulatedDepreciationAccountId], 0, accumulated, note, null, e.AccumulatedDepreciationAccountId));
        if (e.CurrentBookValue > 0) lines.Add(new(funding with { Code = funding.Code.Trim() }, 0, e.CurrentBookValue, note));
        if (e.PurchaseCost <= 0) return;

        var posted = await _posting.PostAsync(new GenericPostingRequest
        {
            Date = e.PurchaseDate > SaudiTime.Today ? SaudiTime.Today : e.PurchaseDate, Description = $"{note} - {e.NameAr}",
            SourceType = "fixed_asset_acquisition", SourceId = e.Id, SourceNumber = e.AssetCode, Lines = lines,
        }, ct);
        e.AcquisitionJournalEntryId = posted.JournalEntryId;
    }

    /// <summary>
    /// حسابا إهلاك الأصل من فئته: مجمع إهلاك الفئة ومصروف إهلاكها المشتركان، يُنشأ الناقص منهما دون تكرار (FixedAssetAccounts.EnsureAsync)
    /// ويُحفظ معرّفاهما على الأصل. حساب حدّده الطلب صراحةً يُستخدم كما هو. داخل معاملة الأصل.
    /// </summary>
    /// <remarks>
    /// المحرك يرفض الترحيل على حساب له فروع: إن كان مجمع الإهلاك أو مصروفه مستخدماً مباشرة (أصول قديمة عليه أو قيود أو إعداد)
    /// يبقى الأصل عليه كما كان، فلا يتعطل إهلاك الأصول القائمة ولا قيودها.
    /// </remarks>
    private async Task ResolveCategoryAccountsAsync(FixedAsset e, CancellationToken ct)
    {
        if (!_categoryAccumulated && !_categoryExpense) return;
        var category = await Db.Set<Account>().FirstAsync(a => a.Id == e.AssetAccountId, ct);
        var (accumulated, expense) = await FixedAssetAccounts.EnsureAsync(Db, _accounts, category, ct);
        if (_categoryAccumulated) e.AccumulatedDepreciationAccountId = accumulated ?? _generalAccumulated;
        if (_categoryExpense) e.DepreciationExpenseAccountId = expense ?? _generalExpense;
    }

    /// <summary>أسماء حسابات الأصول القديمة المخصصة لكل أصل (<see cref="LinkedEntityType.FixedAsset"/>): لم تعد تُنشأ، وتبقى تتبع اسم أصلها.</summary>
    private static (string Ar, string En) AccumulatedNames(FixedAsset e)
        => ($"مجمع إهلاك {e.NameAr} ({e.AssetCode})", $"Accumulated Depreciation - {EnglishName(e)} ({e.AssetCode})");

    private static (string Ar, string En) ExpenseNames(FixedAsset e)
        => ($"مصروف إهلاك {e.NameAr} ({e.AssetCode})", $"Depreciation Expense - {EnglishName(e)} ({e.AssetCode})");

    private static string EnglishName(FixedAsset e) => string.IsNullOrWhiteSpace(e.NameEn) ? e.NameAr : e.NameEn;

    /// <summary>
    /// الحسابات المخصصة للأصل ثابتة عليه (لا يستبدلها التعديل)، وتغيير اسمه أو رمزه يعيد تسمية حساباته فقط دون تغيير أرقامها.
    /// </summary>
    protected override async Task OnUpdatingAsync(FixedAsset e, UpdateFixedAssetDto dto, CancellationToken ct)
    {
        await ResolveCategoryAccountsAsync(e, ct);
        // حسابات الأصل القديمة المخصصة له تبقى عليه. الدور من نوع الحساب: المصروف = مصروف الإهلاك، وغيره = مجمع الإهلاك (يعيد الحساب المخصص لأصل فُرِّغ حقله أيضاً)
        var dedicated = await DedicatedAccountsQuery(e.Id).ToListAsync(ct);
        if (dedicated.FirstOrDefault(a => a.Type != AccountCategory.Expense) is { } accumulated)
        {
            e.AccumulatedDepreciationAccountId = accumulated.Id;
            (accumulated.NameAr, accumulated.NameEn) = AccumulatedNames(e);
        }
        if (dedicated.FirstOrDefault(a => a.Type == AccountCategory.Expense) is { } expense)
        {
            e.DepreciationExpenseAccountId = expense.Id;
            (expense.NameAr, expense.NameEn) = ExpenseNames(e);
        }
    }

    /// <summary>
    /// حذف الأصل يحذف حساباته المخصصة معه، ويُمنع إن كان للأصل أثر في الدفاتر (قيد اقتناء أو إهلاك مرحَّل أو استبعاد أو أي قيد
    /// على حساباته المخصصة): يُستبعد الأصل حينها بدلاً من حذفه فيبقى أثره التاريخي.
    /// </summary>
    protected override async Task OnDeletingAsync(FixedAsset e, CancellationToken ct)
    {
        var dedicated = await DedicatedAccountsQuery(e.Id).ToListAsync(ct);
        var codes = dedicated.Select(a => a.Code).ToList();
        var ids = dedicated.Select(a => a.Id).ToList();
        if (e.DisposedAt != null || e.AcquisitionJournalEntryId != null
            || await Db.Set<FixedAssetDepreciation>().AnyAsync(d => d.FixedAssetId == e.Id, ct)
            || (codes.Count > 0 && await Db.Set<JournalEntryLine>().AnyAsync(l => l.AccountId != null && ids.Contains(l.AccountId.Value), ct)))
            throw new ConflictException(Messages.CannotDeleteFixedAssetWithEntries);
        if (codes.Count > 0 && await Db.Set<Account>().AnyAsync(a => a.ParentCode != null && codes.Contains(a.ParentCode), ct))
            throw new ConflictException(Messages.CannotDeleteAccountWithChildren);
        _accountsToDelete = dedicated;
    }

    /// <summary>بعد حذف الأصل (المفتاح الأجنبي إليها مقيَّد) تُحذف حساباته المخصصة في المعاملة نفسها.</summary>
    protected override async Task OnDeletedAsync(FixedAsset e, CancellationToken ct)
    {
        if (_accountsToDelete.Count == 0) return;
        Db.RemoveRange(_accountsToDelete);
        await SaveAsync(ct);
        _accountsToDelete = new();
    }

    private IQueryable<Account> DedicatedAccountsQuery(Guid assetId)
        => Db.Set<Account>().Where(a => a.LinkedEntityType == LinkedEntityType.FixedAsset && a.LinkedEntityId == assetId);

    protected override async Task OnUpdatedAsync(FixedAsset entity, CancellationToken ct)
    {
        if (entity.CostCenterId == _previousCostCenterId) return;
        var ids = new[] { _previousCostCenterId, entity.CostCenterId }.Where(id => id.HasValue).Select(id => id!.Value).ToList();
        var codes = await Db.Set<CostCenter>().Where(c => ids.Contains(c.Id)).ToDictionaryAsync(c => c.Id, c => c.Code, ct);
        string Code(Guid? id) => id.HasValue && codes.TryGetValue(id.Value, out var code) ? code : "—";
        await _audit.LogAsync("COST_CENTER_CHANGED", nameof(FixedAsset), entity.Id.ToString(),
            $"تغيير مركز تكلفة الأصل {entity.AssetCode}: {Code(_previousCostCenterId)} ← {Code(entity.CostCenterId)}", ct);
    }
}
