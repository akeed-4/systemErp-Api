using DevExtreme.AspNet.Data.ResponseModel;
using ERP.Core.DTOs.Accounting.Projects;
using ERP.Core.DTOs.Shared;
using ERP.Core.Models.Accounting.Projects;

namespace ERP.Core.Contracts.Accounting.Projects;

public interface IProjectService
{
    Task<LoadResult> LoadAsync(DataSourceLoadOptions options, CancellationToken ct = default);
    Task<ProjectDto> GetAsync(Guid id, CancellationToken ct = default);
    Task<ProjectDto> CreateAsync(SaveProjectDto dto, CancellationToken ct = default);
    Task<ProjectDto> UpdateAsync(Guid id, SaveProjectDto dto, CancellationToken ct = default);
    Task<ProjectDto> SetStatusAsync(Guid id, string status, CancellationToken ct = default);
    Task<List<ProjectItemDto>> ItemsAsync(Guid id, CancellationToken ct = default);
    Task<List<ProjectItemDto>> SaveItemsAsync(Guid id, List<SaveProjectItemDto> items, CancellationToken ct = default);
    Task<ProjectFinancialSettingsDto?> SettingsAsync(Guid id, CancellationToken ct = default);
    Task<ProjectFinancialSettingsDto> SaveSettingsAsync(Guid id, SaveProjectFinancialSettingsDto dto, CancellationToken ct = default);
    Task<List<ProjectAdvanceDto>> AdvancesAsync(Guid id, CancellationToken ct = default);
    Task<ProjectAdvanceDto> CreateAdvanceAsync(Guid id, SaveProjectAdvanceDto dto, CancellationToken ct = default);
    Task<List<ProjectCertificateDto>> CertificatesAsync(Guid id, CancellationToken ct = default);
    Task<List<ProjectCertificateDto>> AllCertificatesAsync(CancellationToken ct = default);
    Task<ProjectCertificateDto> GetCertificateAsync(Guid id, Guid certificateId, CancellationToken ct = default);
    Task<ProjectCertificateDto> CreateCertificateAsync(Guid id, SaveCertificateDto dto, CancellationToken ct = default);
    Task<ProjectCertificateDto> UpdateCertificateAsync(Guid id, Guid certificateId, SaveCertificateDto dto, CancellationToken ct = default);
    Task<ProjectCertificateDto> SubmitCertificateAsync(Guid id, Guid certificateId, CancellationToken ct = default);
    Task<ProjectCertificateDto> ReviewCertificateAsync(Guid id, Guid certificateId, CancellationToken ct = default);
    Task<ProjectCertificateDto> ReturnCertificateAsync(Guid id, Guid certificateId, CertificateActionDto dto, CancellationToken ct = default);
    Task<ProjectCertificateDto> ApproveCertificateAsync(Guid id, Guid certificateId, CancellationToken ct = default);
    Task<ProjectCertificateDto> RejectCertificateAsync(Guid id, Guid certificateId, CertificateActionDto dto, CancellationToken ct = default);
    Task<ProjectCertificateDto> InvoiceCertificateAsync(Guid id, Guid certificateId, ProjectInvoiceRequestDto dto, CancellationToken ct = default);
    Task<ProjectAdvanceDto> InvoiceAdvanceAsync(Guid id, Guid advanceId, ProjectInvoiceRequestDto dto, CancellationToken ct = default);
    Task<ProjectAdvanceDto> CancelAdvanceAsync(Guid id, Guid advanceId, CancellationToken ct = default);
    Task<ProjectRetentionSettlement> ReleaseRetentionAsync(Guid id, ReleaseProjectRetentionDto dto, CancellationToken ct = default);
    Task<List<ProjectInvoiceDto>> InvoicesAsync(Guid id, CancellationToken ct = default);
    Task<List<ProjectCollectionDto>> CollectionsAsync(Guid id, CancellationToken ct = default);
    Task<List<ProjectRetentionSettlement>> RetentionSettlementsAsync(Guid id, CancellationToken ct = default);
}

