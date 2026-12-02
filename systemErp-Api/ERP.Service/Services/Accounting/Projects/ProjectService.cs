using DevExtreme.AspNet.Data;
using DevExtreme.AspNet.Data.ResponseModel;
using ERP.Core.Contracts.Accounting;
using ERP.Core.Contracts.Accounting.Projects;
using ERP.Core.Contracts.Shared;
using ERP.Core.DTOs.Accounting.Projects;
using ERP.Core.DTOs.Shared;
using ERP.Core.Models.Accounting;
using ERP.Core.Models.Accounting.Projects;
using ERP.Core.Models.Shared;
using ERP.Service.Data;
using ERP.Service.Services.Shared;
using Microsoft.EntityFrameworkCore;
using A = ERP.Core.DTOs.Shared.ScreenAction;

namespace ERP.Service.Services.Accounting;

public sealed partial class ProjectService : IProjectService
{
    private const string ProjectNumberKey = "project";
    private const string AdvanceNumberKey = "project_advance";
    private const string CertificateNumberKey = "project_certificate";
    private const string ManualDeductionPermission = "project-manual-deduction";
    private readonly ErpDbContext _db;
    private readonly INumberSequenceService _numbers;
    private readonly ITransactionRunner _tx;
    private readonly ICurrentUser _user;
    private readonly IPermissionService _permissions;
    private readonly IAuditService _audit;
    private readonly IAccountService _accounts;
    private readonly ISalesInvoiceService _sales;
    private readonly IAccountingPostingService _posting;

    public ProjectService(ErpDbContext db, INumberSequenceService numbers, ITransactionRunner tx, ICurrentUser user,
        IPermissionService permissions, IAuditService audit, IAccountService accounts, ISalesInvoiceService sales, IAccountingPostingService posting)
    {
        _db = db; _numbers = numbers; _tx = tx; _user = user; _permissions = permissions; _audit = audit; _accounts = accounts;
        _sales = sales; _posting = posting;
    }

    private string? UserName => _user.Name ?? _user.Email;

    public async Task<LoadResult> LoadAsync(DataSourceLoadOptions options, CancellationToken ct = default)
    {
        var projects = await _db.Set<Project>().AsNoTracking().OrderByDescending(p => p.CreatedAt).ToListAsync(ct);
        var ids = projects.Select(p => p.Id).ToList();
        var certified = await _db.Set<ProgressCertificate>().AsNoTracking()
            .Where(c => ids.Contains(c.ProjectId) && (c.Status == ProjectCertificateStatuses.Approved || c.Status == ProjectCertificateStatuses.Invoiced))
            .GroupBy(c => c.ProjectId).Select(g => new { Id = g.Key, Work = g.Sum(c => c.CurrentWorkValue), Count = g.Count() }).ToDictionaryAsync(x => x.Id, ct);
        var links = await _db.Set<ProjectInvoiceLink>().AsNoTracking().Where(l => ids.Contains(l.ProjectId)).ToListAsync(ct);
        var invoiceIds = links.Select(l => l.InvoiceId).Distinct().ToList();
        var invoices = invoiceIds.Count == 0 ? new List<InvoiceBase>() : await _db.Set<InvoiceBase>().AsNoTracking().Where(i => invoiceIds.Contains(i.Id)).ToListAsync(ct);
        var invoicedByProject = links.Join(invoices, l => l.InvoiceId, i => i.Id, (l, i) => new { l.ProjectId, i.GrandTotal })
            .GroupBy(x => x.ProjectId).ToDictionary(g => g.Key, g => g.Sum(x => x.GrandTotal));
        var collectedByInvoice = await CollectedByInvoiceAsync(invoiceIds, ct);
        var collectedByProject = links.GroupBy(l => l.ProjectId).ToDictionary(g => g.Key,
            g => g.Sum(l => collectedByInvoice.GetValueOrDefault(l.InvoiceId)));
        var advances = await _db.Set<ProjectAdvance>().AsNoTracking().Where(a => ids.Contains(a.ProjectId) && a.Status == ProjectAdvanceStatuses.Invoiced)
            .GroupBy(a => a.ProjectId).Select(g => new { Id = g.Key, Balance = g.Sum(a => a.TotalAmount - a.RecoveredAmount - a.RefundedAmount) }).ToDictionaryAsync(x => x.Id, ct);

        var rows = projects.Select(p =>
        {
            var work = certified.GetValueOrDefault(p.Id)?.Work ?? 0m;
            var invoiceTotal = invoicedByProject.GetValueOrDefault(p.Id);
            var collected = collectedByProject.GetValueOrDefault(p.Id);
            return new ProjectListRowDto
            {
                Id = p.Id, ProjectNumber = p.ProjectNumber, Name = p.Name, NameEn = p.NameEn, CustomerId = p.CustomerId, CustomerName = p.CustomerName,
                ContractNumber = p.ContractNumber, ContractValue = p.ContractValue, CurrencyCode = p.CurrencyCode, CertifiedWorkValue = work,
                ApprovedCertificates = certified.GetValueOrDefault(p.Id)?.Count ?? 0, InvoicedAmount = invoiceTotal,
                CollectedAmount = collected, CollectionBalance = Math.Max(0, invoiceTotal - collected),
                CompletionPercent = p.ContractValue > 0 ? Math.Min(100m, work / p.ContractValue * 100m) : 0m, Status = p.Status,
            };
        }).ToList();
        // الصفوف محسوبة في الذاكرة (أرصدة من عدة جداول): LoadAsync يتطلب مزوّد EF غير متزامن ويرمي NotSupportedException
        // مع EnumerableQuery، فتُطبَّق خيارات الشبكة (فلترة/فرز/ترقيم/ملخصات) بالتحميل المتزامن
        return DataSourceLoader.Load(rows, options);
    }

    public async Task<ProjectDto> GetAsync(Guid id, CancellationToken ct = default)
    {
        var p = await _db.Set<Project>().AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct)
            ?? throw new NotFoundException("Project not found.");
        var row = (await LoadSingleRowAsync(p, ct));
        var items = await ItemsTotalAsync(id, ct);
        return new ProjectDto
        {
            Id = row.Id, ProjectNumber = row.ProjectNumber, Name = row.Name, NameEn = p.NameEn, CustomerId = row.CustomerId, CustomerName = row.CustomerName,
            ContractNumber = row.ContractNumber, ContractValue = row.ContractValue, CertifiedWorkValue = row.CertifiedWorkValue,
            ApprovedCertificates = row.ApprovedCertificates, InvoicedAmount = row.InvoicedAmount, CollectedAmount = row.CollectedAmount,
            CollectionBalance = row.CollectionBalance, CompletionPercent = row.CompletionPercent, Status = row.Status,
            Description = p.Description, PurchaseOrderNumber = p.PurchaseOrderNumber, AgreementId = p.AgreementId,
            ContractDate = p.ContractDate, StartDate = p.StartDate, EndDate = p.EndDate, DeliveryDate = p.DeliveryDate,
            CurrencyCode = p.CurrencyCode, CostCenterId = p.CostCenterId, Notes = p.Notes, Version = p.Version, AssignedToUserId = p.AssignedToUserId,
            ContractValueMode = p.ContractValueMode, ContractValueOverrideReason = p.ContractValueOverrideReason,
            ItemsTotal = items.Total, ActiveItemCount = items.Count,
            BillingBankId = p.BillingBankId, CustomerVendorNumber = p.CustomerVendorNumber, BillingZone = p.BillingZone,
            SignatoryName = p.SignatoryName, SignatoryTitle = p.SignatoryTitle, PreparerName = p.PreparerName, PreparerTitle = p.PreparerTitle,
            ClientApprovalRoles = p.ClientApprovalRoles,
            AdvanceBalance = await _db.Set<ProjectAdvance>().AsNoTracking().Where(a => a.ProjectId == id && a.Status == ProjectAdvanceStatuses.Invoiced)
                .SumAsync(a => a.TotalAmount - a.RecoveredAmount - a.RefundedAmount, ct),
            RetentionBalance = await RetentionBalanceAsync(id, ct),
        };
    }

    public Task<ProjectDto> CreateAsync(SaveProjectDto dto, CancellationToken ct = default)
        => _tx.RunAsync(async token =>
        {
            await ValidateProjectAsync(dto, null, token);
            var customer = await _db.Set<Customer>().AsNoTracking().FirstAsync(c => c.Id == dto.CustomerId, token);
            var project = new Project
            {
                ProjectNumber = await _numbers.NextAsync(ProjectNumberKey, "PRJ-", token),
                CreatedByUserId = _user.UserId,
                AssignedToUserId = dto.AssignedToUserId,
                Name = dto.Name.Trim(), NameEn = Clean(dto.NameEn), Description = Clean(dto.Description), CustomerId = customer.Id,
                CustomerName = customer.NameAr, CustomerVatNumber = customer.VatNumber,
                ContractNumber = Clean(dto.ContractNumber), PurchaseOrderNumber = Clean(dto.PurchaseOrderNumber),
                AgreementId = dto.AgreementId, ContractDate = DateOnly(dto.ContractDate), StartDate = DateOnly(dto.StartDate),
                EndDate = DateOnly(dto.EndDate), DeliveryDate = DateOnly(dto.DeliveryDate), ContractValue = dto.ContractValue,
                CurrencyCode = dto.CurrencyCode.Trim().ToUpperInvariant(), CostCenterId = dto.CostCenterId,
                // المشروع ساري من تعريفه (بلا خطوة تفعيل): البنود والمستخلصات والدفعات تبدأ مباشرة
                Status = ProjectStatuses.Active, Notes = Clean(dto.Notes), Version = Guid.NewGuid(),
            };
            ApplyBillingDetails(project, dto);
            // مشروع جديد بلا بنود: القيمة المُدخلة مبدئية في وضع «من البنود»، ويدوية صريحة في الوضع اليدوي
            project.ContractValueMode = ContractValueModeOf(dto.ContractValueMode, ProjectContractValueModes.Items);
            project.ContractValueOverrideReason = project.ContractValueMode == ProjectContractValueModes.Manual ? Clean(dto.ContractValueOverrideReason) : null;
            _db.Add(project);
            await _db.SaveChangesAsync(token);
            // حسابات المشروع وإعداده المالي الأول آلياً في معاملة التأسيس نفسها: لا مشروع بلا حسابات
            await EnsureDefaultSettingsAsync(project, token);
            return await GetAsync(project.Id, token);
        }, ct);

    public Task<ProjectDto> UpdateAsync(Guid id, SaveProjectDto dto, CancellationToken ct = default)
        => _tx.RunAsync(async token =>
        {
            var project = await _db.Set<Project>().FirstOrDefaultAsync(p => p.Id == id, token)
                ?? throw new NotFoundException("Project not found.");
            EnsureProjectEditable(project);
            if (dto.Version.HasValue && dto.Version != project.Version) throw new ConflictException("The project was changed by another user. Reload and retry.");
            await ValidateProjectAsync(dto, id, token);
            var customer = await _db.Set<Customer>().AsNoTracking().FirstAsync(c => c.Id == dto.CustomerId, token);
            project.Name = dto.Name.Trim(); project.NameEn = Clean(dto.NameEn); project.Description = Clean(dto.Description); project.CustomerId = customer.Id;
            project.CustomerName = customer.NameAr; project.CustomerVatNumber = customer.VatNumber;
            project.ContractNumber = Clean(dto.ContractNumber); project.PurchaseOrderNumber = Clean(dto.PurchaseOrderNumber);
            project.AgreementId = dto.AgreementId; project.ContractDate = DateOnly(dto.ContractDate); project.StartDate = DateOnly(dto.StartDate);
            project.EndDate = DateOnly(dto.EndDate); project.DeliveryDate = DateOnly(dto.DeliveryDate); project.ContractValue = dto.ContractValue;
            project.CurrencyCode = dto.CurrencyCode.Trim().ToUpperInvariant(); project.CostCenterId = dto.CostCenterId;
            project.AssignedToUserId = dto.AssignedToUserId; project.Notes = Clean(dto.Notes); project.Version = Guid.NewGuid();
            ApplyBillingDetails(project, dto);
            await ApplyContractValueAsync(project, dto, token);
            await RenameProjectAccountsAsync(project, token);
            await _db.SaveChangesAsync(token);
            return await GetAsync(id, token);
        }, ct);

    public Task<ProjectDto> SetStatusAsync(Guid id, string status, CancellationToken ct = default)
        => _tx.RunAsync(async token =>
        {
            var project = await LoadProjectAsync(id, token);
            var previous = project.Status;
            SetProjectStatus(project, status.Trim().ToLowerInvariant());
            if (previous != project.Status)
            {
                project.Version = Guid.NewGuid();
                await _db.SaveChangesAsync(token);
                await _audit.LogAsync("PROJECT_STATUS_CHANGED", nameof(Project), project.Id.ToString(), $"{previous} -> {project.Status}", token);
            }
            return await GetAsync(id, token);
        }, ct);

    public Task<List<ProjectItemDto>> ItemsAsync(Guid id, CancellationToken ct = default)
        => _db.Set<ProjectItem>().AsNoTracking().Where(i => i.ProjectId == id).OrderBy(i => i.SortOrder).ThenBy(i => i.LineNumber)
            .Select(i => new ProjectItemDto
            {
                Id = i.Id, ItemId = i.Id, ProductId = i.ProductId, LineNumber = i.LineNumber, Code = i.Code, Description = i.Description, Unit = i.Unit,
                MeasurementMethod = i.MeasurementMethod, ContractQuantity = i.ContractQuantity, UnitPrice = i.UnitPrice,
                ContractAmount = i.ContractAmount, VatRate = i.VatRate, VatCategory = i.VatCategory,
                VatExemptionReasonCode = i.VatExemptionReasonCode, RevenueAccountId = i.RevenueAccountId,
                SortOrder = i.SortOrder, IsActive = i.IsActive,
            }).ToListAsync(ct);

    public Task<List<ProjectItemDto>> SaveItemsAsync(Guid id, List<SaveProjectItemDto> items, CancellationToken ct = default)
        => _tx.RunAsync(async token =>
        {
            if (items.Count > 1000) throw new ValidationFailedException("A project may contain at most 1,000 lines per save.");
            var project = await LoadProjectAsync(id, token);
            EnsureProjectEditable(project);
            if (await _db.Set<ProgressCertificate>().AnyAsync(c => c.ProjectId == id &&
                c.Status != ProjectCertificateStatuses.Draft && c.Status != ProjectCertificateStatuses.Returned && c.Status != ProjectCertificateStatuses.Cancelled && c.Status != ProjectCertificateStatuses.Rejected, token))
                throw new ConflictException("Project items cannot be replaced while a certificate is submitted or approved.");
            if (items.Select(i => i.LineNumber).Distinct().Count() != items.Count || items.Any(i => i.LineNumber <= 0))
                throw new ValidationFailedException("Project item line numbers must be unique positive values.");
            var existing = await _db.Set<ProjectItem>().Where(i => i.ProjectId == id).ToListAsync(token);
            var suppliedIds = items.Where(i => i.Id.HasValue).Select(i => i.Id!.Value).ToHashSet();
            foreach (var old in existing.Where(i => !suppliedIds.Contains(i.Id)))
            {
                if (await _db.Set<ProgressCertificateItem>().AnyAsync(l => l.ProjectItemId == old.Id, token))
                    throw new ConflictException($"Project item {old.LineNumber} is referenced by a certificate and cannot be removed.");
                old.IsActive = false;
            }
            foreach (var dto in items)
            {
                ValidateItem(dto);
                ProjectItem row;
                if (dto.Id is Guid itemId)
                    row = existing.FirstOrDefault(i => i.Id == itemId) ?? throw new ValidationFailedException("An item does not belong to this project.");
                else
                {
                    row = new ProjectItem { ProjectId = id };
                    _db.Add(row);
                }
                if (dto.ProductId is Guid productId && !await _db.Set<Product>().AnyAsync(p => p.Id == productId, token))
                    throw new ValidationFailedException("The selected item was not found.");
                row.ProductId = dto.ProductId;
                row.LineNumber = dto.LineNumber; row.Code = Clean(dto.Code); row.Description = dto.Description.Trim(); row.Unit = dto.Unit.Trim();
                row.MeasurementMethod = dto.MeasurementMethod; row.ContractQuantity = dto.ContractQuantity; row.UnitPrice = dto.UnitPrice;
                row.ContractAmount = dto.MeasurementMethod == ProjectMeasurementMethods.Quantity
                    ? Round(dto.ContractQuantity * dto.UnitPrice) : Round(dto.ContractAmount);
                row.VatRate = dto.VatRate; row.VatCategory = dto.VatCategory; row.VatExemptionReasonCode = Clean(dto.VatExemptionReasonCode);
                row.RevenueAccountId = dto.RevenueAccountId; row.SortOrder = dto.SortOrder; row.IsActive = dto.IsActive;
                if (dto.RevenueAccountId.HasValue) await EnsurePostingAccountAsync(dto.RevenueAccountId.Value, token);
            }
            // البنود تُبنى تدريجياً في المشروع الساري: الفرق بين إجماليها وقيمة العقد اليدوية تنبيه في الواجهة لا مانع حفظ
            await _db.SaveChangesAsync(token);
            // وضع «من البنود»: قيمة العقد = إجمالي البنود النشطة بعد كل حفظ (والمشروع بلا بنود يبقى على قيمته المبدئية)
            if (project.ContractValueMode == ProjectContractValueModes.Items)
            {
                var (total, count) = await ItemsTotalAsync(id, token);
                if (count > 0 && project.ContractValue != total)
                {
                    project.ContractValue = total;
                    project.Version = Guid.NewGuid();
                    await _db.SaveChangesAsync(token);
                }
            }
            return await ItemsAsync(id, token);
        }, ct);

    public async Task<ProjectFinancialSettingsDto?> SettingsAsync(Guid id, CancellationToken ct = default)
    {
        await EnsureProjectExistsAsync(id, ct);
        var settings = await _db.Set<ProjectFinancialSettings>().AsNoTracking().Where(s => s.ProjectId == id)
            .OrderByDescending(s => s.VersionNumber).FirstOrDefaultAsync(ct);
        return settings == null ? null : ToSettingsDto(settings,
            await _db.Set<ProjectDeductionRule>().AsNoTracking().Where(r => r.SettingsId == settings.Id).ToListAsync(ct));
    }

    public Task<ProjectFinancialSettingsDto> SaveSettingsAsync(Guid id, SaveProjectFinancialSettingsDto dto, CancellationToken ct = default)
        => _tx.RunAsync(async token =>
        {
            var project = await LoadProjectAsync(id, token);
            EnsureProjectEditable(project);
            if (dto.DefaultVatRate is < 0 or > 100 || dto.AdvancePercent is < 0 or > 100 || dto.AdvanceRecoveryPercent is < 0 or > 100
                || dto.AdvanceFixedAmount is < 0 || dto.AdvanceRecoveryCap is < 0)
                throw new ValidationFailedException("Project financial setting values are outside their allowed ranges.");
            if (dto.DeductionRules.Select(r => r.Type).Distinct(StringComparer.Ordinal).Count() != dto.DeductionRules.Count
                || dto.DeductionRules.Any(r => !ProjectDeductionTypes.All.Contains(r.Type, StringComparer.Ordinal)))
                throw new ValidationFailedException("Deduction types must be unique and supported.");
            // الحسابات آلية: الحقل الفارغ يأخذ حساب المشروع المُنشأ له (أو حساب العميل/العقود)، والمحدد صراحةً يبقى كما هو
            var auto = await EnsureProjectAccountsAsync(project, token);
            dto.CustomerAccountId ??= auto.Customer; dto.RevenueAccountId ??= auto.Revenue;
            dto.AdvanceAccountId ??= auto.Advance; dto.AdvanceRecoveryAccountId ??= auto.Advance;
            foreach (var r in dto.DeductionRules) r.AccountId ??= DeductionAccount(r.Type, auto);
            foreach (var accountId in new[] { dto.CustomerAccountId, dto.RevenueAccountId, dto.AdvanceAccountId, dto.AdvanceRecoveryAccountId }
                         .Concat(dto.DeductionRules.Select(r => r.AccountId)).Where(x => x.HasValue).Select(x => x!.Value).Distinct())
                await EnsurePostingAccountAsync(accountId, token);
            foreach (var rule in dto.DeductionRules)
            {
                if (rule.Rate is < 0 or > 100 || rule.FixedAmount < 0 || rule.MaximumAmount is < 0 || rule.MaximumPercent is < 0 or > 100)
                    throw new ValidationFailedException("Deduction rate, amount or limit is invalid.");
                if (rule.CalculationMode is not ("percent" or "fixed")) throw new ValidationFailedException("Unsupported deduction calculation mode.");
                if (rule.CalculationBasis is not ("current_work" or "cumulative_work" or "taxable_amount" or "total_with_vat" or "contract_value"))
                    throw new ValidationFailedException("Unsupported deduction calculation basis.");
                if (rule.TaxTreatment is not ("before_tax" or "after_tax")) throw new ValidationFailedException("Unsupported deduction tax treatment.");
            }
            var version = (await _db.Set<ProjectFinancialSettings>().Where(s => s.ProjectId == id).Select(s => (int?)s.VersionNumber).MaxAsync(token) ?? 0) + 1;
            var row = new ProjectFinancialSettings
            {
                ProjectId = id, VersionNumber = version, EffectiveAt = DateTime.UtcNow,
                VatTreatment = Clean(dto.VatTreatment), DefaultVatRate = dto.DefaultVatRate,
                AdvanceEnabled = dto.AdvanceEnabled, AdvancePercent = dto.AdvancePercent, AdvanceFixedAmount = dto.AdvanceFixedAmount,
                AdvanceRecoveryPercent = dto.AdvanceRecoveryPercent, AdvanceRecoveryCap = dto.AdvanceRecoveryCap,
                AdvanceRecoveryMethod = Clean(dto.AdvanceRecoveryMethod), CustomerAccountId = dto.CustomerAccountId,
                RevenueAccountId = dto.RevenueAccountId, AdvanceAccountId = dto.AdvanceAccountId,
                // دورة المستخلص ثابتة (إصدار ← اعتماد إلزامي): المُرسل في هذين الحقلين يُهمل
                AdvanceRecoveryAccountId = dto.AdvanceRecoveryAccountId, RequireCertificateReview = false,
                RequireCertificateApproval = true, AllowContractValueOverride = dto.AllowContractValueOverride,
            };
            foreach (var r in dto.DeductionRules)
                row.DeductionRules.Add(new ProjectDeductionRule
                {
                    Type = r.Type, IsEnabled = r.IsEnabled, CalculationMode = r.CalculationMode, Rate = r.Rate, FixedAmount = r.FixedAmount,
                    CalculationBasis = r.CalculationBasis, MaximumAmount = r.MaximumAmount, MaximumPercent = r.MaximumPercent,
                    AccountId = r.AccountId, SettlementMode = r.SettlementMode, TaxTreatment = r.TaxTreatment, AllowManualAmount = r.AllowManualAmount,
                });
            _db.Add(row);
            await _db.SaveChangesAsync(token);
            await _audit.LogAsync("PROJECT_FINANCIAL_SETTINGS_VERSION_CREATED", nameof(ProjectFinancialSettings), row.Id.ToString(),
                $"Project {project.ProjectNumber}; version {version}", token);
            return ToSettingsDto(row, row.DeductionRules.ToList());
        }, ct);

    private async Task ValidateProjectAsync(SaveProjectDto dto, Guid? excludeId, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(dto.Name) || dto.Name.Trim().Length > 200) throw new ValidationFailedException("Project name is required and must be at most 200 characters.");
        if (dto.NameEn?.Trim().Length > 200) throw new ValidationFailedException("Project English name must be at most 200 characters.");
        if (dto.CustomerId == Guid.Empty || !await _db.Set<Customer>().AnyAsync(c => c.Id == dto.CustomerId && c.Status == "active", ct))
            throw new ValidationFailedException("Select an active customer.");
        if (dto.ContractValue < 0) throw new ValidationFailedException("Contract value cannot be negative.");
        if (string.IsNullOrWhiteSpace(dto.CurrencyCode) || dto.CurrencyCode.Trim().Length != 3) throw new ValidationFailedException("Currency code must contain three characters.");
        if (dto.StartDate.HasValue && dto.EndDate.HasValue && dto.StartDate.Value.Date > dto.EndDate.Value.Date) throw new ValidationFailedException("Project start date must not be after its end date.");
        if (dto.AgreementId is Guid agreementId)
        {
            var agreement = await _db.Set<Agreement>().AsNoTracking().FirstOrDefaultAsync(a => a.Id == agreementId, ct);
            if (agreement == null || agreement.Status != "active" || (agreement.CustomerId.HasValue && agreement.CustomerId != dto.CustomerId))
                throw new ValidationFailedException("The selected agreement is unavailable for this customer.");
        }
        if (dto.CostCenterId.HasValue && !await _db.Set<CostCenter>().AnyAsync(c => c.Id == dto.CostCenterId && c.IsActive, ct))
            throw new ValidationFailedException("Select an active cost center.");
        await ValidateBillingDetailsAsync(dto, excludeId, ct);
    }

    /// <summary>
    /// بيانات الفوترة والطباعة: أطوال الحقول، والبنك جهة بنكية للمنشأة نشطة. البنك المحفوظ مسبقاً يبقى وإن أُوقف بعدها
    /// (لا يُرفض تعديل بقية المشروع بسببه).
    /// </summary>
    private async Task ValidateBillingDetailsAsync(SaveProjectDto dto, Guid? projectId, CancellationToken ct)
    {
        foreach (var (value, max, name) in new[]
        {
            (dto.CustomerVendorNumber, 100, "Vendor number"), (dto.BillingZone, 50, "Zone"),
            (dto.SignatoryName, 200, "Signatory name"), (dto.SignatoryTitle, 100, "Signatory title"),
            (dto.PreparerName, 200, "Preparer name"), (dto.PreparerTitle, 100, "Preparer title"),
            (dto.ClientApprovalRoles, 500, "Client approval roles"),
            (dto.ContractValueOverrideReason, 500, "Contract value override reason"),
        })
            if (value?.Trim().Length > max) throw new ValidationFailedException($"{name} must be at most {max} characters.");

        if (dto.BillingBankId is not Guid bankId) return;
        var saved = projectId is Guid id
            && await _db.Set<Project>().AnyAsync(p => p.Id == id && p.BillingBankId == bankId, ct);
        if (!saved && !await _db.Set<BankEntity>().AnyAsync(b => b.Id == bankId && b.Status == "active", ct))
            throw new ValidationFailedException("Select an active bank for project billing.");
    }

    /// <summary>إجمالي بنود جدول الكميات النشطة وعددها (مبالغ البنود محسوبة ومقرّبة عند حفظها).</summary>
    private async Task<(decimal Total, int Count)> ItemsTotalAsync(Guid projectId, CancellationToken ct)
    {
        var amounts = await _db.Set<ProjectItem>().AsNoTracking().Where(i => i.ProjectId == projectId && i.IsActive).Select(i => i.ContractAmount).ToListAsync(ct);
        return (amounts.Sum(), amounts.Count);
    }

    private static string ContractValueModeOf(string? requested, string fallback)
    {
        var mode = string.IsNullOrWhiteSpace(requested) ? fallback : requested.Trim().ToLowerInvariant();
        if (!ProjectContractValueModes.All.Contains(mode, StringComparer.Ordinal))
            throw new ValidationFailedException("Contract value mode must be 'items' or 'manual'.");
        return mode;
    }

    /// <summary>
    /// قيمة العقد عند تعديل المشروع: «من البنود» = إجمالي البنود النشطة (المُرسل يُهمل ما دامت هناك بنود، وقبلها قيمة مبدئية)،
    /// و«يدوية» = المُرسلة، وسببها إلزامي إن اختلفت عن إجمالي البنود القائمة.
    /// </summary>
    private async Task ApplyContractValueAsync(Project project, SaveProjectDto dto, CancellationToken ct)
    {
        var mode = ContractValueModeOf(dto.ContractValueMode, project.ContractValueMode);
        var (total, count) = await ItemsTotalAsync(project.Id, ct);
        project.ContractValueMode = mode;
        if (mode == ProjectContractValueModes.Items)
        {
            project.ContractValue = count > 0 ? total : dto.ContractValue;
            project.ContractValueOverrideReason = null;
            return;
        }
        var reason = Clean(dto.ContractValueOverrideReason);
        if (reason?.Length > 500) throw new ValidationFailedException("Contract value override reason must be at most 500 characters.");
        if (count > 0 && Math.Abs(dto.ContractValue - total) >= 0.005m && reason == null)
            throw new ValidationFailedException(
                $"The manual contract value ({dto.ContractValue:N2}) differs from the bill of quantities total ({total:N2}). Enter the override reason, or switch the contract value to follow the items.");
        project.ContractValue = dto.ContractValue;
        project.ContractValueOverrideReason = reason;
    }

    private static void ApplyBillingDetails(Project project, SaveProjectDto dto)
    {
        project.BillingBankId = dto.BillingBankId;
        project.CustomerVendorNumber = Clean(dto.CustomerVendorNumber);
        project.BillingZone = Clean(dto.BillingZone);
        project.SignatoryName = Clean(dto.SignatoryName);
        project.SignatoryTitle = Clean(dto.SignatoryTitle);
        project.PreparerName = Clean(dto.PreparerName);
        project.PreparerTitle = Clean(dto.PreparerTitle);
        project.ClientApprovalRoles = Clean(dto.ClientApprovalRoles);
    }

    private static void ValidateItem(SaveProjectItemDto item)
    {
        if (item.LineNumber <= 0 || string.IsNullOrWhiteSpace(item.Description) || item.Description.Trim().Length > 2000 || string.IsNullOrWhiteSpace(item.Unit))
            throw new ValidationFailedException("Each project item needs a positive line number, description and unit.");
        if (!ProjectMeasurementMethods.All.Contains(item.MeasurementMethod, StringComparer.Ordinal)) throw new ValidationFailedException("Unsupported project item measurement method.");
        if (item.ContractQuantity < 0 || item.UnitPrice < 0 || item.ContractAmount < 0 || item.VatRate is < 0 or > 100)
            throw new ValidationFailedException("Project item quantity, price, amount or tax rate is invalid.");
        if (item.MeasurementMethod == ProjectMeasurementMethods.Quantity && (item.ContractQuantity <= 0 || item.UnitPrice <= 0))
            throw new ValidationFailedException("Quantity measured items need positive quantity and unit price.");
        if (item.MeasurementMethod != ProjectMeasurementMethods.Quantity && item.ContractAmount <= 0)
            throw new ValidationFailedException("Percent and lump-sum items need a positive contractual amount.");
        if (item.VatCategory is not ("standard" or "zero_rated" or "exempt" or "out_of_scope"))
            throw new ValidationFailedException("Unsupported VAT category.");
        if (item.VatCategory != "standard" && item.VatRate != 0) throw new ValidationFailedException("Non-standard VAT categories must have a zero VAT rate.");
    }

    private async Task EnsurePostingAccountAsync(Guid id, CancellationToken ct)
    {
        if (!await _db.Set<Account>().AnyAsync(a => a.Id == id && a.IsActive && !a.IsGroup, ct))
            throw new ValidationFailedException("Select an active posting account.");
    }

    private async Task<ProjectListRowDto> LoadSingleRowAsync(Project p, CancellationToken ct)
    {
        var certs = await _db.Set<ProgressCertificate>().AsNoTracking()
            .Where(c => c.ProjectId == p.Id && (c.Status == ProjectCertificateStatuses.Approved || c.Status == ProjectCertificateStatuses.Invoiced)).ToListAsync(ct);
        var links = await _db.Set<ProjectInvoiceLink>().AsNoTracking().Where(l => l.ProjectId == p.Id).ToListAsync(ct);
        var invoiceIds = links.Select(l => l.InvoiceId).Distinct().ToList();
        var invoices = invoiceIds.Count == 0 ? new List<InvoiceBase>() : await _db.Set<InvoiceBase>().AsNoTracking().Where(i => invoiceIds.Contains(i.Id)).ToListAsync(ct);
        var paid = await CollectedByInvoiceAsync(invoiceIds, ct);
        var invoiceTotal = links.Join(invoices, l => l.InvoiceId, i => i.Id, (_, i) => i.GrandTotal).Sum();
        var collected = links.Sum(l => paid.GetValueOrDefault(l.InvoiceId));
        var work = certs.Sum(c => c.CurrentWorkValue);
        return new ProjectListRowDto
        {
            Id = p.Id, ProjectNumber = p.ProjectNumber, Name = p.Name, NameEn = p.NameEn, CustomerId = p.CustomerId, CustomerName = p.CustomerName,
            ContractNumber = p.ContractNumber, ContractValue = p.ContractValue, CurrencyCode = p.CurrencyCode, CertifiedWorkValue = work, ApprovedCertificates = certs.Count,
            InvoicedAmount = invoiceTotal, CollectedAmount = collected, CollectionBalance = Math.Max(0, invoiceTotal - collected),
            CompletionPercent = p.ContractValue > 0 ? Math.Min(100m, work / p.ContractValue * 100m) : 0m, Status = p.Status,
        };
    }

    private async Task<Dictionary<Guid, decimal>> CollectedByInvoiceAsync(IReadOnlyCollection<Guid> invoiceIds, CancellationToken ct)
    {
        if (invoiceIds.Count == 0) return new Dictionary<Guid, decimal>();
        return await (from a in _db.Set<VoucherAllocation>().AsNoTracking()
                      join v in _db.Set<Voucher>().AsNoTracking() on a.VoucherId equals v.Id
                      where invoiceIds.Contains(a.InvoiceId) && v.Type == VoucherType.Receipt
                      group a by a.InvoiceId into g
                      select new { Id = g.Key, Amount = g.Sum(x => x.Amount) }).ToDictionaryAsync(x => x.Id, x => x.Amount, ct);
    }

    /// <summary>
    /// رصيد المحتجزات = ما احتُجز في فواتير المستخلصات (ضمان حسن التنفيذ والدفعة المؤجلة، وكلاهما على حساب محتجزات المشروع)
    /// − ما أُفرج عنه. المعتمد غير المفوتر لم يُقيَّد بعد فلا يدخل.
    /// </summary>
    private async Task<decimal> RetentionBalanceAsync(Guid id, CancellationToken ct)
    {
        var held = await _db.Set<ProgressCertificateDeduction>().AsNoTracking()
            .Where(d => (d.Type == ProjectDeductionTypes.PerformanceRetention || d.Type == ProjectDeductionTypes.DeferredPayment)
                && _db.Set<ProgressCertificate>().Any(c => c.Id == d.CertificateId && c.ProjectId == id && c.Status == ProjectCertificateStatuses.Invoiced))
            .SumAsync(d => (decimal?)d.Amount, ct) ?? 0m;
        var released = await _db.Set<ProjectRetentionSettlement>().AsNoTracking().Where(s => s.ProjectId == id && s.Kind == "release").SumAsync(s => (decimal?)s.Amount, ct) ?? 0m;
        return held - released;
    }

    private async Task<Project> LoadProjectAsync(Guid id, CancellationToken ct)
        => await _db.Set<Project>().FirstOrDefaultAsync(p => p.Id == id, ct) ?? throw new NotFoundException("Project not found.");
    private async Task EnsureProjectExistsAsync(Guid id, CancellationToken ct)
    {
        if (!await _db.Set<Project>().AnyAsync(p => p.Id == id, ct)) throw new NotFoundException("Project not found.");
    }
    private static void EnsureProjectEditable(Project project)
    {
        if (project.Status is ProjectStatuses.Closed or ProjectStatuses.Cancelled) throw new ConflictException("The project is closed or cancelled.");
    }
    private static void SetProjectStatus(Project project, string status)
    {
        var valid = (project.Status, status) switch
        {
            (ProjectStatuses.Draft, ProjectStatuses.Active or ProjectStatuses.Cancelled) => true,
            (ProjectStatuses.Active, ProjectStatuses.Suspended or ProjectStatuses.Closed or ProjectStatuses.Cancelled) => true,
            (ProjectStatuses.Suspended, ProjectStatuses.Active or ProjectStatuses.Cancelled) => true,
            _ => false,
        };
        if (!valid && project.Status != status) throw new ConflictException($"Project cannot move from '{project.Status}' to '{status}'.");
        project.Status = status;
    }
    private static DateTime? DateOnly(DateTime? value) => value?.Date;
    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    private static decimal Round(decimal value) => decimal.Round(value, 2, MidpointRounding.AwayFromZero);
}

