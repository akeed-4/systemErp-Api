namespace ERP.Core.Models.Shared;

/// <summary>نوع مستند قابل لإعداد ترقيمه: مفتاح عدّاده، اسمه، وحدته، بادئته الافتراضية، وهل يدعم الإدخال اليدوي.</summary>
public sealed record DocumentNumberType(string Key, string NameAr, string NameEn, string Module, string DefaultPrefix, bool ManualAllowed);

/// <summary>
/// أنواع المستندات المعروضة في إعداد الترقيم. مفاتيحها هي مفاتيح العدّادات نفسها التي تستخدمها الخدمات.
/// نوع غير مدرج يبقى على سلوكه القائم (بادئة صفه ونطاق المنشأة العام). القيود المولدة آلياً تبقى تلقائية دائماً:
/// اليدوي في journal_entry للقيود اليدوية فقط.
/// </summary>
public static class DocumentNumberTypes
{
    public static readonly IReadOnlyList<DocumentNumberType> All = new DocumentNumberType[]
    {
        new("sales_invoice", "فواتير المبيعات", "Sales invoices", "sales", "SINV-", true),
        new("sales_return", "مرتجعات المبيعات", "Sales returns", "sales", "SRET-", true),
        new("sales_quotation", "عروض أسعار المبيعات", "Sales quotations", "sales", "QT-", true),
        new("purchase_invoice", "فواتير المشتريات", "Purchase invoices", "purchases", "PINV-", true),
        new("purchase_return", "مرتجعات المشتريات", "Purchase returns", "purchases", "PRET-", true),
        new("purchase_quotation", "عروض أسعار المشتريات", "Purchase quotations", "purchases", "PQT-", true),
        new("purchase_order", "أوامر الشراء", "Purchase orders", "purchases", "PO-", true),
        new("purchase_rfq", "طلبات عروض الأسعار", "Requests for quotation", "purchases", "RFQ-", false),
        new("receipt_voucher", "سندات القبض", "Receipt vouchers", "accounting", "RV-", true),
        new("payment_voucher", "سندات الصرف", "Payment vouchers", "accounting", "PV-", true),
        new("journal_entry", "القيود اليومية", "Journal entries", "accounting", "JE-", true),
        new("material_requisition", "طلبات الشراء", "Purchase requisitions", "purchases", "REQ-", true),
        new("commercial_contract", "العقود", "Contracts", "contracts", "CON-", true),
        new("agreement", "الاتفاقيات", "Agreements", "contracts", "AGR-", true),
        new("delivery_note", "بيانات التسليم", "Delivery notes", "contracts", "DN-", true),
        new("goods_receipt", "سندات الاستلام", "Goods receipt notes", "contracts", "GRN-", true),
        new("delivery_return", "مرتجعات بيانات التسليم", "Delivery returns", "contracts", "DR-", true),
        new("contract_certificate", "مستخلصات الأعمال", "Progress certificates", "contracts", "CRT-", false),
        new("contract_variation", "أوامر التغيير", "Variation orders", "contracts", "VO-", false),
        new("inventory_count", "الجرد", "Inventory counts", "inventory", "IC-", true),
        new("stock_transfer", "التحويلات المخزنية", "Stock transfers", "inventory", "TRF-", true),
        new("production_order", "مستندات التصنيع", "Production orders", "inventory", "MFG-", true),
        new("inventory_issue", "فواتير الصرف المخزني", "Inventory issue invoices", "inventory", "IIS-", true),
        new("inventory_receipt", "فواتير الاستلام المخزني", "Inventory receipt invoices", "inventory", "IRC-", true),
        new("project_material_issue", "صرف مواد للمشاريع", "Project material issues", "contracts", "PMI-", true),
        new("equipment_maintenance", "أوامر صيانة المعدات", "Equipment work orders", "contracts", "EMO-", false),
        new("equipment_rental", "عقود إيجار المعدات", "Equipment rental contracts", "contracts", "ERC-", false),
        // ورش السيارات وتأجير المعدات للعملاء (equipment_rental أعلاه = الاستئجار من المورد للمقاولات)
        new("workshop_reception", "استقبال المركبات", "Vehicle receptions", "workshop", "WRC-", false),
        new("work_order", "أوامر عمل الورشة", "Workshop work orders", "workshop", "WO-", false),
        new("rental_booking", "حجوزات التأجير", "Rental bookings", "rental", "RBK-", false),
        new("rental_contract", "عقود تأجير المعدات للعملاء", "Customer rental contracts", "rental", "RC-", true),
        new("rental_handover", "محاضر التسليم والاستلام", "Handover & return records", "rental", "RHO-", false),
        new("rental_transport", "مهام نقل المعدات", "Equipment transport jobs", "rental", "RTJ-", false),
        new("rental_billing", "فوترة التأجير", "Rental billing runs", "rental", "RB-", false),
        new("rental_timesheet", "كشوف ساعات المعدات", "Equipment timesheets", "rental", "RTS-", false),
        // الخياطة والتفصيل
        new("tailoring_order", "أوامر التفصيل", "Tailoring orders", "tailoring", "TO-", false),
        new("tailoring_delivery", "تسليمات الخياطة", "Tailoring deliveries", "tailoring", "TD-", false),
        // إدارة المشاريع
        new("project", "المشاريع", "Projects", "projects", "PRJ-", false),
        new("project_advance", "الدفعات المقدمة للمشاريع", "Project advances", "projects", "PA-", false),
        new("project_certificate", "مستخلصات المشاريع", "Project progress certificates", "projects", "PC-", false),
        new("car_procurement_order", "أوامر شراء السيارات", "Car purchase orders", "showroom", "CPO-", true),
        new("car_sales_contract", "عقود بيع السيارات", "Car sales contracts", "showroom", "CSC-", true),
    };

    public static DocumentNumberType? Find(string key) => All.FirstOrDefault(t => t.Key == key);
}
