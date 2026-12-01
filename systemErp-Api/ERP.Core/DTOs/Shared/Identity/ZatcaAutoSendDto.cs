namespace ERP.Core.DTOs.Shared;

/// <summary>تفعيل الإرسال التلقائي للفواتير إلى الهيئة أو إيقافه (الخيار الافتراضي في فواتير البيع).</summary>
public class ZatcaAutoSendDto
{
    public bool Enabled { get; set; }
}
