using ERP.Core.Contracts.Shared;
using ERP.Core.DTOs.Accounting;
using ERP.Core.DTOs.Shared;

namespace ERP.Core.Contracts.Accounting;

public interface IFixedAssetService : ICrudService<FixedAssetDto, CreateFixedAssetDto, UpdateFixedAssetDto>
{
    Task<PagedResult<FixedAssetDto>> ListAsync(Guid? costCenterId, Guid? warehouseId, PaginationParams query, CancellationToken ct = default);
    Task<FixedAssetConsumptionReportDto> ConsumptionReportAsync(FixedAssetConsumptionRequestDto request, CancellationToken ct = default);
}
