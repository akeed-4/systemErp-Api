using ERP.Core.Contracts.Accounting;
using ERP.Core.Contracts.Shared;
using ERP.Core.Models.Accounting;
using ERP.Core.Models.Shared;
using ERP.Service.Data;
using ERP.Service.Services.Shared;
using Microsoft.EntityFrameworkCore;

namespace ERP.Api.Infrastructure;

public sealed class ZatcaScheduledSubmissionWorker : BackgroundService
{
    private static readonly TimeSpan PollInterval = TimeSpan.FromMinutes(1);
    private static readonly TimeSpan LeaseDuration = TimeSpan.FromMinutes(10);
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<ZatcaScheduledSubmissionWorker> _logger;

    public ZatcaScheduledSubmissionWorker(IServiceScopeFactory scopeFactory, ILogger<ZatcaScheduledSubmissionWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(PollInterval);
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await ProcessDueSubmissionsAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to scan scheduled ZATCA submissions.");
            }
        }
    }

    private async Task ProcessDueSubmissionsAsync(CancellationToken ct)
    {
        List<Guid> tenantIds;
        using (var scope = _scopeFactory.CreateScope())
        {
            var options = scope.ServiceProvider.GetRequiredService<TenantCatalogOptions>();
            await using var catalog = new ErpDbContext(options.Options, new TenantContext());
            var unavailableTenants = await catalog.Set<TenantDatabase>().AsNoTracking()
                .Where(database => database.Status != TenantDatabaseStatus.Ready)
                .Select(database => database.TenantId)
                .ToListAsync(ct);
            tenantIds = await catalog.Set<Tenant>().IgnoreQueryFilters()
                .Where(tenant => tenant.IsActive && !unavailableTenants.Contains(tenant.Id))
                .Select(tenant => tenant.Id)
                .ToListAsync(ct);
        }

        foreach (var tenantId in tenantIds)
        {
            ct.ThrowIfCancellationRequested();
            try
            {
                await ProcessTenantAsync(tenantId, ct);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to process scheduled ZATCA submissions for tenant {TenantId}.", tenantId);
            }
        }
    }

    private async Task ProcessTenantAsync(Guid tenantId, CancellationToken ct)
    {
        List<Guid> dueIds;
        using (var scope = CreateTenantScope(tenantId, out _))
        {
            var db = scope.ServiceProvider.GetRequiredService<ErpDbContext>();
            var now = DateTime.UtcNow;
            dueIds = await db.Set<ZatcaScheduledSubmission>()
                .Where(job => (job.Status == "scheduled" && job.ScheduledAtUtc <= now)
                    || (job.Status == "processing" && job.LeaseUntilUtc <= now))
                .OrderBy(job => job.ScheduledAtUtc)
                .Select(job => job.Id)
                .Take(20)
                .ToListAsync(ct);
        }

        foreach (var id in dueIds)
        {
            ct.ThrowIfCancellationRequested();
            var now = DateTime.UtcNow;
            using (var scope = CreateTenantScope(tenantId, out _))
            {
                var db = scope.ServiceProvider.GetRequiredService<ErpDbContext>();
                var claimed = await db.Set<ZatcaScheduledSubmission>()
                    .Where(job => job.Id == id && (
                        (job.Status == "scheduled" && job.ScheduledAtUtc <= now)
                        || (job.Status == "processing" && job.LeaseUntilUtc <= now)))
                    .ExecuteUpdateAsync(update => update
                        .SetProperty(job => job.Status, "processing")
                        .SetProperty(job => job.LeaseUntilUtc, now.Add(LeaseDuration))
                        .SetProperty(job => job.AttemptCount, job => job.AttemptCount + 1), ct);
                if (claimed == 0) continue;
            }

            await SendClaimedAsync(tenantId, id, ct);
        }
    }

    private async Task SendClaimedAsync(Guid tenantId, Guid jobId, CancellationToken ct)
    {
        using var scope = CreateTenantScope(tenantId, out _);
        var db = scope.ServiceProvider.GetRequiredService<ErpDbContext>();
        var job = await db.Set<ZatcaScheduledSubmission>()
            .FirstOrDefaultAsync(item => item.Id == jobId && item.Status == "processing", ct);
        if (job == null) return;

        try
        {
            var zatca = scope.ServiceProvider.GetRequiredService<IZatcaService>();
            var result = await zatca.SubmitScheduledInvoiceAsync(job.InvoiceId, job.RequestedByUserId, ct);
            job.Status = result.Success ? "sent" : "failed";
            job.LastMessage = result.Message;
            job.SentAtUtc = result.Success ? DateTime.UtcNow : null;
            if (!result.Success)
                _logger.LogWarning("Scheduled ZATCA submission was rejected for invoice {InvoiceId} in tenant {TenantId}: {Message}",
                    job.InvoiceId, tenantId, result.Message);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            job.Status = "failed";
            job.LastMessage = ex.Message;
            _logger.LogError(ex, "Scheduled ZATCA submission failed for invoice {InvoiceId} in tenant {TenantId}.", job.InvoiceId, tenantId);
        }
        finally
        {
            if (job.Status != "processing")
                job.LeaseUntilUtc = null;
            await db.SaveChangesAsync(CancellationToken.None);
        }
    }

    private IServiceScope CreateTenantScope(Guid tenantId, out ITenantContext tenantContext)
    {
        var scope = _scopeFactory.CreateScope();
        tenantContext = scope.ServiceProvider.GetRequiredService<ITenantContext>();
        tenantContext.SetTenant(tenantId);
        return scope;
    }
}
