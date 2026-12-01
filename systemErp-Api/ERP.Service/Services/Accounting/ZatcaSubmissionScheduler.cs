using System.Globalization;
using ERP.Core.Contracts.Accounting;
using ERP.Core.Contracts.Shared;
using ERP.Core.DTOs.Accounting;
using ERP.Core.DTOs.Accounting.Sales;
using ERP.Core.Models.Accounting;
using ERP.Service.Data;
using ERP.Service.Services.Shared;
using DevExtreme.AspNet.Data.ResponseModel;

namespace ERP.Service.Services.Accounting;

public class ZatcaSubmissionScheduler : IZatcaSubmissionScheduler
{
    private readonly ErpDbContext _db;
    private readonly ICurrentUser _user;
    private readonly IPermissionService _permissions;
    private readonly IZatcaService _zatca;

    public ZatcaSubmissionScheduler(ErpDbContext db, ICurrentUser user, IPermissionService permissions, IZatcaService zatca)
    {
        _db = db;
        _user = user;
        _permissions = permissions;
        _zatca = zatca;
    }

    public async Task<LoadResult> LoadInvoicesAsync(string? submissionStatus, DataSourceLoadOptions options, CancellationToken ct = default)
    {
        await _permissions.DemandAsync("sales", ScreenAction.View, ct: ct);
        var status = string.IsNullOrWhiteSpace(submissionStatus) ? "all" : submissionStatus.Trim().ToLowerInvariant();
        if (status is not ("all" or "sent" or "not_sent"))
            throw new ValidationFailedException("ZATCA submission status filter is invalid.");

        _db.ApplyDataScope(await _permissions.GetDataScopeAsync("sales", ct));
        _db.ApplyWarehouseScope();

        var invoices = _db.Set<InvoiceBase>().AsNoTracking()
            .Where(invoice => invoice.Status == "posted"
                && (invoice.Kind == InvoiceKind.Sales || invoice.Kind == InvoiceKind.SalesReturn));
        if (status == "not_sent")
            invoices = invoices.Where(invoice => invoice.ZatcaStatus == ZatcaSubmissionStatus.NotSubmitted);
        else if (status == "sent")
        {
            var sentStatuses = new[]
            {
                ZatcaSubmissionStatus.Cleared, ZatcaSubmissionStatus.Reported,
                ZatcaSubmissionStatus.Warning, ZatcaSubmissionStatus.Rejected,
            };
            invoices = invoices.Where(invoice => sentStatuses.Contains(invoice.ZatcaStatus));
        }

        var warehouses = _db.Set<Warehouse>().AsNoTracking();
        var users = _db.Set<User>().AsNoTracking();
        var query = invoices.Select(invoice => new ZatcaInvoiceReportRowDto
        {
            Id = invoice.Id,
            InvoiceNumber = invoice.InvoiceNumber,
            IssueDate = invoice.IssueDate,
            Kind = invoice.Kind,
            InvoiceType = invoice.InvoiceType,
            VatTreatment = invoice.VatTreatment,
            PartyName = invoice.PartyName,
            PartyVatNumber = invoice.PartyVatNumber,
            Notes = invoice.ReturnReason ?? invoice.Notes,
            VatTotal = invoice.IsReturn || invoice.Kind == InvoiceKind.SalesReturn || invoice.InvoiceType == InvoiceType.CreditNote
                ? -invoice.VatTotal : invoice.VatTotal,
            GrandTotal = invoice.IsReturn || invoice.Kind == InvoiceKind.SalesReturn || invoice.InvoiceType == InvoiceType.CreditNote
                ? -invoice.GrandTotal : invoice.GrandTotal,
            WarehouseName = warehouses.Where(warehouse => warehouse.Id == invoice.WarehouseId)
                .Select(warehouse => warehouse.NameAr).FirstOrDefault(),
            CreatedByUserName = users.Where(user => user.Id == invoice.CreatedByUserId)
                .Select(user => user.Name).FirstOrDefault(),
            ZatcaStatus = invoice.ZatcaStatus,
        });

        return await ReportLoader.LoadAsync(query, options, nameof(ZatcaInvoiceReportRowDto.Id), ct,
            EntityLoader.Desc(nameof(ZatcaInvoiceReportRowDto.IssueDate)),
            EntityLoader.Desc(nameof(ZatcaInvoiceReportRowDto.InvoiceNumber)));
    }

    public async Task<List<ZatcaSubmitResultDto>> SendNowAsync(List<Guid> invoiceIds, CancellationToken ct = default)
    {
        await _permissions.DemandAsync("sales", ScreenAction.View, ct: ct);
        if (invoiceIds == null)
            throw new ValidationFailedException("Select invoices to submit.");
        var ids = invoiceIds.Distinct().ToList();
        if (ids.Count is < 1 or > 100 || ids.Any(id => id == Guid.Empty))
            throw new ValidationFailedException("Select between 1 and 100 valid invoices.");

        _db.ApplyDataScope(await _permissions.GetDataScopeAsync("sales", ct));
        _db.ApplyWarehouseScope();
        var eligibleIds = await _db.Set<InvoiceBase>().AsNoTracking()
            .Where(invoice => ids.Contains(invoice.Id)
                && invoice.Status == "posted"
                && (invoice.Kind == InvoiceKind.Sales || invoice.Kind == InvoiceKind.SalesReturn))
            .Select(invoice => invoice.Id)
            .ToListAsync(ct);
        if (eligibleIds.Count != ids.Count)
            throw new ValidationFailedException("One or more selected invoices are outside your scope or are not eligible for ZATCA submission.");

        var results = new List<ZatcaSubmitResultDto>(eligibleIds.Count);
        foreach (var id in eligibleIds)
            results.Add(await _zatca.SubmitInvoiceAsync(id, ct));
        return results;
    }

    public async Task<ZatcaScheduleResultDto> ScheduleAsync(ZatcaScheduleRequestDto request, CancellationToken ct = default)
    {
        await _permissions.DemandAsync("sales", ScreenAction.View, ct: ct);
        if (request?.InvoiceIds == null)
            throw new ValidationFailedException("Select invoices or choose all unsent invoices.");
        var userId = _user.UserId ?? throw new UnauthorizedAppException();
        var hasSelectedInvoices = request.InvoiceIds.Count > 0;
        if (request.AllUnsent == hasSelectedInvoices)
            throw new ValidationFailedException("Select invoices or choose all unsent invoices.");
        if (hasSelectedInvoices && (request.InvoiceIds.Count > 500 || request.InvoiceIds.Any(id => id == Guid.Empty)))
            throw new ValidationFailedException("Select between 1 and 500 valid invoices.");

        var useDelay = request.DelayHours.HasValue;
        var useDailyTime = !string.IsNullOrWhiteSpace(request.DailyTime);
        if (useDelay == useDailyTime || useDelay && request.DelayHours is < 1 or > 24)
            throw new ValidationFailedException("Choose a delay from 1 to 24 hours or a daily time.");

        var tenant = await _db.Set<Tenant>().AsNoTracking().FirstAsync(ct);
        if (!tenant.ZatcaConfig.IsEnabled)
            throw new ConflictException(Messages.ZatcaNotEnabled);

        var unitIsReady = await _db.Set<ZatcaUnit>().AnyAsync(
            unit => unit.UserId == userId && unit.IsActive
                && (!string.IsNullOrWhiteSpace(tenant.ZatcaConfig.CustomEndpointUrl) || unit.Environment == tenant.ZatcaConfig.Environment), ct);
        if (!unitIsReady)
            throw new ConflictException(Messages.ZatcaUserNotLinked);

        _db.ApplyDataScope(await _permissions.GetDataScopeAsync("sales", ct));
        _db.ApplyWarehouseScope();

        var selectedIds = hasSelectedInvoices
            ? request.InvoiceIds.Distinct().ToList()
            : await _db.Set<InvoiceBase>().AsNoTracking()
                .Where(invoice => invoice.Status == "posted"
                    && (invoice.Kind == InvoiceKind.Sales || invoice.Kind == InvoiceKind.SalesReturn)
                    && invoice.ZatcaStatus == ZatcaSubmissionStatus.NotSubmitted)
                .Select(invoice => invoice.Id)
                .ToListAsync(ct);

        if (hasSelectedInvoices)
        {
            var eligibleIds = await _db.Set<InvoiceBase>().AsNoTracking()
                .Where(invoice => selectedIds.Contains(invoice.Id)
                    && invoice.Status == "posted"
                    && (invoice.Kind == InvoiceKind.Sales || invoice.Kind == InvoiceKind.SalesReturn)
                    && invoice.ZatcaStatus == ZatcaSubmissionStatus.NotSubmitted)
                .Select(invoice => invoice.Id)
                .ToListAsync(ct);
            if (eligibleIds.Count != selectedIds.Count)
                throw new ValidationFailedException("One or more selected invoices are not eligible for ZATCA submission.");
        }

        var zone = TenantTimeZone.Find(tenant.TimeZoneId);
        var scheduledAtUtc = GetScheduledAtUtc(request, zone);
        var scheduledCount = 0;
        await using var transaction = await _db.Database.BeginTransactionAsync(ct);
        foreach (var batch in selectedIds.Chunk(500))
        {
            var existing = await _db.Set<ZatcaScheduledSubmission>()
                .Where(job => batch.Contains(job.InvoiceId) && (job.Status == "scheduled" || job.Status == "processing"))
                .ToDictionaryAsync(job => job.InvoiceId, ct);

            foreach (var invoiceId in batch)
            {
                if (existing.TryGetValue(invoiceId, out var job))
                {
                    if (job.Status == "processing") continue;
                    job.RequestedByUserId = userId;
                    job.ScheduledAtUtc = scheduledAtUtc;
                    job.LeaseUntilUtc = null;
                    job.LastMessage = null;
                }
                else
                {
                    _db.Add(new ZatcaScheduledSubmission
                    {
                        InvoiceId = invoiceId,
                        RequestedByUserId = userId,
                        ScheduledAtUtc = scheduledAtUtc,
                        Status = "scheduled",
                    });
                }
                scheduledCount++;
            }
            await _db.SaveChangesAsync(ct);
        }

        await transaction.CommitAsync(ct);
        return new ZatcaScheduleResultDto { ScheduledCount = scheduledCount, ScheduledAtUtc = scheduledAtUtc };
    }

    private static DateTime GetScheduledAtUtc(ZatcaScheduleRequestDto request, TimeZoneInfo zone)
    {
        if (request.DelayHours.HasValue)
            return DateTime.UtcNow.AddHours(request.DelayHours.Value);

        if (!TimeOnly.TryParseExact(request.DailyTime, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var time))
            throw new ValidationFailedException("Daily send time must use HH:mm.");

        var nowUtc = DateTime.UtcNow;
        var localNow = TimeZoneInfo.ConvertTimeFromUtc(nowUtc, zone);
        var localSchedule = localNow.Date.Add(time.ToTimeSpan());
        if (localSchedule <= localNow)
            localSchedule = localSchedule.AddDays(1);
        return new DateTimeOffset(localSchedule, zone.GetUtcOffset(localSchedule)).UtcDateTime;
    }
}
