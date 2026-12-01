using ERP.Core.Contracts.Accounting;
using ERP.Core.DTOs.Accounting.Projects;
using ERP.Core.Models.Accounting.Projects;
using ERP.Service.Services.Shared;

namespace ERP.Service.Services.Accounting;

/// <summary>
/// فوترة المشروع وقيوده (على حسابات المشروع الآلية، وفواتيرها فواتير بيع نظامية مرحّلة آجلة تُرسل للهيئة كبقية الفواتير):
/// <list type="bullet">
/// <item>الدفعة المقدمة: فاتورة بقيمتها وضريبتها، وإيرادها على حساب «دفعات مقدمة المشروع» (التزام) حتى يُسترد.</item>
/// <item>المستخلص المعتمد: فاتورة بسطر لكل فئة/نسبة ضريبة بالخاضع بعد الاسترداد. الاستقطاعات بعد الضريبة (المحتجزات والغرامة
/// والخصومات) أجزاء «استقطاع عقد» على حساباتها، فيبقى على ذمة العميل الصافي المستحق وحده. الاسترداد بقيد مرافق من حساب
/// الدفعات إلى إيراد المشروع، ويُحدَّث المسترد من كل دفعة. مستخلص خاضعه صفر (كله استرداد) يُسوّى بالقيد وحده بلا فاتورة.</item>
/// <item>الإفراج عن المحتجزات: قيد بلا فاتورة (الضريبة سبقت في المستخلصات) يعيد المحتجز لذمة العميل.</item>
/// </list>
/// كل عملية في معاملة واحدة، والإرسال للهيئة بعد اكتمالها (الرفض يُحفظ على الفاتورة ولا يُفشل الفوترة).
/// </summary>
public sealed partial class ProjectService
{
    private const string AdvancePurpose = "advance";
    private const string CertificatePurpose = "certificate";
    private const string RetentionRelease = "release";

    // ---------- المستخلص ----------

    public async Task<ProjectCertificateDto> InvoiceCertificateAsync(Guid id, Guid certificateId, ProjectInvoiceRequestDto dto, CancellationToken ct = default)
    {
        var invoiceId = await _tx.RunAsync(async token =>
        {
            var project = await LoadProjectAsync(id, token);
            RequireProjectActive(project);
            await RequireBaseCurrencyAsync(project, token);
            var cert = await _db.Set<ProgressCertificate>().Include(c => c.Items).Include(c => c.Deductions)
                .FirstOrDefaultAsync(c => c.ProjectId == id && c.Id == certificateId, token) ?? throw new NotFoundException("Certificate not found.");
            if (cert.Status != ProjectCertificateStatuses.Approved) throw new ConflictException("Only approved certificates can be invoiced.");
            var settings = await SettingsVersionAsync(id, cert.SettingsVersionNumber, token);
            var accounts = await EnsureProjectAccountsAsync(project, token);
            var revenue = await AccountRefAsync(settings.RevenueAccountId ?? accounts.Revenue, token);
            var recoveries = cert.Deductions.Where(d => d.Type == ProjectDeductionTypes.AdvanceRecovery).ToList();
            var recovery = recoveries.Sum(d => d.Amount);
            await EnsureRecoveriesAvailableAsync(cert, recoveries, token);
            var day = (dto.Date ?? cert.CertificateDate).Date;
            var title = $"مستخلص رقم {cert.SequenceNumber} ({cert.CertificateNumber}) - مشروع {project.Name} ({project.ProjectNumber})";

            Guid? invoiceCreated = null;
            if (cert.TaxableAmount > 0)
            {
                var request = await ProjectInvoiceRequestAsync(project, title, day, "project_certificate", cert.Id, cert.CertificateNumber, token);
                (request.RevenueAccountCode, request.RevenueAccountId) = (revenue.Code, revenue.Id);
                request.Items = await CertificateInvoiceLinesAsync(cert, recoveries, title, token);
                // مستخلص اعتُمد بحساب سابق (ضريبة كل بند مقرّبة وحدها): فرق التقريب بالهللات يُوفَّق مع ضريبة الفاتورة، والأكبر يُرفض
                var lineVat = request.Items.Where(i => i.VatCategory == VatCategory.Standard).Sum(i => Round(i.UnitPrice * i.VatRate / 100m));
                var lineTotal = Round(request.Items.Sum(i => i.UnitPrice) + lineVat);
                if (lineTotal != cert.TotalWithVat)
                {
                    if (Math.Abs(lineTotal - cert.TotalWithVat) > 0.05m)
                        throw new ConflictException("The certificate totals no longer match its lines; return and resubmit the certificate.");
                    cert.VatAmount = lineVat; cert.TotalWithVat = lineTotal; cert.NetPayable = Round(lineTotal - cert.TotalDeductions);
                }
                // الاستقطاعات بعد الضريبة على حساباتها (المتطابقة تُجمع)، والآجل = الصافي المستحق
                var settlements = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase);
                foreach (var d in cert.Deductions.Where(x => x.Type != ProjectDeductionTypes.AdvanceRecovery && x.Amount > 0))
                {
                    var account = await AccountRefAsync(d.AccountId ?? DeductionAccount(d.Type, accounts)
                        ?? throw new ValidationFailedException($"No account is configured for the '{d.Type}' deduction."), token);
                    settlements[account.Code] = settlements.GetValueOrDefault(account.Code) + d.Amount;
                }
                if (settlements.Count > 0)
                {
                    request.IsSplitPayment = true;
                    request.PaymentSplits = settlements.Select(s => new InvoicePaymentSplitDto
                    {
                        Method = PaymentMethod.ContractSettlement, PaymentMethodCode = s.Key, Amount = s.Value, Reference = cert.CertificateNumber,
                    }).ToList();
                    if (cert.NetPayable > 0) request.PaymentSplits.Add(new InvoicePaymentSplitDto { Method = PaymentMethod.Credit, Amount = cert.NetPayable });
                }
                var invoice = await _sales.CreateAsync(request, token);
                // فاتورة لا تطابق المستخلص المعتمد تُرفض كلها (المعاملة تُلغى): المستخلص مصدر المبالغ
                if (Math.Abs(invoice.GrandTotal - cert.TotalWithVat) > 0.01m)
                    throw new ConflictException($"The invoice total ({invoice.GrandTotal:0.00}) does not match the approved certificate ({cert.TotalWithVat:0.00}).");
                cert.InvoiceId = invoice.Id; cert.InvoiceNumber = invoice.InvoiceNumber;
                _db.Add(new ProjectInvoiceLink
                {
                    ProjectId = id, InvoiceId = invoice.Id, CertificateId = cert.Id, Purpose = CertificatePurpose,
                    InvoiceNumber = invoice.InvoiceNumber, LinkedAt = DateTime.UtcNow,
                });
                invoiceCreated = invoice.Id;
            }
            else if (recovery <= 0) throw new ValidationFailedException("The certificate has nothing to invoice.");

            if (recovery > 0)
            {
                // الاسترداد: من حساب الدفعات المقدمة (التزام) إلى إيراد المشروع بصافيه؛ ضريبته حُصّلت في فاتورة الدفعة
                var advanceAccount = await AccountRefAsync(settings.AdvanceRecoveryAccountId ?? settings.AdvanceAccountId ?? accounts.Advance, token);
                var note = $"استرداد دفعة مقدمة - مستخلص {cert.CertificateNumber} - مشروع {project.ProjectNumber}";
                await _posting.PostAsync(new GenericPostingRequest
                {
                    Date = day, Description = note, SourceType = "project_certificate_recovery", SourceId = cert.Id, SourceNumber = cert.CertificateNumber,
                    Lines = new List<PostingLine>
                    {
                        new(advanceAccount, recovery, 0, note, project.CostCenterId),
                        new(revenue, 0, recovery, note, project.CostCenterId),
                    },
                }, token);
                await ApplyRecoveredAmountsAsync(cert, recoveries, token);
            }

            var prior = cert.Status;
            cert.Status = ProjectCertificateStatuses.Invoiced; cert.Version = Guid.NewGuid();
            _db.Add(new ProjectCertificateTransition { CertificateId = cert.Id, FromStatus = prior, ToStatus = cert.Status, UserId = _user.UserId, UserName = UserName, At = DateTime.UtcNow,
                Note = cert.InvoiceNumber ?? "settled by advance recovery" });
            await _db.SaveChangesAsync(token);
            await _audit.LogAsync("PROJECT_CERTIFICATE_INVOICED", nameof(ProgressCertificate), cert.Id.ToString(),
                $"{cert.CertificateNumber} → {cert.InvoiceNumber ?? "-"}", token);
            return invoiceCreated;
        }, ct);
        await SubmitToZatcaAsync(invoiceId, ct);
        return await GetCertificateAsync(id, certificateId, ct);
    }

    /// <summary>
    /// سطر فاتورة لكل فئة ونسبة ضريبة (وسبب الإعفاء) بمجموع أعمال المستخلص فيها، والاسترداد يُخصم من مجموعة نسبة ضريبة الدفعة.
    /// المجموعات نفسها التي حُسبت عليها ضريبة المستخلص، فتطابق الفاتورة المستخلص.
    /// </summary>
    private async Task<List<InvoiceItemDto>> CertificateInvoiceLinesAsync(ProgressCertificate cert, List<ProgressCertificateDeduction> recoveries, string title, CancellationToken ct)
    {
        var reasons = await _db.Set<ProjectItem>().AsNoTracking().Where(i => i.ProjectId == cert.ProjectId)
            .ToDictionaryAsync(i => i.Id, i => i.VatExemptionReasonCode, ct);
        var groups = cert.Items
            .GroupBy(i => (Group: VatGroup(i.VatCategory, i.VatRate), Reason: i.VatCategory == "standard" ? null : reasons.GetValueOrDefault(i.ProjectItemId)))
            .Select(g => (g.Key.Group, g.Key.Reason, Net: g.Sum(i => i.CurrentAmount), Recovered: 0m))
            .ToList();
        if (recoveries.Count > 0)
        {
            var advanceIds = recoveries.Where(d => d.AdvanceId.HasValue).Select(d => d.AdvanceId!.Value).Distinct().ToList();
            var rates = await _db.Set<ProjectAdvance>().AsNoTracking().Where(a => advanceIds.Contains(a.Id)).ToDictionaryAsync(a => a.Id, AdvanceVatRate, ct);
            foreach (var d in recoveries)
            {
                var key = VatGroup("standard", d.AdvanceId is Guid aid ? rates.GetValueOrDefault(aid) : 0m);
                var index = groups.FindIndex(x => x.Group == key && x.Net - x.Recovered >= d.Amount);
                if (index < 0) throw new ConflictException("The advance recovery no longer matches the certificate lines; edit and resubmit the certificate.");
                var hit = groups[index];
                groups[index] = (hit.Group, hit.Reason, hit.Net, hit.Recovered + d.Amount);
            }
        }
        var several = groups.Count(g => g.Net - g.Recovered > 0) > 1;
        return groups.Where(g => g.Net - g.Recovered > 0).Select(g => new InvoiceItemDto
        {
            ItemId = Guid.Empty, Unit = "خدمة", Quantity = 1, UnitPrice = Round(g.Net - g.Recovered),
            ItemName = title
                + (several ? $" — {VatCategoryName(g.Group.Category)}{(g.Group.Category == "standard" ? $" {g.Group.Rate:0.##}%" : string.Empty)}" : string.Empty)
                + (g.Recovered > 0 ? $" — أعمال {g.Net:0.00} ناقص استرداد دفعة مقدمة {g.Recovered:0.00}" : string.Empty),
            VatRate = g.Group.Rate, VatCategory = ToVatCategory(g.Group.Category), VatExemptionReasonCode = g.Reason,
        }).ToList();
    }

    /// <summary>حارس عند الفوترة: كل دفعة يُسترد منها ما زال لها المتبقي الكافي (بعد المستخلصات المعتمدة والمفوترة الأخرى).</summary>
    private async Task EnsureRecoveriesAvailableAsync(ProgressCertificate cert, List<ProgressCertificateDeduction> recoveries, CancellationToken ct)
    {
        if (recoveries.Count == 0) return;
        var open = (await OutstandingAdvancesAsync(cert.ProjectId, cert.Id, ct)).ToDictionary(x => x.Advance.Id, x => x.Open);
        foreach (var g in recoveries.GroupBy(d => d.AdvanceId))
            if (g.Key is not Guid advanceId || g.Sum(d => d.Amount) > open.GetValueOrDefault(advanceId) + 0.005m)
                throw new ConflictException("The advance recovery exceeds the advance balance; edit and resubmit the certificate.");
    }

    /// <summary>المسترد من كل دفعة بإجماليه (شامل الضريبة) للعرض: نسبة المسترد قبل الضريبة من صافيها، والاسترداد الكامل يقفلها بلا كسر.</summary>
    private async Task ApplyRecoveredAmountsAsync(ProgressCertificate cert, List<ProgressCertificateDeduction> recoveries, CancellationToken ct)
    {
        var ids = recoveries.Where(d => d.AdvanceId.HasValue).Select(d => d.AdvanceId!.Value).Distinct().ToList();
        var before = await RecoveredByAdvanceAsync(ids, cert.Id, includeApproved: false, ct);
        var advances = await _db.Set<ProjectAdvance>().Where(a => ids.Contains(a.Id)).ToListAsync(ct);
        foreach (var advance in advances)
        {
            var net = before.GetValueOrDefault(advance.Id) + recoveries.Where(d => d.AdvanceId == advance.Id).Sum(d => d.Amount);
            advance.RecoveredAmount = net >= advance.AmountBeforeVat || advance.AmountBeforeVat <= 0
                ? Math.Max(0, advance.TotalAmount - advance.RefundedAmount)
                : Round(net * advance.TotalAmount / advance.AmountBeforeVat);
        }
    }

    // ---------- الدفعة المقدمة ----------

    public async Task<ProjectAdvanceDto> InvoiceAdvanceAsync(Guid id, Guid advanceId, ProjectInvoiceRequestDto dto, CancellationToken ct = default)
    {
        var invoiceId = await _tx.RunAsync(async token =>
        {
            var project = await LoadProjectAsync(id, token);
            RequireProjectActive(project);
            await RequireBaseCurrencyAsync(project, token);
            var advance = await _db.Set<ProjectAdvance>().FirstOrDefaultAsync(a => a.ProjectId == id && a.Id == advanceId, token)
                ?? throw new NotFoundException("Advance not found.");
            if (advance.Status != ProjectAdvanceStatuses.Draft) throw new ConflictException("Only draft advances can be invoiced.");
            var settings = await EnsureDefaultSettingsAsync(project, token);
            var accounts = await EnsureProjectAccountsAsync(project, token);
            var advanceAccount = await AccountRefAsync(settings.AdvanceAccountId ?? accounts.Advance, token);
            var rate = AdvanceVatRate(advance);
            var day = (dto.Date ?? advance.AdvanceDate).Date;
            var title = $"دفعة مقدمة {advance.AdvanceNumber} - مشروع {project.Name} ({project.ProjectNumber})";

            var request = await ProjectInvoiceRequestAsync(project, title, day, "project_advance", advance.Id, advance.AdvanceNumber, token);
            // إيراد الدفعة التزام على العميل حتى يُسترد بالمستخلصات
            (request.RevenueAccountCode, request.RevenueAccountId) = (advanceAccount.Code, advanceAccount.Id);
            request.Items = new List<InvoiceItemDto>
            {
                new()
                {
                    ItemId = Guid.Empty, ItemName = title, Unit = "خدمة", Quantity = 1, UnitPrice = advance.AmountBeforeVat, VatRate = rate,
                    VatCategory = rate > 0 ? VatCategory.Standard : null,
                },
            };
            var invoice = await _sales.CreateAsync(request, token);
            // الفاتورة مصدر المبالغ: الضريبة والإجمالي كما رُحِّلا
            advance.InvoiceId = invoice.Id; advance.InvoiceNumber = invoice.InvoiceNumber;
            advance.VatAmount = invoice.VatTotal; advance.TotalAmount = invoice.GrandTotal;
            advance.Status = ProjectAdvanceStatuses.Invoiced;
            _db.Add(new ProjectInvoiceLink
            {
                ProjectId = id, InvoiceId = invoice.Id, AdvanceId = advance.Id, Purpose = AdvancePurpose,
                InvoiceNumber = invoice.InvoiceNumber, LinkedAt = DateTime.UtcNow,
            });
            await _db.SaveChangesAsync(token);
            await _audit.LogAsync("PROJECT_ADVANCE_INVOICED", nameof(ProjectAdvance), advance.Id.ToString(), $"{advance.AdvanceNumber} → {invoice.InvoiceNumber}", token);
            return (Guid?)invoice.Id;
        }, ct);
        await SubmitToZatcaAsync(invoiceId, ct);
        return (await AdvancesAsync(id, ct)).First(a => a.Id == advanceId);
    }

    public Task<ProjectAdvanceDto> CancelAdvanceAsync(Guid id, Guid advanceId, CancellationToken ct = default)
        => _tx.RunAsync(async token =>
        {
            var advance = await _db.Set<ProjectAdvance>().FirstOrDefaultAsync(a => a.ProjectId == id && a.Id == advanceId, token)
                ?? throw new NotFoundException("Advance not found.");
            if (advance.Status != ProjectAdvanceStatuses.Draft) throw new ConflictException("Only draft advances can be cancelled; an invoiced advance is reversed by a credit note.");
            advance.Status = ProjectAdvanceStatuses.Cancelled;
            await _db.SaveChangesAsync(token);
            await _audit.LogAsync("PROJECT_ADVANCE_CANCELLED", nameof(ProjectAdvance), advance.Id.ToString(), advance.AdvanceNumber, token);
            return ToAdvanceDto(advance, 0m);
        }, ct);

    // ---------- المحتجزات ----------

    public Task<ProjectRetentionSettlement> ReleaseRetentionAsync(Guid id, ReleaseProjectRetentionDto dto, CancellationToken ct = default)
        => _tx.RunAsync(async token =>
        {
            // قفل صف المشروع قبل قراءة الرصيد: إفراجان متزامنان يتتابعان فلا يُفرج عن المبلغ نفسه مرتين
            await _db.Set<Project>().Where(p => p.Id == id).ExecuteUpdateAsync(s => s.SetProperty(p => p.Version, p => p.Version), token);
            var project = await LoadProjectAsync(id, token);
            if (project.Status is not (ProjectStatuses.Active or ProjectStatuses.Suspended or ProjectStatuses.Closed))
                throw new ConflictException("Retentions are released only for active, suspended or closed projects.");
            var balance = await RetentionBalanceAsync(id, token);
            if (balance <= 0) throw new ConflictException("The project has no retention balance to release.");
            var amount = dto.Amount.HasValue ? Round(dto.Amount.Value) : balance;
            if (amount <= 0 || amount > balance + 0.005m)
                throw new ValidationFailedException($"The release amount must be positive and at most the retention balance ({balance:0.00}).");
            amount = Math.Min(amount, balance);

            var settings = await EnsureDefaultSettingsAsync(project, token);
            var accounts = await EnsureProjectAccountsAsync(project, token);
            var retention = await AccountRefAsync(accounts.Retention, token);
            var customer = await AccountRefAsync(settings.CustomerAccountId ?? accounts.Customer
                ?? throw new ValidationFailedException("The project customer has no receivable account."), token);
            var day = (dto.Date ?? SaudiTime.Today).Date;
            var note = $"الإفراج عن محتجزات مشروع {project.Name} ({project.ProjectNumber})";

            var row = new ProjectRetentionSettlement { ProjectId = id, Amount = amount, SettlementDate = day, Kind = RetentionRelease, Notes = Clean(dto.Notes) };
            _db.Add(row);
            // المحتجز يعود ذمة على العميل (بلا فاتورة: ضريبته في فواتير المستخلصات)
            var posted = await _posting.PostAsync(new GenericPostingRequest
            {
                Date = day, Description = note, SourceType = "project_retention_release", SourceId = row.Id, SourceNumber = project.ProjectNumber,
                Lines = new List<PostingLine>
                {
                    new(customer, amount, 0, note),
                    new(retention, 0, amount, note, project.CostCenterId),
                },
            }, token);
            row.JournalEntryId = posted.JournalEntryId; row.ReferenceNumber = posted.EntryNumber;
            project.Version = Guid.NewGuid();
            await _db.SaveChangesAsync(token);
            await _audit.LogAsync("PROJECT_RETENTION_RELEASED", nameof(ProjectRetentionSettlement), row.Id.ToString(),
                $"{project.ProjectNumber}: {amount:0.00} ({posted.EntryNumber})", token);
            return row;
        }, ct);

    // ---------- مساعدات ----------

    /// <summary>طلب فاتورة بيع نظامية (رقم تلقائي، مرحّلة، آجلة) على عميل المشروع ومركز تكلفته، بلا حد ائتماني (يحكمها المشروع).</summary>
    private async Task<CreateInvoiceDto> ProjectInvoiceRequestAsync(Project project, string title, DateTime day,
        string referenceType, Guid referenceId, string referenceNumber, CancellationToken ct)
    {
        var customer = await _db.Set<Customer>().AsNoTracking().FirstOrDefaultAsync(c => c.Id == project.CustomerId, ct)
            ?? throw new ValidationFailedException("The project customer is unavailable.");
        var request = new CreateInvoiceDto
        {
            SystemGenerated = true, SkipCreditLimit = true,
            Kind = InvoiceKind.Sales, InvoiceType = TradeHelper.InvoiceTypeFor(customer.VatNumber), IssueDate = day,
            PartyId = customer.Id, PartyName = customer.NameAr, PartyVatNumber = customer.VatNumber, PartyPhone = customer.Phone, PartyEmail = customer.Email,
            PaymentMethod = PaymentMethod.Credit, Status = "posted", Notes = title,
            ReferenceType = referenceType, ReferenceId = referenceId, ReferenceNumber = referenceNumber,
            CostCenterId = project.CostCenterId, CostCenterFromSource = true,
        };
        // المنشأة المرتبطة بالهيئة: الفاتورة تُرسل بعد اكتمال الفوترة؛ غير المرتبطة تبقى على إعدادها
        if (await ZatcaLinkedAsync(ct)) request.SendToZatca = true;
        return request;
    }

    private async Task<bool> ZatcaLinkedAsync(CancellationToken ct)
        => await _db.Set<Tenant>().AsNoTracking().Select(t => t.ZatcaConfig.IsEnabled).FirstOrDefaultAsync(ct)
            && await _db.Set<ZatcaUnit>().AsNoTracking().AnyAsync(u => u.IsActive, ct);

    /// <summary>بعد اكتمال المعاملة فقط (داخل معاملة أوسع تُترك لنهايتها).</summary>
    private async Task SubmitToZatcaAsync(Guid? invoiceId, CancellationToken ct)
    {
        if (invoiceId is Guid invoice && _db.Database.CurrentTransaction == null) await _sales.SubmitToZatcaIfRequestedAsync(invoice, ct);
    }

    private async Task<AccountRef> AccountRefAsync(Guid accountId, CancellationToken ct)
    {
        var code = await _db.Set<Account>().AsNoTracking().Where(a => a.Id == accountId && a.IsActive && !a.IsGroup).Select(a => a.Code).FirstOrDefaultAsync(ct);
        return string.IsNullOrWhiteSpace(code) ? throw new ValidationFailedException("A project posting account is missing or inactive.") : new AccountRef(code, accountId);
    }

    /// <summary>الفواتير بعملة المنشأة: مشروع بعملة أخرى لا يُفوتر حتى يُدعم سعر الصرف فيه.</summary>
    private async Task RequireBaseCurrencyAsync(Project project, CancellationToken ct)
    {
        var baseCurrency = await _db.Set<Tenant>().AsNoTracking().Select(t => t.Currency).FirstAsync(ct);
        if (!string.Equals(project.CurrencyCode, baseCurrency, StringComparison.OrdinalIgnoreCase))
            throw new ValidationFailedException($"Projects in {project.CurrencyCode} cannot be invoiced yet; invoices are issued in {baseCurrency}.");
    }

    private static void RequireProjectActive(Project project)
    {
        if (project.Status != ProjectStatuses.Active) throw new ConflictException("Invoices are issued only for active projects.");
    }

    private static VatCategory? ToVatCategory(string category) => category switch
    {
        "standard" => VatCategory.Standard, "zero_rated" => VatCategory.ZeroRated, "exempt" => VatCategory.Exempt,
        "out_of_scope" => VatCategory.OutOfScope, _ => null,
    };

    private static string VatCategoryName(string category) => category switch
    {
        "standard" => "خاضع", "zero_rated" => "نسبة صفر", "exempt" => "معفى", "out_of_scope" => "خارج النطاق", _ => category,
    };
}
