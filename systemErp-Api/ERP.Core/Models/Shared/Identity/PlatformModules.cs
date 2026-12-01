using ERP.Core.Contracts.Shared;

namespace ERP.Core.Models.Shared;

/// <summary>
/// وحدات المنتج التي يُرخَّص بها الاشتراك. الاشتراك يحمل مجموعة منها (مفاتيح نصية ثابتة)، ولا يُسمح باشتراك بلا وحدات.
/// </summary>
public static class PlatformModules
{
    /// <summary>
    /// التجارة العامة: عروض الأسعار والاتفاقيات والطلبات والعقود التجارية وإشعارات التسليم وطلبات الشراء.
    /// المحاسبة نفسها (حسابات، قيود، سندات، تقارير) والبيانات الأساسية مشتركة بين كل الوحدات وليست ضمن هذا المفتاح.
    /// </summary>
    public const string Accounting = "accounting";
    /// <summary>معارض السيارات: مركبات ومشتريات استيراد وعقود بيع وتقارير المعرض.</summary>
    public const string CarShowroom = "car_showroom";
    /// <summary>نقاط البيع: الورديات والبيع والمرتجعات والعروض والولاء. تُباع منفردة أو مع غيرها.</summary>
    public const string Pos = "pos";
    /// <summary>الموارد البشرية: ملفات الموظفين والإجازات والسلف والحضور ومسير الرواتب ونهاية الخدمة. تُباع كوحدة مستقلة.</summary>
    public const string Hr = "hr";
    /// <summary>
    /// إدارة المشاريع المحاسبية: البنود والمستخلصات والدفعات المقدمة والمحتجزات وفواتيرها وتحصيلها. وحدة دفاتر (لها قيود)،
    /// لكنها تتطلب النظام المحاسبي لأن فواتيرها وسنداتها من خدماته وشاشاته.
    /// </summary>
    public const string Projects = "projects";
    /// <summary>
    /// إرسال المستندات عبر WhatsApp Business من رقم المنشأة (ربط رسمي عبر Meta). إضافة تُمنح صراحةً كالموارد البشرية، لكنها
    /// ليست وحدة دفاتر: لا قيود ولا سندات ولا تقارير لها، فلا تدخل في <see cref="All"/> ولا يصح اشتراك بها وحدها.
    /// </summary>
    public const string WhatsApp = "whatsapp";
    /// <summary>
    /// المقاولات: المكتبة والمناقصات وعقود جدول الكميات ومشاريعها (المراحل والموارد والتقارير اليومية والمواد والمستخلصات).
    /// إضافة فوق النظام المحاسبي تُمنح صراحةً كالموارد البشرية، وسعرها باتفاق مع العميل لا ضمن سعر الباقة.
    /// </summary>
    public const string Construction = "construction";
    /// <summary>
    /// ورش السيارات: مركبات العملاء والاستقبال وأوامر العمل والتقديرات والفنيين وقطع الغيار والجودة والضمان.
    /// إضافة فوق النظام المحاسبي (فواتيرها وقيودها ومخزونها من خدماته)، تُمنح من «الوحدات» حتى يتقرر تسعيرها.
    /// </summary>
    public const string Workshop = "workshop";
    /// <summary>
    /// تأجير المعدات للعملاء: الفئات والتسعير والتوفر والحجوزات والعقود والتسليم والاستلام والفوترة الدورية والتأمينات.
    /// يمتد على سجل المعدات القائم (المشترك مع المقاولات) بلا سجل ثانٍ؛ إضافة فوق النظام المحاسبي تُمنح من «الوحدات».
    /// </summary>
    public const string EquipmentRental = "equipment_rental";

    /// <summary>
    /// الخياطة والتفصيل: قياسات العملاء ونسخها، وتصاميم الملابس، وأوامر التفصيل بقطعها، ومراحل الإنتاج والبروفات والتعديلات، وصرف
    /// الأقمشة وأجور الخياطين والتسليم. العميل والصنف والمخزون والفاتورة والقيد من خدماتها القائمة؛ إضافة فوق النظام المحاسبي.
    /// </summary>
    public const string Tailoring = "tailoring";

    /// <summary>الدليل المركزي للوحدات التي لها شاشات فعلية في النظام.</summary>
    public static readonly PlatformModuleDefinition[] Catalog =
    {
        new() { Number = 1, Key = Accounting, NameAr = "النظام المحاسبي", NameEn = "Accounting", DescriptionAr = "الحسابات والقيود والسندات والتقارير المالية.", DescriptionEn = "Accounts, journals, vouchers and financial reports.", Icon = "account_balance", SortOrder = 1 },
        new() { Number = 2, Key = CarShowroom, NameAr = "معارض السيارات", NameEn = "Car Showroom", DescriptionAr = "مخزون المركبات والشراء والاستيراد وعقود البيع وتقارير المعرض.", DescriptionEn = "Vehicle inventory, procurement, sales contracts and showroom reports.", Icon = "directions_car", SortOrder = 2 },
        new() { Number = 3, Key = Pos, NameAr = "نقاط البيع", NameEn = "Point of Sale", DescriptionAr = "البيع بالورديات والباركود والمرتجعات وطرق الدفع.", DescriptionEn = "Shift-based sales, barcode, returns and payment methods.", Icon = "point_of_sale", SortOrder = 3 },
        new() { Number = 4, Key = Hr, NameAr = "الموارد البشرية", NameEn = "Human Resources", DescriptionAr = "الموظفون والإجازات والحضور والسلف والرواتب ونهاية الخدمة.", DescriptionEn = "Employees, leaves, attendance, loans, payroll and end of service.", Icon = "groups", SortOrder = 4 },
        new() { Number = 6, Key = Construction, NameAr = "المقاولات", NameEn = "Construction", DescriptionAr = "المناقصات وعقود جدول الكميات والمشاريع والتقارير اليومية والمواد والمستخلصات. سعرها حسب الاتفاق.", DescriptionEn = "Tenders, BOQ contracts, projects, daily site reports, materials and certificates. Priced by agreement.", Icon = "engineering", SortOrder = 6 },
        new() { Number = 5, Key = WhatsApp, NameAr = "واتساب للأعمال", NameEn = "WhatsApp Business", DescriptionAr = "ربط رقم واتساب المنشأة وإرسال الفواتير للعملاء منه.", DescriptionEn = "Connect the company WhatsApp number and send invoices to customers from it.", Icon = "chat", SortOrder = 5 },
        new() { Number = 7, Key = Workshop, NameAr = "ورش السيارات", NameEn = "Automotive Workshop", DescriptionAr = "مركبات العملاء والاستقبال وأوامر العمل والتقديرات والفنيين وقطع الغيار والجودة والضمان.", DescriptionEn = "Customer vehicles, reception, work orders, estimates, technicians, spare parts, quality and warranty.", Icon = "car_repair", SortOrder = 7 },
        new() { Number = 8, Key = EquipmentRental, NameAr = "تأجير المعدات", NameEn = "Equipment Rental", DescriptionAr = "تسعير المعدات وتوفرها وحجوزاتها وعقود التأجير والتسليم والاستلام والفوترة الدورية والتأمينات.", DescriptionEn = "Equipment pricing, availability, bookings, rental contracts, handovers, periodic billing and deposits.", Icon = "front_loader", SortOrder = 8 },
        new() { Number = 9, Key = Tailoring, NameAr = "الخياطة والتفصيل", NameEn = "Tailoring & Garments", DescriptionAr = "قياسات العملاء وتصاميم الملابس وأوامر التفصيل ومراحل الإنتاج والبروفات والأقمشة وأجور الخياطين والتسليم.", DescriptionEn = "Customer measurements, garment designs, tailoring orders, production stages, fittings, fabrics, tailor labor and delivery.", Icon = "checkroom", SortOrder = 9 },
        new() { Number = 10, Key = Projects, NameAr = "إدارة المشاريع", NameEn = "Project Management", DescriptionAr = "إدارة المشاريع والبنود والمستخلصات والدفعات والفواتير والتحصيلات ضمن مساحة مستقلة.", DescriptionEn = "Manage projects, items, certificates, advances, invoices and collections in a dedicated workspace.", Icon = "work", SortOrder = 10 },
    };

    /// <summary>الإضافات: تُرخَّص مع وحدة دفاتر ولا تحمل قيوداً ولا تقارير.</summary>
    public static readonly string[] AddOns = { WhatsApp, Construction, Workshop, EquipmentRental, Tailoring };
    /// <summary>
    /// إضافات بسعر حسب الاتفاق مع العميل (لا تدخل في سعر الباقة، يمنحها مدير المنصة بعد الاتفاق). الورش والتأجير هنا حتى يتقرر
    /// تسعيرهما، فلا تُضافان لباقة قبل ذلك.
    /// </summary>
    public static readonly string[] PricedByAgreement = { Construction, Workshop, EquipmentRental, Tailoring };
    /// <summary>وحدات الدفاتر: وحدة القيد والسند والتقرير.</summary>
    public static readonly string[] All = Catalog.Select(module => module.Key).Except(AddOns).ToArray();
    /// <summary>كل ما يحمله الاشتراك: وحدات الدفاتر والإضافات.</summary>
    public static readonly string[] Licensable = Catalog.Select(module => module.Key).ToArray();
    public const string AllCsv = Accounting + "," + CarShowroom + "," + Pos + "," + Hr + "," + Projects;
    /// <summary>الوحدات التي تحملها الباقات والاشتراكات افتراضياً؛ الموارد البشرية إضافة تُمنح صراحةً عند شرائها.</summary>
    public const string DefaultCsv = Accounting + "," + CarShowroom + "," + Pos;

    /// <summary>يطبّع القائمة (حروف صغيرة، بلا تكرار، المعروف فقط، بترتيب ثابت). يرمي إن خلت من وحدة دفاتر أو فيها وحدة غير معروفة.</summary>
    public static string[] Normalize(IEnumerable<string>? modules)
    {
        var list = (modules ?? Array.Empty<string>()).Select(m => m?.Trim().ToLowerInvariant() ?? string.Empty).Where(m => m.Length > 0).Distinct().ToList();
        var unknown = list.Where(m => !Licensable.Contains(m)).ToList();
        if (unknown.Count > 0) throw new ValidationFailedException($"وحدة غير معروفة: {string.Join("، ", unknown)}.");
        if (!list.Any(All.Contains)) throw new ValidationFailedException("يجب اختيار وحدة واحدة على الأقل.");
        if (list.Contains(Construction) && !list.Contains(Accounting)) throw new ValidationFailedException("إضافة المقاولات تتطلب النظام المحاسبي.");
        if (list.Contains(Workshop) && !list.Contains(Accounting)) throw new ValidationFailedException("إضافة ورش السيارات تتطلب النظام المحاسبي.");
        if (list.Contains(EquipmentRental) && !list.Contains(Accounting)) throw new ValidationFailedException("إضافة تأجير المعدات تتطلب النظام المحاسبي.");
        if (list.Contains(Tailoring) && !list.Contains(Accounting)) throw new ValidationFailedException("إضافة الخياطة والتفصيل تتطلب النظام المحاسبي.");
        if (list.Contains(Projects) && !list.Contains(Accounting)) throw new ValidationFailedException("وحدة إدارة المشاريع تتطلب النظام المحاسبي.");
        return Licensable.Where(list.Contains).ToArray();
    }

    public static string[] Parse(string? csv)
        => string.IsNullOrWhiteSpace(csv) ? new[] { Accounting, Pos } : Licensable.Where(m => csv.Split(',', StringSplitOptions.TrimEntries).Contains(m)).ToArray();

    public static string ToCsv(IEnumerable<string> modules) => string.Join(",", modules);
}
