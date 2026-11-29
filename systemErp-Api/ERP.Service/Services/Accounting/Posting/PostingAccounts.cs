using ERP.Service.Data;

namespace ERP.Service.Services.Accounting;

/// <summary>
/// الحسابات الفعّالة للترحيل: إعداد المنشأة (AccountingSettings) إن حُدِّد وإلا الحساب الافتراضي في الشجرة.
/// الخدمات تقرأ الحساب من هنا بدل DefaultAccounts، والحساب المحدد في المستند يتقدم على الناتج.
/// </summary>
internal static class PostingAccounts
{
    /// <param name="LockedAfterUse">
    /// لا يُغيَّر بعد أي حركة عليه ولو صار رصيده صفراً: تعديل مستند سابق يُعيد ترحيله بالحساب الحالي فيعكس القديم من حساب ويُرحِّل
    /// الجديد على آخر (رصيد مخزون موزَّع خطأً)، وحركات الضريبة تسقط من إقرار فترتها.
    /// </param>
    public sealed record Role(string Key, Func<AccountingSettings, string?> Get, Action<AccountingSettings, string?> Set,
        string? Default, AccountCategory[] Types, bool LockedAfterUse = false, bool RequiredForPeriodic = false)
    {
        /// <summary>الإعداد، وإلا الرقم الحالي لحساب النظام الافتراضي (المربوط بمعرّفه).</summary>
        public string? Effective(AccountingSettings s) => Get(s) ?? (Default == null ? null : s.SystemCode(Default));
        public string Label => Messages.ResourceManager.GetString("AccountRole_" + Key, Messages.Culture) ?? Key;
    }

    private static readonly AccountCategory[] Asset = { AccountCategory.Asset };
    private static readonly AccountCategory[] Expense = { AccountCategory.Expense };
    private static readonly AccountCategory[] Revenue = { AccountCategory.Revenue };
    private static readonly AccountCategory[] ProfitOrLoss = { AccountCategory.Revenue, AccountCategory.Expense };

    public static readonly Role[] Roles =
    {
        new(nameof(AccountingSettings.InventoryAccountCode), s => s.InventoryAccountCode, (s, v) => s.InventoryAccountCode = v,
            DefaultAccounts.Inventory, Asset, LockedAfterUse: true),
        new(nameof(AccountingSettings.CogsAccountCode), s => s.CogsAccountCode, (s, v) => s.CogsAccountCode = v, DefaultAccounts.Cogs, Expense),
        new(nameof(AccountingSettings.InventoryShortageAccountCode), s => s.InventoryShortageAccountCode, (s, v) => s.InventoryShortageAccountCode = v,
            DefaultAccounts.InventoryAdjustment, Expense),
        new(nameof(AccountingSettings.InventorySurplusAccountCode), s => s.InventorySurplusAccountCode, (s, v) => s.InventorySurplusAccountCode = v,
            DefaultAccounts.InventoryAdjustment, ProfitOrLoss),
        // فواتير الصرف والاستلام المخزني: الحساب المقابل الافتراضي (المستند يختار غيره بحسب غرضه)
        new(nameof(AccountingSettings.InventoryIssueAccountCode), s => s.InventoryIssueAccountCode, (s, v) => s.InventoryIssueAccountCode = v,
            DefaultAccounts.InventoryIssueExpense, Expense),
        new(nameof(AccountingSettings.InventoryReceiptAccountCode), s => s.InventoryReceiptAccountCode, (s, v) => s.InventoryReceiptAccountCode = v,
            DefaultAccounts.InventoryReceiptsWithoutInvoice, new[] { AccountCategory.Revenue, AccountCategory.Equity }),
        new(nameof(AccountingSettings.InventoryProjectIssueAccountCode), s => s.InventoryProjectIssueAccountCode, (s, v) => s.InventoryProjectIssueAccountCode = v,
            DefaultAccounts.ProjectMaterialsCost, new[] { AccountCategory.Expense, AccountCategory.Asset }),
        new(nameof(AccountingSettings.InventoryOpeningReceiptAccountCode), s => s.InventoryOpeningReceiptAccountCode, (s, v) => s.InventoryOpeningReceiptAccountCode = v,
            DefaultAccounts.OpeningBalanceEquity, new[] { AccountCategory.Equity }),
        new(nameof(AccountingSettings.PurchasesAccountCode), s => s.PurchasesAccountCode, (s, v) => s.PurchasesAccountCode = v,
            null, Expense, RequiredForPeriodic: true),
        new(nameof(AccountingSettings.PurchaseReturnsAccountCode), s => s.PurchaseReturnsAccountCode, (s, v) => s.PurchaseReturnsAccountCode = v,
            null, ProfitOrLoss),
        new(nameof(AccountingSettings.OpeningInventoryAccountCode), s => s.OpeningInventoryAccountCode, (s, v) => s.OpeningInventoryAccountCode = v,
            null, Expense, RequiredForPeriodic: true),
        new(nameof(AccountingSettings.EndingInventoryAccountCode), s => s.EndingInventoryAccountCode, (s, v) => s.EndingInventoryAccountCode = v,
            null, ProfitOrLoss, RequiredForPeriodic: true),
        new(nameof(AccountingSettings.SalesRevenueAccountCode), s => s.SalesRevenueAccountCode, (s, v) => s.SalesRevenueAccountCode = v,
            DefaultAccounts.Revenue, Revenue),
        new(nameof(AccountingSettings.SalesReturnsAccountCode), s => s.SalesReturnsAccountCode, (s, v) => s.SalesReturnsAccountCode = v,
            null, ProfitOrLoss),
        new(nameof(AccountingSettings.OutputVatAccountCode), s => s.OutputVatAccountCode, (s, v) => s.OutputVatAccountCode = v,
            DefaultAccounts.OutputVat, new[] { AccountCategory.Liability }, LockedAfterUse: true),
        new(nameof(AccountingSettings.InputVatAccountCode), s => s.InputVatAccountCode, (s, v) => s.InputVatAccountCode = v,
            DefaultAccounts.InputVat, new[] { AccountCategory.Asset, AccountCategory.Liability }, LockedAfterUse: true),
        new(nameof(AccountingSettings.OutputExciseAccountCode), s => s.OutputExciseAccountCode, (s, v) => s.OutputExciseAccountCode = v,
            DefaultAccounts.OutputExcise, new[] { AccountCategory.Liability }, LockedAfterUse: true),
        // العقود: الدفعات والمحتجزات تُقفل بعد استخدامها (الاسترداد والإفراج يُقفلان الحساب نفسه الذي قُيِّد عليه)
        new(nameof(AccountingSettings.ContractAdvancesReceivedAccountCode), s => s.ContractAdvancesReceivedAccountCode,
            (s, v) => s.ContractAdvancesReceivedAccountCode = v, null, new[] { AccountCategory.Liability }, LockedAfterUse: true),
        new(nameof(AccountingSettings.ContractAdvancesPaidAccountCode), s => s.ContractAdvancesPaidAccountCode,
            (s, v) => s.ContractAdvancesPaidAccountCode = v, null, Asset, LockedAfterUse: true),
        new(nameof(AccountingSettings.ContractRetentionReceivableAccountCode), s => s.ContractRetentionReceivableAccountCode,
            (s, v) => s.ContractRetentionReceivableAccountCode = v, null, Asset, LockedAfterUse: true),
        new(nameof(AccountingSettings.ContractRetentionPayableAccountCode), s => s.ContractRetentionPayableAccountCode,
            (s, v) => s.ContractRetentionPayableAccountCode = v, null, new[] { AccountCategory.Liability }, LockedAfterUse: true),
        new(nameof(AccountingSettings.ContractPenaltiesExpenseAccountCode), s => s.ContractPenaltiesExpenseAccountCode,
            (s, v) => s.ContractPenaltiesExpenseAccountCode = v, null, Expense),
        new(nameof(AccountingSettings.ContractPenaltiesIncomeAccountCode), s => s.ContractPenaltiesIncomeAccountCode,
            (s, v) => s.ContractPenaltiesIncomeAccountCode = v, null, Revenue),
        new(nameof(AccountingSettings.ContractOtherDeductionsAccountCode), s => s.ContractOtherDeductionsAccountCode,
            (s, v) => s.ContractOtherDeductionsAccountCode = v, null, ProfitOrLoss),
        // مواد المشاريع: الأصل يُقفل بعد استخدامه (المستخلص يُخفّض الحساب نفسه الذي حُمِّل عليه الصرف)
        new(nameof(AccountingSettings.ProjectMaterialsWipAccountCode), s => s.ProjectMaterialsWipAccountCode,
            (s, v) => s.ProjectMaterialsWipAccountCode = v, null, Asset, LockedAfterUse: true),
        new(nameof(AccountingSettings.ContractCostOfRevenueAccountCode), s => s.ContractCostOfRevenueAccountCode,
            (s, v) => s.ContractCostOfRevenueAccountCode = v, null, Expense),
        // تحميل العمالة والمعدات على المشاريع من التقارير اليومية المعتمدة (مدين تكلفة المشروع / دائن المحمّل)
        new(nameof(AccountingSettings.ProjectLaborCostAccountCode), s => s.ProjectLaborCostAccountCode,
            (s, v) => s.ProjectLaborCostAccountCode = v, null, Expense),
        new(nameof(AccountingSettings.ProjectEquipmentCostAccountCode), s => s.ProjectEquipmentCostAccountCode,
            (s, v) => s.ProjectEquipmentCostAccountCode = v, null, Expense),
        new(nameof(AccountingSettings.ProjectAbsorbedCostAccountCode), s => s.ProjectAbsorbedCostAccountCode,
            (s, v) => s.ProjectAbsorbedCostAccountCode = v, null, Expense),
        // استحقاق إيجار المعدات المستأجرة: المستحق يُقفل بعد استخدامه (التسوية تُخفّض الحساب نفسه الذي قُيّد عليه الاستحقاق)
        new(nameof(AccountingSettings.ProjectRentedEquipmentCostAccountCode), s => s.ProjectRentedEquipmentCostAccountCode,
            (s, v) => s.ProjectRentedEquipmentCostAccountCode = v, null, Expense),
        new(nameof(AccountingSettings.ProjectAccruedRentalAccountCode), s => s.ProjectAccruedRentalAccountCode,
            (s, v) => s.ProjectAccruedRentalAccountCode = v, null, new[] { AccountCategory.Liability }, LockedAfterUse: true),
        // مشتريات المشاريع: سند الاستلام يقيّده دائناً وفاتورة المورد منه تسوّيه
        new(nameof(AccountingSettings.ProjectGoodsReceivedNotInvoicedAccountCode), s => s.ProjectGoodsReceivedNotInvoicedAccountCode,
            (s, v) => s.ProjectGoodsReceivedNotInvoicedAccountCode = v, null, new[] { AccountCategory.Liability }, LockedAfterUse: true),
        // ورش السيارات: تحت التنفيذ يُقفل بعد استخدامه (الفوترة تُخفّض الحساب نفسه الذي حُمِّل عليه الصرف والعمالة)
        new(nameof(AccountingSettings.WorkshopWipAccountCode), s => s.WorkshopWipAccountCode,
            (s, v) => s.WorkshopWipAccountCode = v, null, Asset, LockedAfterUse: true),
        new(nameof(AccountingSettings.WorkshopAbsorbedLaborAccountCode), s => s.WorkshopAbsorbedLaborAccountCode,
            (s, v) => s.WorkshopAbsorbedLaborAccountCode = v, null, Expense),
        new(nameof(AccountingSettings.WorkshopCostOfRevenueAccountCode), s => s.WorkshopCostOfRevenueAccountCode,
            (s, v) => s.WorkshopCostOfRevenueAccountCode = v, null, Expense),
        new(nameof(AccountingSettings.WorkshopWarrantyExpenseAccountCode), s => s.WorkshopWarrantyExpenseAccountCode,
            (s, v) => s.WorkshopWarrantyExpenseAccountCode = v, null, Expense),
        // تأجير المعدات: التأمينات تُقفل بعد استخدامها (الرد والخصم من الحساب نفسه الذي قُيِّد عليه الاستلام)
        new(nameof(AccountingSettings.RentalRevenueAccountCode), s => s.RentalRevenueAccountCode,
            (s, v) => s.RentalRevenueAccountCode = v, null, Revenue),
        new(nameof(AccountingSettings.RentalCompensationIncomeAccountCode), s => s.RentalCompensationIncomeAccountCode,
            (s, v) => s.RentalCompensationIncomeAccountCode = v, null, Revenue),
        new(nameof(AccountingSettings.RentalDepositsLiabilityAccountCode), s => s.RentalDepositsLiabilityAccountCode,
            (s, v) => s.RentalDepositsLiabilityAccountCode = v, null, new[] { AccountCategory.Liability }, LockedAfterUse: true),
        new(nameof(AccountingSettings.TailoringWipAccountCode), s => s.TailoringWipAccountCode,
            (s, v) => s.TailoringWipAccountCode = v, null, Asset, LockedAfterUse: true),
        new(nameof(AccountingSettings.TailoringAbsorbedLaborAccountCode), s => s.TailoringAbsorbedLaborAccountCode,
            (s, v) => s.TailoringAbsorbedLaborAccountCode = v, null, Expense),
        new(nameof(AccountingSettings.TailoringCostOfRevenueAccountCode), s => s.TailoringCostOfRevenueAccountCode,
            (s, v) => s.TailoringCostOfRevenueAccountCode = v, null, Expense),
        new(nameof(AccountingSettings.TailoringAdvancesReceivedAccountCode), s => s.TailoringAdvancesReceivedAccountCode,
            (s, v) => s.TailoringAdvancesReceivedAccountCode = v, null, new[] { AccountCategory.Liability }, LockedAfterUse: true),
    };

    public static async Task<AccountingSettings> SettingsAsync(ErpDbContext db, CancellationToken ct)
    {
        var settings = await db.Set<AccountingSettings>().AsNoTracking().FirstOrDefaultAsync(ct) ?? new AccountingSettings();
        SystemCodes.AddOrUpdate(settings, await SystemAccounts.MapAsync(db, ct));
        SystemIds.AddOrUpdate(settings, await SystemAccounts.IdMapAsync(db, ct));
        return settings;
    }

    /// <summary>الرموز الحالية لحسابات النظام المحمَّلة مع الإعدادات (الافتراضي حين لا يُحدَّد الإعداد).</summary>
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<AccountingSettings, Dictionary<string, string>> SystemCodes = new();

    /// <summary>
    /// الرمز الحالي لحساب النظام <paramref name="defaultCode"/> (docs/accountid-migration): يتبع الحساب المربوط بمعرّفه بعد نقله أو إعادة ترقيمه.
    /// إعدادات لم تُحمَّل بـ SettingsAsync تُعيد الرمز الافتراضي كما هو.
    /// </summary>
    public static string SystemCode(this AccountingSettings s, string defaultCode)
        => SystemCodes.TryGetValue(s, out var map) ? map.GetValueOrDefault(defaultCode) ?? defaultCode : defaultCode;

    public static Role InventoryRole => Roles.First(r => r.Key == nameof(AccountingSettings.InventoryAccountCode));

    /// <summary>
    /// حساب مخزون الموقع، وإلا حساب المخزون في الإعدادات. بلا موقع: الافتراضي، كما تُحسب الحركات القديمة بلا موقع.
    /// (الحساب اليدوي في المستند يتقدم على الناتج عند المستدعي.)
    /// </summary>
    public static async Task<string> InventoryAsync(this AccountingSettings s, ErpDbContext db, Guid? warehouseId, CancellationToken ct)
    {
        // مستند لم يُختم بموقعه بعد (يُختم عند الحفظ): موقع الجلسة الذي دخل عليه المستخدم قبل الافتراضي
        warehouseId ??= db.SessionWarehouseId;
        var warehouses = db.Set<Warehouse>().AsNoTracking();
        var own = warehouseId.HasValue
            ? await warehouses.Where(w => w.Id == warehouseId).Select(w => w.InventoryAccountCode).FirstOrDefaultAsync(ct)
            : await warehouses.OrderByDescending(w => w.IsDefault).ThenBy(w => w.CreatedAt).Select(w => w.InventoryAccountCode).FirstOrDefaultAsync(ct);
        return own ?? s.Inventory();
    }

    /// <summary>حسابات الموقع الخاصة (مبيعاته، تكلفة إيراده، صندوقه)؛ فارغ = حساب الإعدادات. بلا موقع: الافتراضي (الرئيسي، على الإعدادات عادةً).</summary>
    public sealed record SiteAccountCodes(string? Sales, string? Cogs, string? Cash);

    public static async Task<SiteAccountCodes> SiteAsync(ErpDbContext db, Guid? warehouseId, CancellationToken ct)
    {
        // مستند لم يُختم بموقعه بعد (يُختم عند الحفظ): موقع الجلسة الذي دخل عليه المستخدم قبل الافتراضي
        warehouseId ??= db.SessionWarehouseId;
        var warehouses = db.Set<Warehouse>().AsNoTracking();
        var q = warehouseId.HasValue ? warehouses.Where(w => w.Id == warehouseId) : warehouses.OrderByDescending(w => w.IsDefault).ThenBy(w => w.CreatedAt);
        return await q.Select(w => new SiteAccountCodes(w.SalesAccountCode, w.CogsAccountCode, w.CashAccountCode)).FirstOrDefaultAsync(ct)
            ?? new SiteAccountCodes(null, null, null);
    }

    /// <summary>حسابات مخزون المواقع المحددة صراحةً.</summary>
    /// <summary>عجز وزيادة مخزون الموقع (موقع الجلسة إن لم يُحدَّد)، وإلا حسابا الإعدادات.</summary>
    public static async Task<(string Shortage, string Surplus)> VarianceAsync(this AccountingSettings s, ErpDbContext db, Guid? warehouseId, CancellationToken ct)
    {
        warehouseId ??= db.SessionWarehouseId;
        var warehouses = db.Set<Warehouse>().AsNoTracking();
        var own = await (warehouseId.HasValue ? warehouses.Where(w => w.Id == warehouseId) : warehouses.OrderByDescending(w => w.IsDefault).ThenBy(w => w.CreatedAt))
            .Select(w => new { w.ShortageAccountCode, w.SurplusAccountCode }).FirstOrDefaultAsync(ct);
        return (own?.ShortageAccountCode ?? s.InventoryShortage(), own?.SurplusAccountCode ?? s.InventorySurplus());
    }

    public static async Task<HashSet<string>> WarehouseInventoryAccountsAsync(ErpDbContext db, CancellationToken ct)
        => (await db.Set<Warehouse>().AsNoTracking().Where(w => w.InventoryAccountCode != null).Select(w => w.InventoryAccountCode!).Distinct().ToListAsync(ct))
            .ToHashSet();

    // ---------- مراجع الحسابات بالمعرّف (docs/accountid-migration، المرحلة 4ب) ----------

    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<AccountingSettings, Dictionary<string, Guid>> SystemIds = new();
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, (System.Reflection.PropertyInfo Code, System.Reflection.PropertyInfo? Id)> RoleProps = new();

    /// <summary>حساب النظام الافتراضي: معرّفه من ربطه ورمزه الحالي.</summary>
    public static AccountRef SystemRef(this AccountingSettings s, string defaultCode)
        => new(s.SystemCode(defaultCode), SystemIds.TryGetValue(s, out var ids) && ids.TryGetValue(defaultCode, out var id) ? id : null);

    /// <summary>حساب دور في الإعدادات: المحدد (رمزه ومعرّفه من الإعداد نفسه) وإلا حساب النظام الافتراضي.</summary>
    public static AccountRef RoleRef(this AccountingSettings s, string codeProperty, string? defaultCode)
    {
        var (codeProp, idProp) = RoleProps.GetOrAdd(codeProperty, p => (typeof(AccountingSettings).GetProperty(p)!,
            typeof(AccountingSettings).GetProperty(p.EndsWith("AccountCode") ? p[..^"AccountCode".Length] + "AccountId" : p + "Id")));
        if (codeProp.GetValue(s) is string code && code.Length > 0) return new(code, (Guid?)idProp?.GetValue(s));
        return defaultCode != null ? s.SystemRef(defaultCode) : new(string.Empty);
    }

    public static AccountRef InventoryRef(this AccountingSettings s) => s.RoleRef(nameof(AccountingSettings.InventoryAccountCode), DefaultAccounts.Inventory);
    public static AccountRef CogsRef(this AccountingSettings s) => s.RoleRef(nameof(AccountingSettings.CogsAccountCode), DefaultAccounts.Cogs);
    public static AccountRef SalesRevenueRef(this AccountingSettings s, bool isReturn)
        => isReturn && s.SalesReturnsAccountCode != null ? s.RoleRef(nameof(AccountingSettings.SalesReturnsAccountCode), null)
            : s.RoleRef(nameof(AccountingSettings.SalesRevenueAccountCode), DefaultAccounts.Revenue);
    public static AccountRef OutputVatRef(this AccountingSettings s) => s.RoleRef(nameof(AccountingSettings.OutputVatAccountCode), DefaultAccounts.OutputVat);
    public static AccountRef InputVatRef(this AccountingSettings s) => s.RoleRef(nameof(AccountingSettings.InputVatAccountCode), DefaultAccounts.InputVat);
    public static AccountRef OutputExciseRef(this AccountingSettings s) => s.RoleRef(nameof(AccountingSettings.OutputExciseAccountCode), DefaultAccounts.OutputExcise);
    public static AccountRef PurchasesRef(this AccountingSettings s)
        => new(s.Purchases(), s.PurchasesAccountId);
    public static AccountRef PurchaseReturnsRef(this AccountingSettings s)
        => s.PurchaseReturnsAccountCode != null ? new(s.PurchaseReturnsAccountCode, s.PurchaseReturnsAccountId) : s.PurchasesRef();
    public static AccountRef InventoryShortageRef(this AccountingSettings s)
        => s.RoleRef(nameof(AccountingSettings.InventoryShortageAccountCode), DefaultAccounts.InventoryAdjustment);
    public static AccountRef InventorySurplusRef(this AccountingSettings s)
        => s.RoleRef(nameof(AccountingSettings.InventorySurplusAccountCode), DefaultAccounts.InventoryAdjustment);
    public static AccountRef OpeningInventoryRef(this AccountingSettings s)
        => new(s.OpeningInventory(), s.OpeningInventoryAccountId);
    public static AccountRef EndingInventoryRef(this AccountingSettings s)
        => new(s.EndingInventory(), s.EndingInventoryAccountId);

    /// <summary>حساب الدور الفعّال بمعرّفه (كما <see cref="Role.Effective"/>)؛ null إن لم يُحدَّد ولا افتراضي له.</summary>
    public static AccountRef? EffectiveRef(this AccountingSettings s, Role role)
        => role.Get(s) is { Length: > 0 } || role.Default != null ? s.RoleRef(role.Key, role.Default) : null;

    /// <summary>حساب دور بمفتاحه بمعرّفه (كما <c>Roles.First(r => r.Key == key).Effective(s)</c>).</summary>
    public static AccountRef? EffectiveRef(this AccountingSettings s, string roleKey) => s.EffectiveRef(Roles.First(r => r.Key == roleKey));

    /// <summary>حساب عقود بمعرّفه (كما <see cref="ContractAccount"/>: غير المحدد يُرفض).</summary>
    public static AccountRef ContractAccountRef(this AccountingSettings s, string key)
    {
        s.ContractAccount(key);
        return s.RoleRef(key, null);
    }

    /// <summary>
    /// حساب انحرافات الشراء بمعرّفه: المحدد في سياسة التكلفة للمعيارية ولإيقاف تحديث التكلفة، وإلا فروق أسعار المشتريات (حساب النظام).
    /// </summary>
    public static async Task<AccountRef> PurchaseVarianceRefAsync(ErpDbContext db, CancellationToken ct)
    {
        var policy = await db.Set<CostingPolicy>().AsNoTracking().FirstOrDefaultAsync(ct);
        return policy is { Method: CostingMethod.Standard } or { RecalculateOnNewPurchase: false }
                && !string.IsNullOrWhiteSpace(policy.StandardCostVarianceAccountCode)
            ? new AccountRef(policy.StandardCostVarianceAccountCode.Trim(), policy.StandardCostVarianceAccountId)
            : await SystemAccounts.RefAsync(db, DefaultAccounts.PurchasePriceVariance, ct);
    }

    /// <summary>حسابات استقطاعات المستخلص المحددة (المحتجزات والغرامات والخصومات) بمعرّفاتها من الإعدادات.</summary>
    public static IReadOnlyList<AccountRef> ContractSettlementRefs(this AccountingSettings s)
        => new[]
        {
            nameof(AccountingSettings.ContractRetentionPayableAccountCode), nameof(AccountingSettings.ContractRetentionReceivableAccountCode),
            nameof(AccountingSettings.ContractPenaltiesIncomeAccountCode), nameof(AccountingSettings.ContractPenaltiesExpenseAccountCode),
            nameof(AccountingSettings.ContractOtherDeductionsAccountCode),
        }.Select(key => s.RoleRef(key, null)).Where(r => r.Code.Length > 0).ToList();

    /// <summary>عجز وزيادة مخزون الموقع بمعرّفيهما (كما <see cref="VarianceAsync"/>).</summary>
    public static async Task<(AccountRef Shortage, AccountRef Surplus)> VarianceRefsAsync(this AccountingSettings s, ErpDbContext db, Guid? warehouseId, CancellationToken ct)
    {
        warehouseId ??= db.SessionWarehouseId;
        var warehouses = db.Set<Warehouse>().AsNoTracking();
        var own = await (warehouseId.HasValue ? warehouses.Where(w => w.Id == warehouseId) : warehouses.OrderByDescending(w => w.IsDefault).ThenBy(w => w.CreatedAt))
            .Select(w => new { w.ShortageAccountCode, w.ShortageAccountId, w.SurplusAccountCode, w.SurplusAccountId }).FirstOrDefaultAsync(ct);
        return (AccountRef.Of(own?.ShortageAccountCode, own?.ShortageAccountId) ?? s.InventoryShortageRef(),
            AccountRef.Of(own?.SurplusAccountCode, own?.SurplusAccountId) ?? s.InventorySurplusRef());
    }

    /// <summary>حسابات الموقع الخاصة بمعرّفاتها (فارغ = حساب الإعدادات).</summary>
    public sealed record SiteAccountRefs(AccountRef? Sales, AccountRef? Cogs, AccountRef? Cash);

    public static async Task<SiteAccountRefs> SiteRefsAsync(ErpDbContext db, Guid? warehouseId, CancellationToken ct)
    {
        warehouseId ??= db.SessionWarehouseId;
        var warehouses = db.Set<Warehouse>().AsNoTracking();
        var q = warehouseId.HasValue ? warehouses.Where(w => w.Id == warehouseId) : warehouses.OrderByDescending(w => w.IsDefault).ThenBy(w => w.CreatedAt);
        var w = await q.Select(w => new { w.SalesAccountCode, w.SalesAccountId, w.CogsAccountCode, w.CogsAccountId, w.CashAccountCode, w.CashAccountId }).FirstOrDefaultAsync(ct);
        return w == null ? new SiteAccountRefs(null, null, null)
            : new SiteAccountRefs(AccountRef.Of(w.SalesAccountCode, w.SalesAccountId), AccountRef.Of(w.CogsAccountCode, w.CogsAccountId), AccountRef.Of(w.CashAccountCode, w.CashAccountId));
    }

    /// <summary>حساب مخزون الموقع بمعرّفه، وإلا حساب المخزون في الإعدادات (كما <see cref="InventoryAsync"/>).</summary>
    public static async Task<AccountRef> InventoryRefAsync(this AccountingSettings s, ErpDbContext db, Guid? warehouseId, CancellationToken ct)
    {
        warehouseId ??= db.SessionWarehouseId;
        var warehouses = db.Set<Warehouse>().AsNoTracking();
        var own = await (warehouseId.HasValue ? warehouses.Where(w => w.Id == warehouseId) : warehouses.OrderByDescending(w => w.IsDefault).ThenBy(w => w.CreatedAt))
            .Select(w => new { w.InventoryAccountCode, w.InventoryAccountId }).FirstOrDefaultAsync(ct);
        return AccountRef.Of(own?.InventoryAccountCode, own?.InventoryAccountId) ?? s.InventoryRef();
    }

    public static string Inventory(this AccountingSettings s) => s.InventoryAccountCode ?? s.SystemCode(DefaultAccounts.Inventory);
    public static string Cogs(this AccountingSettings s) => s.CogsAccountCode ?? s.SystemCode(DefaultAccounts.Cogs);
    public static string InventoryShortage(this AccountingSettings s) => s.InventoryShortageAccountCode ?? s.SystemCode(DefaultAccounts.InventoryAdjustment);
    public static string InventorySurplus(this AccountingSettings s) => s.InventorySurplusAccountCode ?? s.SystemCode(DefaultAccounts.InventoryAdjustment);
    public static string SalesRevenue(this AccountingSettings s) => s.SalesRevenueAccountCode ?? s.SystemCode(DefaultAccounts.Revenue);
    /// <summary>حساب الإيراد الافتراضي لسطر المستند: مرتجع المبيعات على حسابه إن حُدِّد، وإلا حساب الإيراد نفسه.</summary>
    public static string SalesRevenue(this AccountingSettings s, bool isReturn)
        => (isReturn ? s.SalesReturnsAccountCode : null) ?? s.SalesRevenue();
    public static string Purchases(this AccountingSettings s) => Required(s.PurchasesAccountCode, nameof(AccountingSettings.PurchasesAccountCode));
    /// <summary>مردودات المشتريات على حسابها إن حُدِّد، وإلا تُخفَّض المشتريات نفسها.</summary>
    public static string PurchaseReturns(this AccountingSettings s) => s.PurchaseReturnsAccountCode ?? s.Purchases();
    public static string OpeningInventory(this AccountingSettings s) => Required(s.OpeningInventoryAccountCode, nameof(AccountingSettings.OpeningInventoryAccountCode));
    public static string EndingInventory(this AccountingSettings s) => Required(s.EndingInventoryAccountCode, nameof(AccountingSettings.EndingInventoryAccountCode));
    public static string OutputVat(this AccountingSettings s) => s.OutputVatAccountCode ?? s.SystemCode(DefaultAccounts.OutputVat);
    public static string InputVat(this AccountingSettings s) => s.InputVatAccountCode ?? s.SystemCode(DefaultAccounts.InputVat);
    public static string OutputExcise(this AccountingSettings s) => s.OutputExciseAccountCode ?? s.SystemCode(DefaultAccounts.OutputExcise);

    /// <summary>حساب عقود لا افتراضي له: غير المحدد يُرفض برسالة تذكر الإعداد الناقص بدل الترحيل على حساب مُخمَّن.</summary>
    public static string ContractAccount(this AccountingSettings s, string key)
    {
        var role = Roles.First(r => r.Key == key);
        return role.Get(s) ?? throw new ValidationFailedException(string.Format(Messages.AccountSettingRequiredForContracts, role.Label));
    }

    /// <summary>حسابات الدوري لا افتراضي لها: مستند بتاريخ دوري سابق بعد مسح حسابه يُرفض برسالة الإعداد الناقص.</summary>
    private static string Required(string? code, string key)
        => code ?? throw new ValidationFailedException(string.Format(Messages.AccountSettingRequiredForPeriodic, Roles.First(r => r.Key == key).Label));

    /// <summary>طريقة الجرد السارية في تاريخ المستند.</summary>
    public static InventorySystem InventoryMethodOn(this AccountingSettings s, DateTime date)
        => s.InventoryMethodEffectiveFrom is { } from && date.Date < from ? s.PreviousInventoryMethod ?? s.InventoryMethod : s.InventoryMethod;
}
