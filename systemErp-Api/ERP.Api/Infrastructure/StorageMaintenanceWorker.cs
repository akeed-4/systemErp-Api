namespace ERP.Api.Infrastructure;

/// <summary>
/// صيانة التخزين: كل دقيقة ينقل دفعة من الملفات المعلّقة بين المزودين (نسخ ثم تحقق بالبصمة ثم تحديث ثم حذف القديم)؛ كل ساعة يحذف
/// نهائياً ما انتهت فترة احتفاظه ويفحص امتلاء قرص الخادم؛ ويومياً يعيد فهرسة المرفقات وحساب استهلاك المنشآت (يصحح أي انحراف).
/// </summary>
public sealed class StorageMaintenanceWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopes;
    private readonly ILogger<StorageMaintenanceWorker> _logger;
    private DateTime _lastHourly = DateTime.MinValue, _lastDaily = DateTime.MinValue;

    public StorageMaintenanceWorker(IServiceScopeFactory scopes, ILogger<StorageMaintenanceWorker> logger)
    {
        _scopes = scopes;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(1));
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                using var scope = _scopes.CreateScope();
                var maintenance = scope.ServiceProvider.GetRequiredService<IStorageMaintenanceService>();
                await maintenance.ProcessMovesAsync(50, stoppingToken);
                var now = DateTime.UtcNow;
                if (now - _lastHourly >= TimeSpan.FromHours(1))
                {
                    _lastHourly = now;
                    await maintenance.PurgeExpiredAsync(stoppingToken);
                    await maintenance.CheckServerAsync(stoppingToken);
                }
                if (now - _lastDaily >= TimeSpan.FromDays(1))
                {
                    _lastDaily = now;
                    await scope.ServiceProvider.GetRequiredService<IStorageAdminService>().ReindexAndVerifyAsync(null, false, stoppingToken);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Storage maintenance cycle failed.");
            }
        }
    }
}
