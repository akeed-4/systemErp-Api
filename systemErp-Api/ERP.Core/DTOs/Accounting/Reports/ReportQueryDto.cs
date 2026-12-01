using ERP.Core.DTOs.Shared;

namespace ERP.Core.DTOs.Accounting;

public class ReportQueryDto
{
    public DateTime? DateFrom { get; set; }
    public DateTime? DateTo { get; set; }
    public Guid? ItemId { get; set; }
    public string? Category { get; set; }
    /// <summary>تقارير المخزون: موقع بعينه (تظهر تحويلاته)، وفارغ = المنشأة كلها.</summary>
    public Guid? WarehouseId { get; set; }

    /// <summary>كارت الصنف: نوع الحركة (purchase, sales, sales_return, purchase_return, adjustment, transfer)؛ فارغ = الكل.</summary>
    public string? MovementType { get; set; }

    /// <summary>التقرير التجاري: نوع المستند (sales, purchase, sales_return, purchase_return)؛ فارغ = الكل.</summary>
    public string? DocType { get; set; }

    /// <summary>تقرير النشاط التجاري: all | sales | purchases | vouchers.</summary>
    public string? ActivityType { get; set; }

    /// <summary>تقرير تفصيل الضريبة: رقم السند أو نوعه (InvoiceKind).</summary>
    public string? DocumentNumber { get; set; }
    public string? DocumentKind { get; set; }

    /// <summary>التقرير التجاري: وحدات النظام (accounting,pos أو car_showroom)؛ فارغ = كل الوحدات.</summary>
    public string? Module { get; set; }

    /// <summary>تفصيل مدفوعات المبيعات: رمز طريقة دفع من جدول طرق الدفع؛ فارغ = كل الطرق.</summary>
    public string? PaymentMethodCode { get; set; }

    /// <summary>بداية اليوم التالي لـ DateTo: المستندات تحمل وقتها، فالفترة تشمل يوم نهايتها كاملاً بشرط Date &lt; هذه القيمة.</summary>
    public DateTime? EndExclusive() => DateTo?.Date.AddDays(1);
}
