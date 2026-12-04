using ERP.Core.Contracts.Accounting;
using ERP.Service.Data;

namespace ERP.Service.Services.Shared;

public class ProductService : CrudService<Product, ProductDto, CreateProductDto, UpdateProductDto>, IProductService
{
    private readonly IAccountingPostingService _posting;
    private readonly IPermissionService _permissions;
    private readonly ITransactionRunner _tx;
    public ProductService(ErpDbContext db, IAccountingPostingService posting, IPermissionService permissions, ITransactionRunner tx) : base(db)
    {
        _posting = posting; _permissions = permissions; _tx = tx;
    }
    protected override string Label => Messages.LabelProduct;
    protected override bool Transactional => true;

    protected override IQueryable<Product> ApplySearch(IQueryable<Product> q, string t)
        => q.Where(p => p.Sku.Contains(t) || p.NameAr.Contains(t) || p.NameEn.Contains(t) || (p.Barcode != null && p.Barcode.Contains(t)));

    protected override IQueryable<Product> ApplyFilters(IQueryable<Product> q, PaginationParams p)
        => string.IsNullOrWhiteSpace(p.Status) ? q : q.Where(x => x.Category == p.Status); // Status = رمز التصنيف في شاشة الأصناف

    /// <summary>طول المفتاح المفهرس BarcodeLookupKey (LEFT([Barcode], 450)).</summary>
    private const int BarcodeLookupKeyLength = 450;

    /// <summary>
    /// الباركود مستخدم لصنف آخر: المطابقة بالقيمة الأصلية كما هي، ويُضاف المفتاح المفهرس حين يساوي الباركود كاملاً
    /// (حتى 450 حرفاً) ليُبحث بالفهرس بدل مسح الجدول؛ الأطول يُقارن بالقيمة الأصلية وحدها كما كان.
    /// </summary>
    /// <summary>الباركود مستخدم في صنف آخر: باركوده الرئيسي أو أحد باركودات وحداته (الباركود فريد في المنشأة كلها).</summary>
    private async Task<bool> BarcodeInUseAsync(string barcode, Guid? exceptId, CancellationToken ct)
        => (barcode.Length <= BarcodeLookupKeyLength
                ? await Db.Set<Product>().AnyAsync(p => p.BarcodeLookupKey == barcode && p.Barcode == barcode && (exceptId == null || p.Id != exceptId), ct)
                : await Db.Set<Product>().AnyAsync(p => p.Barcode == barcode && (exceptId == null || p.Id != exceptId), ct))
            || await Db.Set<ProductUnitBarcode>().AnyAsync(b => b.Barcode == barcode && (exceptId == null || b.ProductId != exceptId), ct);

    protected override async Task ValidateAsync(CreateProductDto d, Product? existing, CancellationToken ct)
    {
        var errors = FieldErrors(d);
        if (errors.Count > 0) throw new ValidationFailedException(errors[0], errors);

        if (await Db.Set<Product>().AnyAsync(p => p.Sku == d.Sku && (existing == null || p.Id != existing.Id), ct))
            throw new ConflictException(Messages.SkuInUse);
        if (!string.IsNullOrWhiteSpace(d.Barcode) && await BarcodeInUseAsync(d.Barcode, existing?.Id, ct))
            throw new ConflictException(Messages.BarcodeInUse);
        if (!string.IsNullOrWhiteSpace(d.Category) && !await Db.Set<ProductCategory>().AnyAsync(c => c.Code == d.Category, ct))
            throw new ValidationFailedException(Messages.ProductCategoryNotFound);
        if (!string.IsNullOrWhiteSpace(d.Unit) && !await Db.Set<UnitOfMeasure>().AnyAsync(u => u.Code == d.Unit, ct))
            throw new ValidationFailedException(Messages.UnitOfMeasureNotFound);
        await ValidateUnitsAsync(d, existing, ct);
        await ValidateItemTypeAsync(d, existing, ct);
    }

    /// <summary>
    /// الوحدات البديلة ووحدة البيع الافتراضية: كل وحدة من دليل الوحدات، غير الأساسية، بلا تكرار، ومعاملها أكبر من صفر؛ ووحدة البيع
    /// الأساسية أو إحدى البديلة. أسطر المستندات تحفظ لقطة وحدتها ومعاملها، فتعديل الوحدات لا يغيّر مستنداً قائماً.
    /// </summary>
    private async Task ValidateUnitsAsync(CreateProductDto d, Product? existing, CancellationToken ct)
    {
        var baseUnit = d.Unit?.Trim() ?? string.Empty;
        if (d.Units != null)
        {
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (var i = 0; i < d.Units.Count; i++)
            {
                var u = d.Units[i];
                u.UnitCode = u.UnitCode?.Trim() ?? string.Empty;
                u.SortOrder = i;
                if (u.UnitCode.Length == 0) throw new ValidationFailedException(Messages.ProductUnitRequired);
                if (baseUnit.Length == 0) throw new ValidationFailedException(Messages.ProductBaseUnitRequired);
                if (string.Equals(u.UnitCode, baseUnit, StringComparison.OrdinalIgnoreCase) || !seen.Add(u.UnitCode))
                    throw new ValidationFailedException(string.Format(Messages.ProductUnitDuplicate, u.UnitCode));
                if (u.Factor <= 0) throw new ValidationFailedException(string.Format(Messages.ProductUnitFactorPositive, u.UnitCode));
                if (u.SellingPrice < 0 || u.PurchasePrice < 0) throw new ValidationFailedException(string.Format(Messages.ProductUnitPriceInvalid, u.UnitCode));
                u.Notes = string.IsNullOrWhiteSpace(u.Notes) ? null : u.Notes.Trim();
            }
            var codes = seen.ToList();
            if (codes.Count > 0)
            {
                var known = await Db.Set<UnitOfMeasure>().AsNoTracking().Where(x => codes.Contains(x.Code)).Select(x => x.Code).ToListAsync(ct);
                var unknown = codes.FirstOrDefault(c => !known.Contains(c, StringComparer.OrdinalIgnoreCase));
                if (unknown != null) throw new ValidationFailedException(Messages.UnitOfMeasureNotFound);
            }
        }

        await ValidateBarcodesAsync(d, existing, baseUnit, ct);

        d.SalesUnit = string.IsNullOrWhiteSpace(d.SalesUnit) ? null : d.SalesUnit.Trim();
        if (d.SalesUnit == null || string.Equals(d.SalesUnit, baseUnit, StringComparison.OrdinalIgnoreCase)) { d.SalesUnit = null; return; }
        var alternatives = d.Units?.Select(u => u.UnitCode)
            ?? existing?.Units.Select(u => u.UnitCode) ?? Enumerable.Empty<string>();
        if (!alternatives.Contains(d.SalesUnit, StringComparer.OrdinalIgnoreCase))
            throw new ValidationFailedException(string.Format(Messages.ProductSalesUnitNotLinked, d.SalesUnit));
    }

    /// <summary>
    /// باركودات الوحدات: كل باركود لوحدة من وحدات الصنف (الأساسية أو البديلة المرسلة/الحالية)، غير فارغ وحتى 64 حرفاً، بلا تكرار
    /// في الصنف نفسه ولا مع باركوده الرئيسي، وغير مستخدم في صنف آخر. EAN-13 يُتحقق من رقمه، والنوع الفارغ يُستنتج من الرمز.
    /// </summary>
    private async Task ValidateBarcodesAsync(CreateProductDto d, Product? existing, string baseUnit, CancellationToken ct)
    {
        var units = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { baseUnit };
        foreach (var u in d.Units?.Select(x => x.UnitCode) ?? existing?.Units.Select(x => x.UnitCode) ?? Enumerable.Empty<string>()) units.Add(u);
        var main = d.Barcode?.Trim();
        if (d.Barcodes == null)
        {
            // الباركودات الحالية تبقى: لا تُترك لوحدة حُذفت، ولا يطابقها الباركود الرئيسي الجديد
            var kept = existing?.Barcodes ?? new List<ProductUnitBarcode>();
            var orphan = kept.FirstOrDefault(b => !units.Contains(b.UnitCode));
            if (orphan != null) throw new ValidationFailedException(string.Format(Messages.ProductBarcodeUnitNotLinked, orphan.Barcode));
            if (!string.IsNullOrEmpty(main) && kept.Any(b => b.Barcode == main)) throw new ConflictException(Messages.BarcodeInUse);
            return;
        }
        var seen = new HashSet<string>(StringComparer.Ordinal);
        if (!string.IsNullOrEmpty(main)) seen.Add(main);
        for (var i = 0; i < d.Barcodes.Count; i++)
        {
            var b = d.Barcodes[i];
            b.Barcode = b.Barcode?.Trim() ?? string.Empty;
            b.UnitCode = b.UnitCode?.Trim() ?? string.Empty;
            b.SortOrder = i;
            if (b.Barcode.Length == 0 || b.Barcode.Length > 64) throw new ValidationFailedException(Messages.ProductBarcodeInvalid);
            var unit = units.FirstOrDefault(u => string.Equals(u, b.UnitCode, StringComparison.OrdinalIgnoreCase));
            if (unit == null) throw new ValidationFailedException(string.Format(Messages.ProductBarcodeUnitNotLinked, b.Barcode));
            b.UnitCode = unit;
            b.BarcodeType = string.IsNullOrWhiteSpace(b.BarcodeType) ? (Ean13.IsValid(b.Barcode) ? ProductBarcodeTypes.Ean13 : ProductBarcodeTypes.Code128) : b.BarcodeType.Trim().ToLowerInvariant();
            if (!ProductBarcodeTypes.IsValid(b.BarcodeType)) throw new ValidationFailedException(Messages.ProductBarcodeInvalid);
            if (b.BarcodeType == ProductBarcodeTypes.Ean13 && !Ean13.IsValid(b.Barcode))
                throw new ValidationFailedException(string.Format(Messages.ProductBarcodeEan13Invalid, b.Barcode));
            if (!seen.Add(b.Barcode)) throw new ConflictException(Messages.BarcodeInUse);
            if (await BarcodeInUseAsync(b.Barcode, existing?.Id, ct)) throw new ConflictException(Messages.BarcodeInUse);
        }
    }

    /// <summary>
    /// قراءة باركود: الباركود الرئيسي للصنف (الوحدة الأساسية) أو باركود إحدى وحداته، مع معامل الوحدة وسعر بيعها
    /// (سعرها المحدد، وإلا سعر الأساسية × المعامل). null = غير معروف.
    /// </summary>
    public async Task<ProductBarcodeMatchDto?> FindByBarcodeAsync(string code, CancellationToken ct = default)
    {
        code = code?.Trim() ?? string.Empty;
        if (code.Length == 0) return null;
        string unitCode;
        Guid productId;
        var extra = await Db.Set<ProductUnitBarcode>().AsNoTracking().Where(b => b.Barcode == code)
            .Select(b => new { b.ProductId, b.UnitCode }).FirstOrDefaultAsync(ct);
        if (extra != null) { productId = extra.ProductId; unitCode = extra.UnitCode; }
        else
        {
            var main = await (code.Length <= BarcodeLookupKeyLength
                    ? Db.Set<Product>().AsNoTracking().Where(p => p.BarcodeLookupKey == code && p.Barcode == code)
                    : Db.Set<Product>().AsNoTracking().Where(p => p.Barcode == code))
                .Select(p => new { p.Id, p.Unit }).FirstOrDefaultAsync(ct);
            if (main == null) return null;
            productId = main.Id; unitCode = main.Unit;
        }
        var product = await GetAsync(productId, ct);
        var unit = product.Units?.FirstOrDefault(u => string.Equals(u.UnitCode, unitCode, StringComparison.OrdinalIgnoreCase));
        var factor = unit?.Factor ?? 1m;
        return new ProductBarcodeMatchDto
        {
            Product = product, UnitCode = unit?.UnitCode ?? product.Unit, Factor = factor, Barcode = code,
            SellingPrice = unit?.SellingPrice ?? Math.Round(product.SellingPrice * factor, 4),
            PurchasePrice = unit?.PurchasePrice,
        };
    }

    /// <summary>
    /// باركود EAN-13 داخلي جديد غير مستخدم: بادئة 20 (نطاق الاستخدام الداخلي في GS1) ثم 10 أرقام عشوائية ثم رقم التحقق.
    /// </summary>
    public async Task<string> GenerateBarcodeAsync(CancellationToken ct = default)
    {
        for (var attempt = 0; attempt < 20; attempt++)
        {
            var body = "20" + System.Security.Cryptography.RandomNumberGenerator.GetInt32(0, 1_000_000_000).ToString("D9")
                + System.Security.Cryptography.RandomNumberGenerator.GetInt32(0, 10);
            var code = body + Ean13.CheckDigit(body);
            if (!await BarcodeInUseAsync(code, null, ct)) return code;
        }
        throw new ConflictException(Messages.BarcodeInUse);
    }

    /// <summary>المكونات المتحقق منها لهذا الحفظ (تُكتب بعد حفظ الصنف)؛ null = لا تغيير على مكوناته.</summary>
    private List<ProductComponentDto>? _pendingComponents;

    /// <summary>
    /// طبيعة الصنف ومكوناته: الخدمي والمجمّع والمركّب بلا رصيد ولا تتبّع تشغيلات؛ تحويل صنف له حركات مخزنية إلى طبيعة بلا رصيد ممنوع
    /// (يبقى رصيده وقيمته بلا صنف يحملهما)، وتحويل صنف له مكونات إلى طبيعة بلا مكونات يحذفها.
    /// </summary>
    private async Task ValidateItemTypeAsync(CreateProductDto d, Product? existing, CancellationToken ct)
    {
        var type = ProductItemTypes.Normalize(d.ItemType);
        if (!ProductItemTypes.IsValid(type)) throw new ValidationFailedException("طبيعة الصنف غير صالحة.");
        d.ItemType = type;
        if (!ProductItemTypes.TracksStock(type))
        {
            d.TrackBatches = false; d.TrackExpiry = false; d.MinStockLevel = 0;
            if (existing != null && ProductItemTypes.TracksStock(existing.ItemType)
                && (existing.CurrentStock != 0 || await Db.Set<StockMovement>().AnyAsync(m => m.ItemId == existing.Id, ct)))
                throw new ConflictException($"«{existing.NameAr}» له حركات مخزنية: لا يتحول إلى صنف بلا رصيد (خدمي أو مجمّع أو مركّب).");
            if (existing != null && ProductItemTypes.TracksStock(existing.ItemType)
                && await Db.Set<ProductComponent>().AnyAsync(c => c.ComponentProductId == existing.Id, ct)
                && type != ProductItemTypes.Service)
                throw new ConflictException($"«{existing.NameAr}» مكوّن في صنف آخر: لا يتحول إلى صنف مجمّع أو مركّب.");
        }
        if (type == ProductItemTypes.Service && existing != null
            && await Db.Set<ProductComponent>().AnyAsync(c => c.ComponentProductId == existing.Id && c.ProductId != existing.Id
                && Db.Set<Product>().Any(p => p.Id == c.ProductId && (p.ItemType == ProductItemTypes.Kit || p.ItemType == ProductItemTypes.Composite)), ct))
            throw new ConflictException($"«{existing.NameAr}» مكوّن في صنف مجمّع أو مركّب: لا يتحول إلى خدمي.");

        if (d.Components != null)
            _pendingComponents = await ProductComponents.ValidateAsync(Db, existing?.Id, type, d.Components, ct);
        else if (!ProductItemTypes.HasComponents(type))
            _pendingComponents = new(); // طبيعة بلا مكونات: تُحذف مكوناته السابقة إن وُجدت
        else if (existing == null || !ProductItemTypes.HasComponents(existing.ItemType)
                 || (ProductItemTypes.SellsComponents(type) != ProductItemTypes.SellsComponents(existing.ItemType)))
        {
            // صنف جديد (أو تغيّرت طبيعته) بلا مكونات مرسلة: تُتحقق مكوناته الحالية بطبيعته الجديدة
            var current = existing == null ? new List<ProductComponentDto>() : (await ProductComponents.DescribeAsync(Db, existing.Id, ct)).Lines;
            _pendingComponents = await ProductComponents.ValidateAsync(Db, existing?.Id, type, current, ct);
        }
    }

    public override async Task<ProductDto> GetAsync(Guid id, CancellationToken ct = default)
    {
        var dto = await base.GetAsync(id, ct);
        dto.ItemType = ProductItemTypes.Normalize(dto.ItemType);
        if (ProductItemTypes.HasComponents(dto.ItemType))
        {
            var (lines, cost) = await ProductComponents.DescribeAsync(Db, id, ct);
            dto.Components = lines;
            dto.EstimatedComponentsCost = cost;
        }
        else dto.Components = new();
        return dto;
    }

    private async Task WritePendingComponentsAsync(Guid productId, CancellationToken ct)
    {
        if (_pendingComponents == null) return;
        var lines = _pendingComponents;
        _pendingComponents = null;
        await ProductComponents.ReplaceAsync(Db, productId, lines, ct);
    }

    /// <summary>قواعد حقول الصنف التي لا تحتاج قاعدة البيانات (مشتركة بين الحفظ المفرد والاستيراد الجماعي).</summary>
    private static List<string> FieldErrors(CreateProductDto d)
    {
        var errors = new List<string>();
        d.ItemType = ProductItemTypes.Normalize(d.ItemType);
        if (!ProductItemTypes.IsValid(d.ItemType)) errors.Add("طبيعة الصنف غير صالحة.");
        if (string.IsNullOrWhiteSpace(d.Sku)) errors.Add(Messages.SkuRequired);
        if (string.IsNullOrWhiteSpace(d.NameAr)) errors.Add(Messages.ProductArabicNameRequired);
        if (d.SellingPrice < 0 || d.StandardCost < 0 || d.MinStockLevel < 0 || d.WeightKg < 0) errors.Add(Messages.PricesAndReorderCannotBeNegative);
        if (d.VatRate is < 0 or > 100) errors.Add(Messages.VatRateRange);
        if (d.ShelfLifeDays is < 0 || d.ExpiryAlertDays < 0) errors.Add(Messages.PricesAndReorderCannotBeNegative);
        if (d.ExciseTaxRate is < 0 or > 100 || d.ExciseRetailPrice < 0 || d.ExciseStandardPrice < 0)
            errors.Add("نسبة الضريبة الانتقائية بين 0 و100 والأسعار المرجعية لا تكون سالبة.");
        if (d.ExciseTaxRate > 0 && d.ExciseRetailPrice <= 0 && d.ExciseStandardPrice <= 0)
            errors.Add("الصنف الخاضع للضريبة الانتقائية يحتاج سعر تجزئة محدداً أو سعراً قياسياً معتمداً.");
        if (!Enum.IsDefined(d.VatCategory)) errors.Add("التصنيف الضريبي غير صالح.");
        else if (d.VatCategory == VatCategory.MarginScheme) errors.Add(Messages.ProductMarginSchemeNotAllowed); // من بطاقة السيارة وحدها
        else if (d.VatCategory == VatCategory.Standard) d.VatExemptionReasonCode = null;
        else
        {
            // صنف صفري أو معفى أو خارج النطاق: بلا ضريبة، وسببه برمز الهيئة يطابق تصنيفه (يحمله كل سطر يبيع به)
            var reason = ERP.Service.Services.Accounting.VatExemptionReasons.Find(d.VatExemptionReasonCode);
            if (reason == null) errors.Add("سبب الصفرية أو الإعفاء مطلوب للصنف غير الخاضع للضريبة.");
            else if (reason.Category != d.VatCategory) errors.Add("سبب الإعفاء لا يطابق التصنيف الضريبي للصنف.");
            else d.VatExemptionReasonCode = reason.Code;
            d.VatRate = 0;
        }
        return errors;
    }

    private const int ImportSaveBatch = 1000;

    /// <summary>
    /// استيراد جماعي سريع لملفات كبيرة (مئات آلاف الأصناف): الرموز والباركودات والتصنيفات والوحدات تُحمَّل مرة واحدة،
    /// والحفظ على دفعات، وعدّاد التصنيفات يُعاد حسابه مرة واحدة في النهاية بدل كل صف.
    /// - التصنيف يُقبل برمزه أو باسمه، وإن لم يوجد يُنشأ تلقائياً باسمه كما في الملف.
    /// - الصف بلا رمز صنف يأخذ رمزاً فريداً تلقائياً (SKU-n).
    /// صف فاشل لا يوقف البقية، ورقم الصف = ترتيبه في الدفعة + 2 (كما في CrudService).
    /// </summary>
    public override async Task<ImportResultDto> ImportAsync(List<CreateProductDto> items, CancellationToken ct = default)
    {
        var result = new ImportResultDto { TotalRows = items.Count };
        if (items.Count == 0) return result;

        var skus = new HashSet<string>(await Db.Set<Product>().AsNoTracking().Select(p => p.Sku).ToListAsync(ct), StringComparer.OrdinalIgnoreCase);
        var barcodes = new HashSet<string>(
            await Db.Set<Product>().AsNoTracking().Where(p => p.Barcode != null && p.Barcode != "").Select(p => p.Barcode!).ToListAsync(ct),
            StringComparer.OrdinalIgnoreCase);
        var units = new HashSet<string>(await Db.Set<UnitOfMeasure>().AsNoTracking().Select(u => u.Code).ToListAsync(ct), StringComparer.OrdinalIgnoreCase);
        var categoryByKey = await ResolveImportCategoriesAsync(items, ct);
        var nextSku = 1001;

        var autoDetect = Db.ChangeTracker.AutoDetectChangesEnabled;
        Db.ChangeTracker.AutoDetectChangesEnabled = false;
        var pending = new List<(Product Entity, ImportRowResult Row)>();
        try
        {
            for (var i = 0; i < items.Count; i++)
            {
                var d = items[i];
                var row = new ImportRowResult { RowNumber = i + 2 };
                result.Results.Add(row);

                d.Sku = d.Sku?.Trim() ?? string.Empty;
                d.Barcode = string.IsNullOrWhiteSpace(d.Barcode) ? null : d.Barcode.Trim();
                d.NameAr = d.NameAr?.Trim() ?? string.Empty;
                d.NameEn = d.NameEn?.Trim() ?? string.Empty;
                d.Unit = d.Unit?.Trim() ?? string.Empty;
                if (d.Sku.Length == 0)
                {
                    while (skus.Contains($"SKU-{nextSku}")) nextSku++;
                    d.Sku = $"SKU-{nextSku++}";
                }
                d.Category = categoryByKey.TryGetValue(CategoryKey(d.Category), out var code) ? code : string.Empty;

                var error = FieldErrors(d).FirstOrDefault();
                // الاستيراد للأصناف بلا مكونات: المجمّع والمركّب والمنتج الصناعي تُعرَّف مكوناتها من شاشة الصنف
                if (error == null && ProductItemTypes.HasComponents(d.ItemType))
                    error = "الصنف المجمّع أو المركّب أو المنتج الصناعي يُعرَّف من شاشة الصنف بمكوناته، لا بالاستيراد.";
                if (error == null && d.ItemType == ProductItemTypes.Service) { d.TrackBatches = false; d.TrackExpiry = false; }
                if (error == null && skus.Contains(d.Sku)) error = Messages.SkuInUse;
                if (error == null && d.Barcode != null && barcodes.Contains(d.Barcode)) error = Messages.BarcodeInUse;
                if (error == null && d.Unit.Length > 0 && !units.Contains(d.Unit)) error = Messages.UnitOfMeasureNotFound;
                if (error != null)
                {
                    row.Error = error;
                    continue;
                }

                skus.Add(d.Sku);
                if (d.Barcode != null) barcodes.Add(d.Barcode);
                var entity = Mapper.Map<Product>(d);
                if (entity.Id == Guid.Empty) entity.Id = Guid.NewGuid();
                await OnCreatingAsync(entity, d, ct);
                Db.Set<Product>().Add(entity);
                pending.Add((entity, row));

                if (pending.Count >= ImportSaveBatch) await SaveImportBatchAsync(pending, ct);
            }
            await SaveImportBatchAsync(pending, ct);
        }
        finally
        {
            Db.ChangeTracker.AutoDetectChangesEnabled = autoDetect;
        }

        result.SuccessCount = result.Results.Count(r => r.Success);
        result.FailedCount = result.TotalRows - result.SuccessCount;
        await RecountAsync(ct);
        return result;
    }

    /// <summary>يحفظ دفعة الاستيراد؛ فشلها (قيد فريد مثلاً) يُسجَّل على صفوفها فقط ويستمر الاستيراد.</summary>
    private async Task SaveImportBatchAsync(List<(Product Entity, ImportRowResult Row)> pending, CancellationToken ct)
    {
        if (pending.Count == 0) return;
        try
        {
            await SaveAsync(ct);
            foreach (var (entity, row) in pending) { row.Success = true; row.Id = entity.Id; }
        }
        catch (Exception ex) when (ex is ConflictException or DbUpdateException)
        {
            var message = ex is ConflictException ? ex.Message : $"خطأ غير متوقع أثناء حفظ {Label}.";
            foreach (var (_, row) in pending) row.Error = message;
        }
        finally
        {
            pending.Clear();
            Db.ChangeTracker.Clear(); // لا تتراكم آلاف الكيانات المتتبَّعة بين الدفعات
        }
    }

    /// <summary>
    /// يربط قيمة التصنيف في كل صف (رمز أو اسم) برمز تصنيف قائم، وينشئ تصنيفاً جديداً لكل اسم غير معرّف.
    /// المفتاح موحّد (بلا مسافات/تشكيل، وتوحيد الألف والتاء المربوطة والياء) فلا يتكرر التصنيف بفروق كتابة بسيطة.
    /// </summary>
    private async Task<Dictionary<string, string>> ResolveImportCategoriesAsync(List<CreateProductDto> items, CancellationToken ct)
    {
        var existing = await Db.Set<ProductCategory>().AsNoTracking().ToListAsync(ct);
        var map = new Dictionary<string, string>();
        foreach (var c in existing) map.TryAdd(CategoryKey(c.Code), c.Code);
        foreach (var c in existing) map.TryAdd(CategoryKey(c.NameAr), c.Code);
        foreach (var c in existing.Where(c => !string.IsNullOrWhiteSpace(c.NameEn))) map.TryAdd(CategoryKey(c.NameEn), c.Code);

        var codes = new HashSet<string>(existing.Select(c => c.Code), StringComparer.OrdinalIgnoreCase);
        var next = existing
            .Select(c => System.Text.RegularExpressions.Regex.Match(c.Code, @"^CAT-(\d+)$"))
            .Where(m => m.Success)
            .Select(m => int.TryParse(m.Groups[1].Value, out var n) ? n : 0)
            .DefaultIfEmpty(0).Max() + 1;

        var created = 0;
        foreach (var raw in items.Select(i => i.Category))
        {
            var key = CategoryKey(raw);
            if (key.Length == 0 || map.ContainsKey(key)) continue;
            string code;
            do code = $"CAT-{next++:000}"; while (codes.Contains(code));
            codes.Add(code);
            var name = System.Text.RegularExpressions.Regex.Replace(raw!.Trim(), @"\s+", " ");
            Db.Set<ProductCategory>().Add(new ProductCategory { Id = Guid.NewGuid(), Code = code, NameAr = name, NameEn = name });
            map[key] = code;
            created++;
        }
        if (created > 0)
        {
            await SaveAsync(ct);
            Db.ChangeTracker.Clear();
        }
        return map;
    }

    private static string CategoryKey(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return string.Empty;
        var sb = new System.Text.StringBuilder(value.Length);
        foreach (var ch in value.Trim().ToLowerInvariant())
        {
            if (char.IsWhiteSpace(ch) || ch is '_' or '-' or '.' or ':' or '*' or '(' or ')' or '#' or '/' or '\\' or '[' or ']') continue;
            if (ch is >= 'ً' and <= 'ْ' or 'ـ') continue; // تشكيل وتطويل
            sb.Append(ch switch { 'أ' or 'إ' or 'آ' => 'ا', 'ة' => 'ه', 'ى' => 'ي', _ => ch });
        }
        return sb.ToString();
    }

    protected override Task OnCreatingAsync(Product e, CreateProductDto d, CancellationToken ct)
    {
        // الرصيد والتكلفة تتغيّر بحركات المخزون فقط؛ الرصيد الافتتاحي يدخل عبر حركة تسوية.
        e.CurrentStock = 0; e.AverageCost = 0; e.LastPurchaseCost = 0;
        return Task.CompletedTask;
    }

    protected override async Task OnUpdatingAsync(Product e, UpdateProductDto d, CancellationToken ct)
    {
        var o = Db.Entry(e).OriginalValues;
        e.CurrentStock = o.GetValue<decimal>(nameof(Product.CurrentStock));
        e.AverageCost = o.GetValue<decimal>(nameof(Product.AverageCost));
        e.LastPurchaseCost = o.GetValue<decimal>(nameof(Product.LastPurchaseCost));

        await ApplyBatchTrackingChangeAsync(e, o.GetValue<bool>(nameof(Product.TrackBatches)) || o.GetValue<bool>(nameof(Product.TrackExpiry)), ct);

        // التكلفة المعيارية لصنف دخل حركة أو مستنداً لا يغيّرها إلا صاحب صلاحية إعادة التقييم
        if (e.StandardCost != o.GetValue<decimal?>(nameof(Product.StandardCost)) && await IsUsedAsync(e.Id, ct)
            && !await _permissions.HasPermissionAsync(PermissionService.ItemStandardCostScreenId, ScreenAction.Edit, ct))
            throw new ForbiddenException(string.Format(Messages.StandardCostLockedForUsedItem, e.NameAr));

        // بالتكلفة المعيارية: تغيير المعيارية يعيد تسعير الرصيد القائم بها فوراً، وفرق قيمته قيد إعادة تقييم
        if (e.StandardCost is not { } standard || standard == e.AverageCost || !ProductItemTypes.TracksStock(e.ItemType)) return;
        var method = await Db.Set<CostingPolicy>().AsNoTracking().Select(p => (CostingMethod?)p.Method).FirstOrDefaultAsync(ct);
        if (method != CostingMethod.Standard) return;
        var before = InventoryValuation.Value(e);
        e.AverageCost = standard;
        var description = $"إعادة تقييم {e.NameAr} بسعر التكلفة {standard:0.####}";
        InventoryValuation.AddRevaluation(Db, e, InventoryValuation.Value(e) - before, "STD-COST", description, e.Id);
        await InventoryValuation.PostRevaluationAsync(Db, _posting, new[] { (e.Id, InventoryValuation.Value(e) - before) }, description, e.Id, ct);
    }

    protected override async Task OnCreatedAsync(Product e, CancellationToken ct)
    {
        await WritePendingComponentsAsync(e.Id, ct);
        await RecountAsync(ct);
    }

    protected override Task OnUpdatedAsync(Product e, CancellationToken ct) => WritePendingComponentsAsync(e.Id, ct);

    /// <summary>
    /// تفعيل تتبّع التشغيلات لصنف برصيد قائم: رصيد كل موقع يدخل تشغيلة «رصيد افتتاحي» بلا صلاحية (فيبقى مجموع التشغيلات = الرصيد)،
    /// ثم تُستهلك أولاً بعد التشغيلات المؤرخة. الإيقاف ممنوع وفي التشغيلات رصيد (تبقى الأرصدة بلا تتبّع ثم تنفصل عن الرصيد).
    /// </summary>
    private async Task ApplyBatchTrackingChangeAsync(Product e, bool wasTracking, CancellationToken ct)
    {
        // التتبّع بالتشغيلات: برقم (TrackBatches) أو بالصلاحية وحدها (TrackExpiry)
        if (wasTracking == e.TracksLots) return;
        if (!e.TracksLots)
        {
            if (await Db.Set<BatchStock>().AnyAsync(s => s.ItemId == e.Id && s.Quantity != 0, ct))
                throw new ConflictException(string.Format(Messages.BatchTrackingCannotBeDisabled, e.NameAr));
            return;
        }
        var balances = await Db.Set<WarehouseStock>().Where(s => s.ItemId == e.Id && s.Quantity != 0).ToListAsync(ct);
        if (balances.Count == 0) return;
        var opening = await ItemBatches.OpeningAsync(Db, e.Id, ct);
        foreach (var b in balances)
        {
            var already = await Db.Set<BatchStock>().Where(s => s.ItemId == e.Id && s.WarehouseId == b.WarehouseId).SumAsync(s => s.Quantity, ct);
            if (b.Quantity - already != 0) await ItemBatches.ApplyAsync(Db, opening, b.WarehouseId, b.Quantity - already, ct);
        }
    }

    protected override async Task OnDeletingAsync(Product e, CancellationToken ct)
    {
        if (await Db.Set<StockMovement>().AnyAsync(m => m.ItemId == e.Id, ct))
            throw new ConflictException(Messages.CannotDeleteProductWithMovements);
        if (await Db.Set<InvoiceItemBase>().AnyAsync(i => i.ItemId == e.Id, ct))
            throw new ConflictException(Messages.CannotDeleteProductUsedInInvoices);
        var owner = await Db.Set<ProductComponent>().Where(c => c.ComponentProductId == e.Id)
            .Join(Db.Set<Product>(), c => c.ProductId, p => p.Id, (c, p) => p.NameAr).FirstOrDefaultAsync(ct);
        if (owner != null) throw new ConflictException($"«{e.NameAr}» مكوّن في الصنف «{owner}»: احذفه من مكوناته أولاً.");
        if (await Db.Set<ProductionOrder>().AnyAsync(o => o.ProductId == e.Id, ct)
            || await Db.Set<ProductionOrderLine>().AnyAsync(l => l.ComponentProductId == e.Id, ct))
            throw new ConflictException($"«{e.NameAr}» مستخدم في مستندات تصنيع ولا يُحذف.");
        if (await Db.Set<InventoryVoucherLine>().AnyAsync(l => l.ItemId == e.Id, ct))
            throw new ConflictException($"«{e.NameAr}» مستخدم في فواتير صرف أو استلام مخزني ولا يُحذف.");
        Db.RemoveRange(await Db.Set<ProductComponent>().Where(c => c.ProductId == e.Id).ToListAsync(ct));
        // بند مكتبة المقاولات المرتبط به يبقى بلا صنف خدمي
        foreach (var w in await Db.Set<WorkItem>().Where(w => w.ProductId == e.Id).ToListAsync(ct)) w.ProductId = null;
    }

    /// <summary>
    /// وحدة بديلة جديدة على بطاقة الصنف من سطر مستند («إضافة وحدة» في قائمة الوحدات): من دليل الوحدات، غير الأساسية ولا مكررة،
    /// ومعاملها أكبر من صفر؛ تُضاف آخر الوحدات ولا تمس بقية الصنف. أسطر المستندات القائمة تحفظ لقطة وحدتها فلا تتأثر.
    /// </summary>
    public async Task<ProductDto> AddUnitAsync(Guid id, ProductUnitDto unit, CancellationToken ct = default)
    {
        var product = await Db.Set<Product>().FirstOrDefaultAsync(p => p.Id == id, ct)
            ?? throw new NotFoundException(string.Format(Messages.EntityNotFound, Label));
        var code = unit.UnitCode?.Trim() ?? string.Empty;
        if (code.Length == 0) throw new ValidationFailedException(Messages.ProductUnitRequired);
        if (string.IsNullOrWhiteSpace(product.Unit)) throw new ValidationFailedException(Messages.ProductBaseUnitRequired);
        if (unit.Factor <= 0) throw new ValidationFailedException(string.Format(Messages.ProductUnitFactorPositive, code));
        var known = await Db.Set<UnitOfMeasure>().AsNoTracking().Where(u => u.Code == code).Select(u => u.Code).FirstOrDefaultAsync(ct)
            ?? throw new ValidationFailedException(Messages.UnitOfMeasureNotFound);
        var existing = await Db.Set<ProductUnit>().Where(u => u.ProductId == id).ToListAsync(ct);
        if (string.Equals(known, product.Unit, StringComparison.OrdinalIgnoreCase)
            || existing.Any(u => string.Equals(u.UnitCode, known, StringComparison.OrdinalIgnoreCase)))
            throw new ValidationFailedException(string.Format(Messages.ProductUnitDuplicate, known));
        Db.Add(new ProductUnit
        {
            ProductId = id, UnitCode = known, Factor = unit.Factor,
            SortOrder = existing.Count == 0 ? 0 : existing.Max(u => u.SortOrder) + 1,
        });
        await Db.SaveChangesAsync(ct);
        return await GetAsync(id, ct);
    }

    /// <summary>الصنف «مستخدم» إن دخل حركة مخزنية أو فاتورة (أو مرتجعها) أو نقطة بيع أو سند تسليم أو جرداً.</summary>
    public async Task<bool> IsUsedAsync(Guid id, CancellationToken ct = default)
        => await Db.Set<StockMovement>().AnyAsync(m => m.ItemId == id, ct)
            || await Db.Set<InvoiceItemBase>().AnyAsync(i => i.ItemId == id, ct)
            || await Db.Set<PosTransactionItem>().AnyAsync(i => i.ItemId == id, ct)
            || await Db.Set<PosSalesReturnItem>().AnyAsync(i => i.ItemId == id, ct)
            || await Db.Set<DeliveryNoteItem>().AnyAsync(i => i.ItemId == id, ct)
            || await Db.Set<DeliveryReturnItem>().AnyAsync(i => i.ItemId == id, ct)
            || await Db.Set<InventoryCountLine>().AnyAsync(l => l.ItemId == id, ct);

    public override async Task<ProductDto> UpdateAsync(Guid id, UpdateProductDto dto, CancellationToken ct = default)
    {
        var result = await base.UpdateAsync(id, dto, ct);
        await RecountAsync(ct);
        return result;
    }

    public Task<int> BulkUpdateVatCategoryAsync(BulkUpdateProductVatCategoryDto request, CancellationToken ct = default)
        => _tx.RunAsync(async token =>
        {
            var ids = request?.ProductIds?.Distinct().ToList() ?? new List<Guid>();
            if (ids.Count == 0 || ids.Count > 500)
                throw new ValidationFailedException("اختر من صنف واحد إلى 500 صنف للتعديل الضريبي الجماعي.");
            if (!Enum.IsDefined(request.VatCategory) || request.VatCategory == VatCategory.MarginScheme)
                throw new ValidationFailedException("التصنيف الضريبي المحدد غير صالح للأصناف العامة.");

            var reason = request.VatCategory == VatCategory.Standard
                ? null
                : ERP.Service.Services.Accounting.VatExemptionReasons.Find(request.VatExemptionReasonCode);
            if (request.VatCategory != VatCategory.Standard && (reason == null || reason.Category != request.VatCategory))
                throw new ValidationFailedException("سبب الإعفاء مطلوب ويجب أن يطابق التصنيف الضريبي.");

            var products = await Db.Set<Product>().Where(p => ids.Contains(p.Id)).ToListAsync(token);
            if (products.Count != ids.Count)
                throw new NotFoundException("تعذّر العثور على جميع الأصناف المحددة.");

            foreach (var product in products)
            {
                if (request.VatCategory == VatCategory.Standard && product.VatCategory != VatCategory.Standard && product.VatRate == 0)
                    product.VatRate = 15m;
                product.VatCategory = request.VatCategory;
                product.VatExemptionReasonCode = reason?.Code;
                if (request.VatCategory != VatCategory.Standard) product.VatRate = 0;
            }

            await Db.SaveChangesAsync(token);
            return products.Count;
        }, ct);

    public override async Task DeleteAsync(Guid id, CancellationToken ct = default)
    {
        await base.DeleteAsync(id, ct);
        await RecountAsync(ct);
    }

    private async Task RecountAsync(CancellationToken ct)
    {
        var counts = await Db.Set<Product>().GroupBy(p => p.Category).Select(g => new { Code = g.Key, N = g.Count() }).ToListAsync(ct);
        foreach (var c in await Db.Set<ProductCategory>().ToListAsync(ct))
            c.ItemCount = counts.FirstOrDefault(x => x.Code == c.Code)?.N ?? 0;
        await Db.SaveChangesAsync(ct);
    }
}
