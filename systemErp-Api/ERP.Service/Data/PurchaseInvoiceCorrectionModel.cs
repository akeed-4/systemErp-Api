using Microsoft.EntityFrameworkCore;

namespace ERP.Service.Data;

/// <summary>مستند تصحيح فاتورة المشتريات المرحّلة وأسطره (الهجرة <c>PurchaseInvoiceCorrections</c>).</summary>
internal static class PurchaseInvoiceCorrectionModel
{
    public static void Configure(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<PurchaseInvoiceCorrection>(e =>
        {
            e.Property(c => c.CorrectionNumber).HasMaxLength(50).IsRequired();
            e.Property(c => c.Type).HasMaxLength(32);
            e.Property(c => c.Status).HasMaxLength(16);
            e.Property(c => c.OriginalInvoiceNumber).HasMaxLength(50).IsRequired();
            e.Property(c => c.SupplierName).HasMaxLength(300);
            e.Property(c => c.Reason).HasMaxLength(500).IsRequired();
            e.Property(c => c.SupplierNoteNumber).HasMaxLength(100);
            e.Property(c => c.Notes).HasMaxLength(1000);
            e.Property(c => c.CurrencyCode).HasMaxLength(3).IsRequired();
            e.Property(c => c.ExchangeRate).HasPrecision(18, 6);
            e.Property(c => c.ExpensedAccountCode).HasMaxLength(50);
            e.Property(c => c.SettlementAccountCode).HasMaxLength(50);
            e.Property(c => c.SupplementaryInvoiceNumber).HasMaxLength(50);
            e.Property(c => c.CreatedBy).HasMaxLength(256);
            e.Property(c => c.PostedBy).HasMaxLength(256);
            e.Property(c => c.CancelledBy).HasMaxLength(256);
            e.Property(c => c.CancelReason).HasMaxLength(500);
            e.HasIndex(c => new { c.TenantId, c.OriginalInvoiceId });
            e.HasIndex(c => new { c.TenantId, c.Date });
            // مسودة واحدة مفتوحة لكل فاتورة: طلبان متزامنان لا يُنشئان تصحيحين متداخلين على الأسطر نفسها
            e.HasIndex(c => new { c.TenantId, c.OriginalInvoiceId }, "IX_PurchaseInvoiceCorrection_OpenDraft").IsUnique()
                .HasFilter("[Status] = 'Draft'");
        });
        modelBuilder.Entity<PurchaseInvoiceCorrectionLine>(e =>
        {
            e.Property(l => l.ItemName).HasMaxLength(300).IsRequired();
            e.Property(l => l.Unit).HasMaxLength(20);
            e.Property(l => l.UnitFactor).HasPrecision(18, 6);
            e.HasOne(l => l.Correction).WithMany(c => c.Lines).HasForeignKey(l => l.CorrectionId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(l => new { l.TenantId, l.OriginalLineId });
            e.HasIndex(l => new { l.TenantId, l.StockMovementId });
        });
    }
}
