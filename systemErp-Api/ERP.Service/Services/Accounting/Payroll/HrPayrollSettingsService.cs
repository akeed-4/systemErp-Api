using ERP.Core.Contracts.Accounting;
using ERP.Core.Contracts.Shared;
using ERP.Core.DTOs.Accounting;
using ERP.Core.Models.Accounting;
using ERP.Service.Data;

namespace ERP.Service.Services.Accounting;

public class HrPayrollSettingsService : IHrPayrollSettingsService
{
    private readonly ErpDbContext _db;
    private readonly ITransactionRunner _tx;
    private readonly IAuditService _audit;

    public HrPayrollSettingsService(ErpDbContext db, ITransactionRunner tx, IAuditService audit)
    {
        _db = db;
        _tx = tx;
        _audit = audit;
    }

    public async Task<List<HrPayrollSettingsDto>> ListAsync(CancellationToken ct = default)
        => (await _db.Set<HrPayrollSettings>().AsNoTracking()
                .OrderByDescending(s => s.EffectiveFrom)
                .ThenByDescending(s => s.CreatedAt)
                .ToListAsync(ct))
            .Select(Map)
            .ToList();

    public Task<HrPayrollSettingsDto> CreateAsync(HrPayrollSettingsInputDto request, CancellationToken ct = default)
        => _tx.RunAsync(async token =>
        {
            if (request.EffectiveFrom == default
                || request.WorkHoursPerDay is < 1 or > 24
                || request.OvertimeBasicPremiumPercent is < 0 or > 100)
                throw new ValidationFailedException(Messages.HrPayrollSettingsInvalid);
            if (request.Notes?.Trim().Length > 1000)
                throw new ValidationFailedException(Messages.HrPayrollSettingsNotesTooLong);

            var effectiveFrom = request.EffectiveFrom.Date;
            if (await _db.Set<HrPayrollSettings>().AnyAsync(s => s.EffectiveFrom == effectiveFrom, token))
                throw new ConflictException(Messages.HrPayrollSettingsDateExists);

            var setting = new HrPayrollSettings
            {
                EffectiveFrom = effectiveFrom,
                WorkHoursPerDay = request.WorkHoursPerDay,
                OvertimeBasicPremiumPercent = request.OvertimeBasicPremiumPercent,
                Notes = string.IsNullOrWhiteSpace(request.Notes) ? null : request.Notes.Trim(),
            };
            _db.Add(setting);
            await _db.SaveChangesAsync(token);
            await _audit.LogAsync("create", nameof(HrPayrollSettings), setting.Id.ToString(),
                $"{setting.EffectiveFrom:yyyy-MM-dd}: {setting.WorkHoursPerDay}h, {setting.OvertimeBasicPremiumPercent:0.##}%", token);
            return Map(setting);
        }, ct);

    private static HrPayrollSettingsDto Map(HrPayrollSettings setting) => new()
    {
        Id = setting.Id,
        EffectiveFrom = setting.EffectiveFrom,
        WorkHoursPerDay = setting.WorkHoursPerDay,
        OvertimeBasicPremiumPercent = setting.OvertimeBasicPremiumPercent,
        Notes = setting.Notes,
        CreatedAt = setting.CreatedAt,
    };
}
