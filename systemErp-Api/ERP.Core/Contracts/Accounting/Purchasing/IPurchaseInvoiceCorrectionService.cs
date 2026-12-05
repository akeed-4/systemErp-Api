using ERP.Core.Contracts.Shared;
using ERP.Core.DTOs.Accounting;
using ERP.Core.DTOs.Shared;

namespace ERP.Core.Contracts.Accounting;

/// <summary>
/// مستند تصحيح فاتورة المشتريات المرحّلة: يعالج الفرق وحده (سعر/خصم/ضريبة بإشعار المورد، نقل مراكز تكلفة، أو فاتورة تكميلية لزيادة
/// الكمية) بتاريخه وقيده المستقلين، دون عكس الفاتورة ولا المساس بقيدها وحركتها.
/// </summary>
public interface IPurchaseInvoiceCorrectionService
{
    Task<PagedResult<PurchaseInvoiceCorrectionDto>> ListAsync(PaginationParams query, Guid? invoiceId, CancellationToken ct = default);
    Task<PurchaseInvoiceCorrectionDto> GetAsync(Guid id, CancellationToken ct = default);
    /// <summary>أثر تعديل الفاتورة: الكميات المستهلكة والمتاحة والأسعار السارية والتصحيحات القائمة والمسارات المسموحة.</summary>
    Task<PurchaseInvoiceCorrectionImpactDto> ImpactAsync(Guid invoiceId, CancellationToken ct = default);
    /// <summary>يحسب الفروق دون حفظ.</summary>
    Task<PurchaseInvoiceCorrectionDto> PreviewAsync(SavePurchaseInvoiceCorrectionDto dto, CancellationToken ct = default);
    Task<PurchaseInvoiceCorrectionDto> CreateAsync(SavePurchaseInvoiceCorrectionDto dto, CancellationToken ct = default);
    Task<PurchaseInvoiceCorrectionDto> UpdateAsync(Guid id, SavePurchaseInvoiceCorrectionDto dto, CancellationToken ct = default);
    /// <summary>قيد المسودة كما سيُرحَّل الآن: يُحاكى الترحيل في معاملة تُلغى (لا يُحفظ شيء).</summary>
    Task<PurchaseInvoiceCorrectionJournalDto> PreviewJournalAsync(Guid id, CancellationToken ct = default);
    /// <summary>يرحّل المسودة في معاملة واحدة بعد إعادة التحقق من حال الفاتورة الآن.</summary>
    Task<PurchaseInvoiceCorrectionDto> PostAsync(Guid id, CancellationToken ct = default);
    /// <summary>يلغي تصحيحاً مرحّلاً بقيد معاكس بتاريخ الإلغاء (وتعود تكلفة الحركة)، أو مسودة. زيادة الكمية لا تُلغى من هنا.</summary>
    Task<PurchaseInvoiceCorrectionDto> CancelAsync(Guid id, CancelPurchaseInvoiceCorrectionDto dto, CancellationToken ct = default);
    Task DeleteAsync(Guid id, CancellationToken ct = default);
}
