using ERP.Core.Contracts.Shared;
using ERP.Core.Models.Accounting;
using ERP.Core.Models.Accounting.Projects;
using ERP.Core.Models.Shared;
using Microsoft.EntityFrameworkCore;

namespace ERP.Service.Services.Accounting;

/// <summary>
/// حسابات المشروع المحاسبي تُنشأ آلياً مع المشروع، فلا يحتاج المستخدم إلى ربطها يدوياً:
/// <list type="bullet">
/// <item>ثلاثة حسابات فرعية باسم المشروع ورقمه (<see cref="LinkedEntityType.Project"/>): إيراده، ودفعاته المقدمة، ومحتجزاته.
/// كل منها يُنشأ بجوار حساب الدور المقابل في شجرة المنشأة (تحت أبيه) لا تحته، لأن المحرك يرفض الترحيل على حساب له فروع
/// وحسابات الأدوار (المبيعات، دفعات العقود، المحتجزات) يُرحَّل عليها مباشرة. الحساب يُعرف بنوعه (إيراد/التزام/أصل) فلا يتكرر.</item>
/// <item>حساب العميل هو حسابه في دليل العملاء، والغرامات والخصومات الأخرى على حسابي العقود في إعدادات المنشأة.</item>
/// </list>
/// أدوار العقود الناقصة تُهيَّأ أولاً (<see cref="ContractAccountsSetup.EnsureMissingAsync"/>) فتعمل في المنشآت القديمة أيضاً.
/// </summary>
public sealed partial class ProjectService
{
    private sealed record ProjectAccountSet(Guid? Customer, Guid Revenue, Guid Advance, Guid Retention, Guid? Penalty, Guid? OtherDeductions);

    private async Task<ProjectAccountSet> EnsureProjectAccountsAsync(Project project, CancellationToken ct)
    {
        await ContractAccountsSetup.EnsureMissingAsync(_db, ct);
        var settings = await PostingAccounts.SettingsAsync(_db, ct);
        var advanceRole = settings.ContractAccountRef(nameof(AccountingSettings.ContractAdvancesReceivedAccountCode));
        var retentionRole = settings.ContractAccountRef(nameof(AccountingSettings.ContractRetentionReceivableAccountCode));
        var penalty = settings.ContractAccountRef(nameof(AccountingSettings.ContractPenaltiesExpenseAccountCode));
        var other = settings.ContractAccountRef(nameof(AccountingSettings.ContractOtherDeductionsAccountCode));

        var (label, labelEn) = AccountLabels(project);
        var revenue = await DedicatedAccountAsync(project, settings.SalesRevenue(), AccountCategory.Revenue,
            $"إيرادات مشروع {label}", $"Project Revenue - {labelEn}", ct);
        var advance = await DedicatedAccountAsync(project, advanceRole.Code, AccountCategory.Liability,
            $"دفعات مقدمة مشروع {label}", $"Project Advances - {labelEn}", ct);
        var retention = await DedicatedAccountAsync(project, retentionRole.Code, AccountCategory.Asset,
            $"محتجزات مشروع {label}", $"Project Retentions - {labelEn}", ct);

        var customer = await _db.Set<Customer>().AsNoTracking().Where(c => c.Id == project.CustomerId)
            .Select(c => new { c.AccountId, c.AccountCode }).FirstOrDefaultAsync(ct);
        var customerAccount = customer?.AccountId
            ?? (string.IsNullOrWhiteSpace(customer?.AccountCode) ? null
                : await _db.Set<Account>().Where(a => a.Code == customer.AccountCode).Select(a => (Guid?)a.Id).FirstOrDefaultAsync(ct));

        return new ProjectAccountSet(customerAccount, revenue, advance, retention,
            penalty.Id ?? await AccountIdAsync(penalty.Code, ct), other.Id ?? await AccountIdAsync(other.Code, ct));
    }

    /// <summary>حساب المشروع من نوعه، وإلا يُنشأ تحت أب حساب الدور (المجموعة التي فيها حسابات المنشأة المماثلة).</summary>
    private async Task<Guid> DedicatedAccountAsync(Project project, string roleCode, AccountCategory type, string nameAr, string nameEn, CancellationToken ct)
    {
        var existing = await _db.Set<Account>()
            .Where(a => a.LinkedEntityType == LinkedEntityType.Project && a.LinkedEntityId == project.Id && a.Type == type)
            .Select(a => (Guid?)a.Id).FirstOrDefaultAsync(ct);
        if (existing is Guid id) return id;
        var parentCode = await _db.Set<Account>().Where(a => a.Code == roleCode).Select(a => a.ParentCode).FirstOrDefaultAsync(ct)
            ?? throw new ConflictException(string.Format(Messages.ParentAccountMissingInChart, roleCode));
        return (await _accounts.CreateLinkedChildAccountAsync(parentCode, LinkedEntityType.Project, project.Id, nameAr, nameEn, ct)).Id;
    }

    private async Task<Guid?> AccountIdAsync(string code, CancellationToken ct)
        => await _db.Set<Account>().Where(a => a.Code == code).Select(a => (Guid?)a.Id).FirstOrDefaultAsync(ct);

    /// <summary>إعادة تسمية حسابات المشروع بعد تغيير اسمه (الأرقام لا تتغير).</summary>
    private async Task RenameProjectAccountsAsync(Project project, CancellationToken ct)
    {
        var (label, labelEn) = AccountLabels(project);
        var accounts = await _db.Set<Account>()
            .Where(a => a.LinkedEntityType == LinkedEntityType.Project && a.LinkedEntityId == project.Id).ToListAsync(ct);
        foreach (var a in accounts)
        {
            (a.NameAr, a.NameEn) = a.Type switch
            {
                AccountCategory.Revenue => ($"إيرادات مشروع {label}", $"Project Revenue - {labelEn}"),
                AccountCategory.Liability => ($"دفعات مقدمة مشروع {label}", $"Project Advances - {labelEn}"),
                AccountCategory.Asset => ($"محتجزات مشروع {label}", $"Project Retentions - {labelEn}"),
                _ => (a.NameAr, a.NameEn),
            };
        }
    }

    /// <summary>الاسم العربي للحسابات العربية، والإنجليزي (أو العربي عند غيابه) للإنجليزية.</summary>
    private static (string Ar, string En) AccountLabels(Project project)
        => ($"{project.Name} ({project.ProjectNumber})",
            $"{(string.IsNullOrWhiteSpace(project.NameEn) ? project.Name : project.NameEn)} ({project.ProjectNumber})");

    /// <summary>
    /// الإعداد الافتراضي (الإصدار 1) لمشروع بلا إعدادات ولا شاشة لها: ضريبة 15٪، مراجعة واعتماد المستخلص، الدفعات المقدمة مسموحة،
    /// وقواعد الاستقطاع كلها معطلة لكن بحساباتها، فيكفي تفعيل القاعدة ونسبتها. يُعاد الإعداد القائم كما هو.
    /// </summary>
    private async Task<ProjectFinancialSettings> EnsureDefaultSettingsAsync(Project project, CancellationToken ct)
    {
        var current = await _db.Set<ProjectFinancialSettings>().Include(s => s.DeductionRules).Where(s => s.ProjectId == project.Id)
            .OrderByDescending(s => s.VersionNumber).FirstOrDefaultAsync(ct);
        if (current != null) return current;
        var accounts = await EnsureProjectAccountsAsync(project, ct);
        var row = new ProjectFinancialSettings
        {
            ProjectId = project.Id, VersionNumber = 1, EffectiveAt = DateTime.UtcNow,
            VatTreatment = "standard", DefaultVatRate = 15m, AdvanceEnabled = true,
            CustomerAccountId = accounts.Customer, RevenueAccountId = accounts.Revenue,
            AdvanceAccountId = accounts.Advance, AdvanceRecoveryAccountId = accounts.Advance,
            RequireCertificateReview = false, RequireCertificateApproval = true,
        };
        foreach (var type in ProjectDeductionTypes.All)
            row.DeductionRules.Add(new ProjectDeductionRule
            {
                Type = type, IsEnabled = false, AccountId = DeductionAccount(type, accounts),
            });
        _db.Add(row);
        await _db.SaveChangesAsync(ct);
        await _audit.LogAsync("PROJECT_FINANCIAL_SETTINGS_VERSION_CREATED", nameof(ProjectFinancialSettings), row.Id.ToString(),
            $"Project {project.ProjectNumber}; version 1 (automatic)", ct);
        return row;
    }

    private static Guid? DeductionAccount(string type, ProjectAccountSet accounts) => type switch
    {
        ProjectDeductionTypes.AdvanceRecovery => accounts.Advance,
        ProjectDeductionTypes.PerformanceRetention or ProjectDeductionTypes.DeferredPayment => accounts.Retention,
        ProjectDeductionTypes.Penalty => accounts.Penalty,
        _ => accounts.OtherDeductions,
    };
}
