using ERP.Core.DTOs.Accounting.Sales;
using ERP.Core.DTOs.Accounting;
using ERP.Core.DTOs.Shared;
using DevExtreme.AspNet.Data.ResponseModel;

namespace ERP.Core.Contracts.Accounting;

public interface IZatcaSubmissionScheduler
{
    Task<ZatcaScheduleResultDto> ScheduleAsync(ZatcaScheduleRequestDto request, CancellationToken ct = default);
    Task<LoadResult> LoadInvoicesAsync(string? submissionStatus, DataSourceLoadOptions options, CancellationToken ct = default);
    Task<List<ZatcaSubmitResultDto>> SendNowAsync(List<Guid> invoiceIds, CancellationToken ct = default);
}
