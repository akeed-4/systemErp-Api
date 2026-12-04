using ERP.Service.Data;
using ERP.Core.Models.Shared;

namespace ERP.Service.Services.Accounting;

/// <summary>
/// سياسة المنشأة لتسليم المبيعات واستلام المشتريات (<see cref="AccountingSettings.SalesDeliveryManagementEnabled"/> و
/// <see cref="AccountingSettings.PurchaseReceiptManagementEnabled"/>). المعطّلة تمنع «غير مسلّمة/غير مستلمة» الجديدة والبيان/السند من
/// الفاتورة فقط؛ المستندات القائمة وحركاتها وقيودها لا تُمس، ودورة الاتفاقيات والبيانات المستقلة خارج نطاقها.
/// </summary>
internal static class DeliveryPolicy
{
    public static async Task<DeliveryPolicyDto> GetAsync(ErpDbContext db, CancellationToken ct)
        => await db.Set<AccountingSettings>().AsNoTracking()
               .Select(s => new DeliveryPolicyDto { SalesDeliveryEnabled = s.SalesDeliveryManagementEnabled, PurchaseReceiptEnabled = s.PurchaseReceiptManagementEnabled })
               .FirstOrDefaultAsync(ct)
           ?? new DeliveryPolicyDto();

    /// <summary>يرفض «غير مسلّمة/غير مستلمة» أو بياناً من فاتورة حين تكون الإدارة المقابلة معطّلة.</summary>
    public static async Task EnsureEnabledAsync(ErpDbContext db, bool purchase, CancellationToken ct)
    {
        var policy = await GetAsync(db, ct);
        if (purchase && !policy.PurchaseReceiptEnabled) throw new ValidationFailedException(Messages.PurchaseReceiptManagementDisabled);
        if (!purchase && !policy.SalesDeliveryEnabled) throw new ValidationFailedException(Messages.SalesDeliveryManagementDisabled);
    }

    /// <summary>
    /// عدد الفواتير «غير المسلّمة/غير المستلمة» المرحّلة التي بقي فيها ما يُسلَّم/يُستلم، بمعادلة المتبقي نفسها في شاشات المتابعة.
    /// التعطيل يُرفض ما دام أكبر من صفر، فلا يضيع تتبع كمية معلقة.
    /// </summary>
    public static async Task<int> PendingCountAsync(ErpDbContext db, bool purchase, CancellationToken ct)
    {
        if (purchase)
        {
            var invoices = await db.Set<PurchaseInvoice>().AsNoTracking().Include(i => i.Items)
                .Where(i => i.DeliveryDeferred && i.Kind == InvoiceKind.Purchase && i.Status == "posted" && !i.IsReturn && i.OriginalInvoiceId == null)
                .ToListAsync(ct);
            return invoices.Count == 0 ? 0
                : (await PurchaseReceiptQuantities.InvoiceReceiptStatusAsync(db, invoices, ct)).Values.Count(v => v.Remaining);
        }
        var sales = await db.Set<SalesInvoice>().AsNoTracking().Include(i => i.Items)
            .Where(i => i.DeliveryDeferred && i.Kind == InvoiceKind.Sales && i.Status == "posted" && !i.IsReturn && i.OriginalInvoiceId == null)
            .ToListAsync(ct);
        var remaining = sales.Count == 0 ? 0 : (await DeliverySources.SalesInvoiceDeliveryAsync(db, sales, ct)).Values.Count(v => v.Remaining);
        // وبيانات من فواتير لم يُؤكَّد توصيلها بعد (قيد الانتظار أو في الطريق): متابعتها في «متابعة التوصيل» التي تُخفى بالتعطيل
        var openNotes = await db.Set<DeliveryNote>().AsNoTracking()
            .Where(n => n.SourceType == DeliveryNoteSources.SalesInvoice
                && (n.DeliveryStatus == DeliveryTrackingStatuses.Pending || n.DeliveryStatus == DeliveryTrackingStatuses.InTransit))
            .Select(n => n.SourceId).Distinct().CountAsync(ct);
        return remaining + openNotes;
    }
}
