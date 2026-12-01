using ERP.Core.DTOs.Accounting;
using ERP.Core.DTOs.Shared;

namespace ERP.Core.Contracts.Accounting;

/// <summary>
/// مستند تجارة عامة بجدوله المستقل (مبيعات، مشتريات، مرتجع مبيعات، مرتجع مشتريات). النوع ثابت لكل خدمة،
/// وأي نوع آخر في الطلب يُستبدل بنوعها. فواتير المعارض لها IInvoiceService وجدولها.
/// </summary>
public interface ITradeDocumentService
{
    InvoiceKind Kind { get; }
    Task<PagedResult<InvoiceDto>> ListAsync(PaginationParams query, CancellationToken ct = default);
    Task<DevExtreme.AspNet.Data.ResponseModel.LoadResult> LoadAsync(DataSourceLoadOptions options, CancellationToken ct = default);
    Task<InvoiceDto> GetAsync(Guid id, CancellationToken ct = default);
    /// <summary>ينشئ المستند ويحسب الضريبة والإجماليات، ويرحّل القيد والمخزون إن لم يكن مسودة — في معاملة واحدة.</summary>
    Task<InvoiceDto> CreateAsync(CreateInvoiceDto request, CancellationToken ct = default);
    /// <summary>تعديل المسودة، أو المرحّل قبل إرساله للهيئة (يُعكس أثره ويُعاد ترحيله بنفس رقمه).</summary>
    Task<InvoiceDto> UpdateAsync(Guid id, UpdateInvoiceDto request, CancellationToken ct = default);
    Task<InvoiceDto> PostDraftAsync(Guid id, CancellationToken ct = default);
    Task DeleteAsync(Guid id, CancellationToken ct = default);
    Task<InvoiceJournalDto> PreviewJournalAsync(CreateInvoiceDto request, CancellationToken ct = default);
    Task<InvoiceJournalDto> GetJournalAsync(Guid id, CancellationToken ct = default);
    Task<ZatcaSubmitResultDto> SubmitToZatcaAsync(Guid id, CancellationToken ct = default);
    /// <summary>
    /// إرسال مستند أنشأته وحدة داخل معاملتها (فوترة العقود) بعد اكتمال تلك المعاملة، بقواعد الإرسال التلقائي: المطلوب إرساله ولم
    /// يُرسل فقط، والرفض أو تعذّر الاتصال يُحفظ على المستند ولا يُفشل العملية. يعيد المستند بحالته في الهيئة.
    /// </summary>
    Task<InvoiceDto> SubmitToZatcaIfRequestedAsync(Guid id, CancellationToken ct = default);
}

/// <summary>فواتير المبيعات (جدول SalesInvoice)، ومنها فواتير نقاط البيع.</summary>
public interface ISalesInvoiceService : ITradeDocumentService
{
    /// <summary>تغيير مراكز تكلفة فاتورة بيع مرحّلة (ولو أُرسلت للهيئة): يُعاد توزيع القيد بالمبالغ نفسها، بلا أثر مخزني ولا على الفاتورة الصادرة.</summary>
    Task<InvoiceDto> ReassignCostCentersAsync(Guid id, ReassignInvoiceCostCentersDto request, CancellationToken ct = default);
    /// <summary>التعديل المسموح بعد الترحيل والإرسال للهيئة: البائع ومراكز التكلفة وموقع الصرف وفق الضوابط المخزنية.</summary>
    Task<InvoiceDto> AmendPostedAsync(Guid id, AmendPostedSalesInvoiceDto request, CancellationToken ct = default);
    /// <summary>البائعون المتاحون (موظفون نشطون).</summary>
    Task<List<InvoiceSellerOptionDto>> SellerOptionsAsync(CancellationToken ct = default);
    /// <summary>بيانات المشتري من آخر فاتورة بيع (ثم بطاقة العميل) بالرقم الضريبي أو العنوان المختصر؛ null إن لم يوجد.</summary>
    Task<InvoicePartyLookupDto?> PartyLookupAsync(string? vatNumber, string? shortAddress, CancellationToken ct = default);
    /// <summary>جهات إرسال PDF الفاتورة للتوصيل: العميل، وأمين مستودع كل موقع صرف، والسائقون (موظفون نشطون بجوال).</summary>
    Task<List<InvoiceDeliveryContactDto>> DeliveryContactsAsync(Guid invoiceId, CancellationToken ct = default);
}

/// <summary>فواتير المشتريات (جدول PurchaseInvoice).</summary>
public interface IPurchaseInvoiceService : ITradeDocumentService
{
    Task<List<RentalInvoiceResourceDto>> RentalResourcesAsync(Guid supplierId, CancellationToken ct = default);
}

/// <summary>مرتجع لفاتورة مرحّلة من جدول أصله.</summary>
public interface ITradeReturnService : ITradeDocumentService
{
    /// <summary>مرتجع (إشعار دائن/مدين) كلي أو جزئي لفاتورة مرحّلة: الطريقة الوحيدة لإلغاء أثر فاتورة صادرة.</summary>
    Task<InvoiceDto> CreateFromInvoiceAsync(CreateReturnInvoiceRequestDto request, CancellationToken ct = default);
    /// <summary>معاينة المرتجع قبل إصداره (المتبقي لكل صنف وتسعير المختار) بلا أي أثر.</summary>
    Task<ReturnPreviewDto> PreviewReturnAsync(CreateReturnInvoiceRequestDto request, CancellationToken ct = default);
    /// <summary>تعديل مرتجع مرحّل لم يُرسل للهيئة (أو رفضته): يُعاد بناؤه من أصله ويُرحَّل برقمه وقيده نفسيهما.</summary>
    Task<InvoiceDto> UpdateReturnAsync(Guid id, CreateReturnInvoiceRequestDto request, CancellationToken ct = default);
    /// <summary>مدة الإرجاع بالأيام من إعدادات المنشأة لأصل هذا النوع (null = بلا حد).</summary>
    Task<int?> ReturnPeriodDaysAsync(CancellationToken ct = default);
}

/// <summary>مرتجعات المبيعات (جدول SalesReturn) على فواتير المبيعات.</summary>
public interface ISalesReturnService : ITradeReturnService { }

/// <summary>مرتجعات المشتريات (جدول PurchaseReturn) على فواتير المشتريات.</summary>
public interface IPurchaseReturnService : ITradeReturnService { }
