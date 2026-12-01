namespace ERP.Core.Models.Accounting;

/// <summary>نسبة ضريبة القيمة المضافة القياسية وتاريخ سريانها؛ تحفظ الفواتير النسبة السارية كلقطة على السطر.</summary>
public class VatRateConfiguration : BaseEntity
{
    public decimal Rate { get; set; }
    public DateTime EffectiveFrom { get; set; }
}
