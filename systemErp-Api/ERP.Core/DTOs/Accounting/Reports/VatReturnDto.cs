using ERP.Core.DTOs.Shared;
using System.Collections.Generic;

namespace ERP.Core.DTOs.Accounting;

public class VatReturnDto
{
    public DateTime FromDate { get; set; }
    public DateTime ToDate { get; set; }
    public List<VatReturnModelLineDto> ModelLines { get; set; } = new();
    // المبالغ بالعملة الأساسية، صافية من المرتجعات، ومصنّفة بحسب التصنيف الضريبي لكل سطر
    /// <summary>المبيعات الخاضعة للنسبة الأساسية، شاملةً سيارات هامش الربح (تفصيلها في <see cref="MarginSchemeSales"/>).</summary>
    public decimal StandardRatedSales { get; set; }
    /// <summary>منها: سيارات مستعملة مؤهلة بنظام هامش الربح (صافي السعر بعد الضريبة المضمَّنة) وضريبتها على الهامش.</summary>
    public decimal MarginSchemeSales { get; set; }
    public decimal MarginSchemeVat { get; set; }
    /// <summary>مبيعات محلية خاضعة لنسبة الصفر (دون الصادرات).</summary>
    public decimal ZeroRatedSales { get; set; }
    /// <summary>الصادرات (سطور صفرية بسبب تصدير سلع أو خدمات).</summary>
    public decimal ExportSales { get; set; }
    public decimal ExemptSales { get; set; }
    public decimal OutOfScopeSales { get; set; }
    /// <summary>ضريبة المخرجات شاملة تسويات القيود اليدوية.</summary>
    public decimal OutputVat { get; set; }
    /// <summary>تسويات ضريبة المخرجات بقيود يدوية في الفترة (موجبة = زيادة المستحق)، دون قيود السداد للهيئة.</summary>
    public decimal OutputVatAdjustments { get; set; }
    public decimal StandardRatedPurchases { get; set; }
    public decimal ZeroRatedPurchases { get; set; }
    public decimal ExemptPurchases { get; set; }
    public decimal OutOfScopePurchases { get; set; }
    /// <summary>ضريبة المدخلات شاملة تسويات القيود اليدوية.</summary>
    public decimal InputVat { get; set; }
    /// <summary>تسويات ضريبة المدخلات بقيود يدوية في الفترة (موجبة = زيادة القابل للخصم).</summary>
    public decimal InputVatAdjustments { get; set; }
    public decimal NetVatPayable { get; set; }
}

public class VatReturnModelLineDto
{
    public string RowKey { get; set; } = string.Empty;
    public decimal NetAmountAfterReturns { get; set; }
    public decimal Returns { get; set; }
    public decimal CreditNoteAmounts { get; set; }
    public decimal DebitNoteAmounts { get; set; }
    public decimal RevenueVouchers { get; set; }
    public decimal PurchaseExpenseVouchers { get; set; }
    public decimal PurchaseExpenseJournalEntries { get; set; }
    public decimal RevenueJournalEntries { get; set; }
}
