using ERP.Core.DTOs.Accounting;

namespace ERP.Core.Contracts.Accounting;

/// <summary>نقل حساب إلى أب جديد وإعادة ترقيمه هو وأبنائه، بلا مساس بالأرصدة أو القيود أو التاريخ المحاسبي.</summary>
public interface IAccountMoveService
{
    Task<AccountMovePreviewDto> PreviewAsync(Guid accountId, AccountMoveRequest request, CancellationToken ct = default);
    Task<AccountMovePreviewDto> MoveAsync(Guid accountId, AccountMoveRequest request, CancellationToken ct = default);
    Task<List<AccountMoveLogDto>> HistoryAsync(Guid? accountId, CancellationToken ct = default);
}
