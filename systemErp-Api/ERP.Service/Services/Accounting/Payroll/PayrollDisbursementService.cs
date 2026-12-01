using ERP.Core.Contracts.Accounting;
using ERP.Core.Contracts.Shared;
using ERP.Core.DTOs.Accounting;
using ERP.Core.Models.Accounting;
using ERP.Core.Models.Shared;
using ERP.Service.Data;
using ERP.Service.Services.Shared;

namespace ERP.Service.Services.Accounting;

public class PayrollDisbursementService : IPayrollDisbursementService
{
    private const string PostedRun = "posted";

    private readonly ErpDbContext _db;
    private readonly IAccountingPostingService _posting;
    private readonly INumberSequenceService _numbers;
    private readonly ITransactionRunner _tx;
    private readonly IAuditService _audit;

    public PayrollDisbursementService(
        ErpDbContext db,
        IAccountingPostingService posting,
        INumberSequenceService numbers,
        ITransactionRunner tx,
        IAuditService audit)
    {
        _db = db;
        _posting = posting;
        _numbers = numbers;
        _tx = tx;
        _audit = audit;
    }

    public async Task<List<PayrollDisbursementDto>> ListAsync(Guid runId, CancellationToken ct = default)
    {
        if (!await _db.Set<PayrollRun>().AnyAsync(r => r.Id == runId, ct))
            throw new NotFoundException(Messages.PayrollRunNotFound);

        return (await _db.Set<PayrollDisbursement>().AsNoTracking()
                .Where(d => d.PayrollRunId == runId)
                .OrderBy(d => d.CreatedAt)
                .ToListAsync(ct))
            .Select(Map)
            .ToList();
    }

    public async Task<PayrollDisbursementDto> GetAsync(Guid id, CancellationToken ct = default)
    {
        var disbursement = await _db.Set<PayrollDisbursement>().AsNoTracking()
            .FirstOrDefaultAsync(d => d.Id == id, ct)
            ?? throw new NotFoundException(Messages.PayrollDisbursementNotFound);
        return Map(disbursement);
    }

    public async Task<PayrollDisbursementDto> GetAsync(Guid runId, Guid id, CancellationToken ct = default)
    {
        var disbursement = await _db.Set<PayrollDisbursement>().AsNoTracking()
            .FirstOrDefaultAsync(d => d.Id == id && d.PayrollRunId == runId, ct)
            ?? throw new NotFoundException(Messages.PayrollDisbursementNotFound);
        return Map(disbursement);
    }

    public Task<PayrollDisbursementDto> CreateDraftAsync(Guid runId, PayrollDisbursementInputDto request, CancellationToken ct = default)
        => _tx.RunAsync(async token =>
        {
            var run = await GetPostedRunAsync(runId, token);
            var line = run.Lines.FirstOrDefault(l => l.EmployeeId == request.EmployeeId)
                ?? throw new ValidationFailedException(Messages.PayrollDisbursementEmployeeNotFound);
            var amount = DocumentPricing.Round(request.Amount);
            if (amount <= 0) throw new ValidationFailedException(Messages.PayrollDisbursementAmountInvalid);
            if (request.PaymentDate == default) throw new ValidationFailedException(Messages.PayrollDisbursementDateRequired);
            if (request.Reference?.Trim().Length > 100 || request.Notes?.Trim().Length > 1000)
                throw new ValidationFailedException(Messages.PayrollDisbursementTextTooLong);

            var account = await ResolvePaymentAccountAsync(request.PaymentMethodCode, token);
            var reserved = await ReservedAmountAsync(runId, request.EmployeeId, null, token);
            EnsureWithinOutstanding(line.Net, reserved, amount);

            var disbursement = new PayrollDisbursement
            {
                DisbursementNumber = await _numbers.NextAsync("payroll_disbursement", "PD-", token),
                PayrollRunId = run.Id,
                EmployeeId = line.EmployeeId,
                EmployeeCode = line.EmployeeCode,
                EmployeeName = line.EmployeeName,
                Amount = amount,
                PaymentDate = request.PaymentDate.Date,
                PaymentMethodCode = request.PaymentMethodCode.Trim(),
                PaymentAccountCode = account.Code,
                PaymentAccountId = account.Id,
                Reference = Normalize(request.Reference),
                Notes = Normalize(request.Notes),
                Status = PayrollDisbursementStatuses.Draft,
            };

            run.DisbursementVersion++;
            _db.Add(disbursement);
            await _db.SaveChangesAsync(token);
            await _audit.LogAsync("create", nameof(PayrollDisbursement), disbursement.Id.ToString(),
                $"{disbursement.DisbursementNumber} {disbursement.EmployeeName}: {disbursement.Amount:0.00}", token);
            return Map(disbursement);
        }, ct);

    public Task<PayrollDisbursementDto> ApproveAsync(Guid runId, Guid disbursementId, CancellationToken ct = default)
        => _tx.RunAsync(token => ApproveCoreAsync(runId, disbursementId, token), ct);

    public Task<PayrollDisbursementDto> ApproveByIdAsync(Guid disbursementId, CancellationToken ct = default)
        => _tx.RunAsync(async token =>
        {
            var disbursement = await _db.Set<PayrollDisbursement>()
                .FirstOrDefaultAsync(d => d.Id == disbursementId, token)
                ?? throw new NotFoundException(Messages.PayrollDisbursementNotFound);
            return await ApproveCoreAsync(disbursement.PayrollRunId, disbursementId, token);
        }, ct);

    private async Task<PayrollDisbursementDto> ApproveCoreAsync(Guid runId, Guid disbursementId, CancellationToken token)
    {
        var run = await GetPostedRunAsync(runId, token);
        var disbursement = await _db.Set<PayrollDisbursement>()
            .FirstOrDefaultAsync(d => d.Id == disbursementId && d.PayrollRunId == runId, token)
            ?? throw new NotFoundException(Messages.PayrollDisbursementNotFound);
        if (disbursement.Status != PayrollDisbursementStatuses.Draft)
            throw new ConflictException(Messages.PayrollDisbursementNotDraft);

        var line = run.Lines.FirstOrDefault(l => l.EmployeeId == disbursement.EmployeeId)
            ?? throw new ValidationFailedException(Messages.PayrollDisbursementEmployeeNotFound);
        var account = await ResolvePaymentAccountAsync(disbursement.PaymentMethodCode, token);
        if (disbursement.PaymentAccountId.HasValue && account.Id != disbursement.PaymentAccountId
            || !disbursement.PaymentAccountId.HasValue && account.Code != disbursement.PaymentAccountCode)
            throw new ConflictException(Messages.PayrollDisbursementAccountChanged);

        var reservedByOthers = await ReservedAmountAsync(runId, disbursement.EmployeeId, disbursement.Id, token);
        EnsureWithinOutstanding(line.Net, reservedByOthers, disbursement.Amount);

        await DefaultAccounts.EnsureAsync(_db, token, DefaultAccounts.SalariesPayable);
        var note = $"صرف راتب {run.Period} للموظف {disbursement.EmployeeName} ({disbursement.DisbursementNumber})";
        var posted = await _posting.PostAsync(new GenericPostingRequest
        {
            Date = disbursement.PaymentDate,
            Description = note,
            SourceType = "payroll_disbursement",
            SourceId = disbursement.Id,
            SourceNumber = disbursement.DisbursementNumber,
            Lines = new()
            {
                PostingLine.For(SystemAccounts.Ref(_db, DefaultAccounts.SalariesPayable), disbursement.Amount, 0, note),
                PostingLine.For(account, 0, disbursement.Amount, note),
            },
        }, token);

        disbursement.PaymentAccountCode = account.Code;
        disbursement.PaymentAccountId = account.Id;
        disbursement.JournalEntryId = posted.JournalEntryId;
        disbursement.Status = PayrollDisbursementStatuses.Posted;
        run.DisbursementVersion++;
        await _db.SaveChangesAsync(token);
        await _audit.LogAsync("approve", nameof(PayrollDisbursement), disbursement.Id.ToString(),
            $"{disbursement.DisbursementNumber} {disbursement.Amount:0.00}", token);
        return Map(disbursement);
    }

    public Task DeleteDraftAsync(Guid runId, Guid disbursementId, CancellationToken ct = default)
        => _tx.RunAsync(async token =>
        {
            var run = await GetPostedRunAsync(runId, token);
            var disbursement = await _db.Set<PayrollDisbursement>()
                .FirstOrDefaultAsync(d => d.Id == disbursementId && d.PayrollRunId == runId, token)
                ?? throw new NotFoundException(Messages.PayrollDisbursementNotFound);
            if (disbursement.Status != PayrollDisbursementStatuses.Draft)
                throw new ConflictException(Messages.PayrollDisbursementNotDraft);

            run.DisbursementVersion++;
            _db.Remove(disbursement);
            await _db.SaveChangesAsync(token);
            await _audit.LogAsync("delete", nameof(PayrollDisbursement), disbursement.Id.ToString(), disbursement.DisbursementNumber, token);
        }, ct);

    public Task<PayrollDisbursementDto> ReverseAsync(Guid runId, Guid disbursementId, CancellationToken ct = default)
        => _tx.RunAsync(async token =>
        {
            var run = await GetPostedRunAsync(runId, token);
            var disbursement = await _db.Set<PayrollDisbursement>()
                .FirstOrDefaultAsync(d => d.Id == disbursementId && d.PayrollRunId == runId, token)
                ?? throw new NotFoundException(Messages.PayrollDisbursementNotFound);
            if (disbursement.Status != PayrollDisbursementStatuses.Posted || !disbursement.JournalEntryId.HasValue)
                throw new ConflictException(Messages.PayrollDisbursementNotReversible);

            await _posting.ReverseAsync(disbursement.JournalEntryId.Value,
                $"عكس صرف راتب {disbursement.DisbursementNumber}", token);
            disbursement.Status = PayrollDisbursementStatuses.Reversed;
            run.DisbursementVersion++;
            await _db.SaveChangesAsync(token);
            await _audit.LogAsync("reverse", nameof(PayrollDisbursement), disbursement.Id.ToString(), disbursement.DisbursementNumber, token);
            return Map(disbursement);
        }, ct);

    private async Task<PayrollRun> GetPostedRunAsync(Guid runId, CancellationToken ct)
    {
        var run = await _db.Set<PayrollRun>().Include(r => r.Lines).FirstOrDefaultAsync(r => r.Id == runId, ct)
            ?? throw new NotFoundException(Messages.PayrollRunNotFound);
        if (run.Status != PostedRun) throw new ConflictException(Messages.PayrollDisbursementNeedsPostedRun);
        return run;
    }

    private async Task<decimal> ReservedAmountAsync(Guid runId, Guid employeeId, Guid? excludingId, CancellationToken ct)
        => await _db.Set<PayrollDisbursement>()
            .Where(d => d.PayrollRunId == runId && d.EmployeeId == employeeId
                && d.Status != PayrollDisbursementStatuses.Reversed
                && (!excludingId.HasValue || d.Id != excludingId.Value))
            .SumAsync(d => (decimal?)d.Amount, ct) ?? 0;

    private async Task<AccountRef> ResolvePaymentAccountAsync(string? methodCode, CancellationToken ct)
    {
        var method = await PaymentMethodRules.RequireAsync(_db, methodCode, ct);
        if (method == null) throw new ValidationFailedException(Messages.PayrollDisbursementMethodRequired);
        if (method.Type is not ("cash" or "card" or "bank" or "cheque"))
            throw new ValidationFailedException(Messages.InvalidPaymentMethod);

        var reference = await PaymentMethodRules.AccountRefForAsync(_db, method.Code, null, ct);
        if (reference == null || string.IsNullOrWhiteSpace(reference.Value.Code))
            throw new ValidationFailedException(Messages.PayrollDisbursementAccountInvalid);

        var account = reference.Value.Id.HasValue
            ? await _db.Set<Account>().FirstOrDefaultAsync(a => a.Id == reference.Value.Id.Value, ct)
            : await _db.Set<Account>().FirstOrDefaultAsync(a => a.Code == reference.Value.Code, ct);
        if (account == null || !account.IsActive || account.IsGroup || account.Type != AccountCategory.Asset)
            throw new ValidationFailedException(Messages.PayrollDisbursementAccountInvalid);
        return new AccountRef(account.Code, account.Id);
    }

    private static void EnsureWithinOutstanding(decimal net, decimal reserved, decimal amount)
    {
        var remaining = DocumentPricing.Round(net - reserved);
        if (amount > remaining) throw new ConflictException(Messages.PayrollDisbursementExceedsNet);
    }

    private static string? Normalize(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static PayrollDisbursementDto Map(PayrollDisbursement d) => new()
    {
        Id = d.Id,
        DisbursementNumber = d.DisbursementNumber,
        PayrollRunId = d.PayrollRunId,
        EmployeeId = d.EmployeeId,
        EmployeeCode = d.EmployeeCode,
        EmployeeName = d.EmployeeName,
        Amount = d.Amount,
        PaymentDate = d.PaymentDate,
        PaymentMethodCode = d.PaymentMethodCode,
        PaymentAccountCode = d.PaymentAccountCode,
        Reference = d.Reference,
        Notes = d.Notes,
        Status = d.Status,
        JournalEntryId = d.JournalEntryId,
    };
}
