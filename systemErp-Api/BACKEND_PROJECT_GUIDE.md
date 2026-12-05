# خريطة مشروع الخادم

دليل بدء مختصر؛ الكود والاختبارات هما المرجع. ابحث في الدليل الموسع عن المجال فقط ولا تقرأه كاملاً.

## المعمارية

```text
ERP.Api → ERP.Core (contracts/DTOs/models) → ERP.Service → ErpDbContext
```

- Controllers: `ERP.Api/Controllers/`.
- الكيانات والعقود وDTOs: `ERP.Core/`.
- قواعد العمل والخدمات: `ERP.Service/Services/`.
- قاعدة البيانات والهجرات: `ERP.Service/Data/`.
- الاختبارات: `tests/ERP.Tests/`.
- تفاصيل المجال الموسعة: `BACKEND_PROJECT_GUIDE_DETAILS.md`.

## قواعد التغيير

1. اتبع endpoint إلى Controller ثم عقد الخدمة وتنفيذها وDTO والكيان؛ لا تستنتج السلوك من اسم المسار.
2. فرض الصلاحية والتحقق وقواعد الحالة في الخادم، مع نطاق المنشأة في الاستعلامات.
3. العمليات المالية والمخزنية تُحسب وتُرحّل في الخادم داخل معاملة؛ لا تعدّل قيداً مرحّلاً مباشرة.
4. غيّر نموذج البيانات بهجرة EF Core قابلة للعكس. لا تنشئ هجرة لتغيير لا يمس التخزين.
5. أضف اختباراً مركزاً للقواعد الجديدة، واستخدم اختبارات المجال الموجودة قبل تشغيل المجموعة الأوسع.

## الموارد البشرية

- الخدمات والكيانات في `ERP.Service/Services/Accounting/Payroll/` و`ERP.Core/Models/Accounting/Payroll/`.
- Controllers وDTOs في `ERP.Api/Controllers/Accounting/Payroll/` و`ERP.Core/DTOs/Accounting/Payroll/`.
- الموجود: ملفات الموظفين والأقسام والوثائق والمعاملات الوظيفية والعهد وتعيين المركبات وتنبيهات انتهائها؛ وسجل تعويض مؤرخ للرواتب والبدلات والخصومات المتكررة ونسب التأمينات، تستخدمه معاينة الرواتب والحضور ونهاية الخدمة؛ وسياسة HR مؤرخة لساعات العمل وعلاوة الإضافي؛ ومسودات صرف مرتبطة بمسير الموظف تُرحّل على الرواتب المستحقة وتدعم الدفعات الجزئية والعكس وتخضع لسياسات مركز الاعتماد؛ وتقارير موظفين وحضور ورواتب وإجازات في `HrReportsController`؛ والإجازات والسلف ومسيرات الرواتب ونهاية الخدمة وبوابة الموظف.
- الاختبارات في `tests/ERP.Tests/Accounting/Hr*Tests.cs` و`PayrollTests.cs`.

الواجهة المجاورة في `D:\SystemErp`، ودليلها `D:\SystemErp\FRONTEND_PROJECT_GUIDE.md`.

## التخزين والأرشفة

- المرفقات المشتركة (`DocumentAttachmentService`) تحجز من حصة المنشأة ذرّياً (`IStorageQuotaService`) ثم ترفع لمزود المنشأة (`IStorageProviderRegistry`) وتفهرس الملف في `StoredFile` بالدليل؛ الحذف مؤقت (`DeletedAt`) ويطهّره `StorageMaintenanceWorker` بعد فترة الاحتفاظ.
- المزودون (`StorageProvider`): `db` القديم، محلي، أو S3 موحّد (R2/S3/B2/خادم مستقل) في `ERP.Service/Storage/StorageDrivers.cs`؛ المفاتيح مشفرة بـ DataProtection.
- إدارة المنصة: `api/v1/platform/storage` (`StorageAdminService`). مرفقات الإجازات والعقود والمستخلصات والتقارير اليومية القديمة تبقى في جداولها مع فرض الحصة عند الرفع.

## السندات المركبة

- `Voucher.IsCompound` + `VoucherLine` (حساب، فاتورة اختيارية، بيان، مبلغ، ضريبة، مركز تكلفة) — ترحيل `20261203100000_CompoundVouchers`.
- `VoucherService.PrepareCompoundAsync` يتحقق من البنود (حساب تفصيلي، فاتورة مرحّلة للطرف نفسه بلا تجاوز المتبقي، لا ضريبة على بنود الأطراف) ويشتق المبلغ والتخصيصات منها؛ الترحيل في `AccountingPostingService.PostCompoundVoucherAsync` (الخزينة مقابل كل بند + ضريبة المخرجات/المدخلات) بقيد متوازن.
- السند المركب لا يتحول إلى بسيط (`VoucherCompoundTypeLocked`)، ولا إيداع مركب. البنود بلا فاتورة على حساب طرف تظهر دفعة مقدمة في أعمار الديون.
- صلاحيات الشاشات المستقلة: `receipt-vouchers`، `payment-vouchers`، `compound-receipt-vouchers`، `compound-payment-vouchers` (ترث `vouchers`)، و`journal-entries` (ترث `accounts`)؛ `VouchersController` يفرض صلاحية النوع على الإنشاء والتعديل والحذف.
- الاختبارات: `tests/ERP.Tests/Accounting/CompoundVoucherTests.cs`.

## سياسة تسليم المبيعات واستلام المشتريات

- `AccountingSettings.SalesDeliveryManagementEnabled` / `PurchaseReceiptManagementEnabled` لكل منشأة؛ القراءة لكل مستخدم `GET accounting-settings/delivery-options`.
- الفرض في `DeliveryPolicy` (Contracts): `TradeInvoiceEngine.ApplyDeliveryPolicyAsync` يرفض «غير مسلّمة/غير مستلمة» الجديدة (المحفوظة بها تبقى) ولا يؤجّل التسليم بالتوصيل والسياسة معطّلة؛ و`DeliveryNoteService` يرفض إنشاء/تعديل/حذف البيان أو السند من فاتورة.
- التعطيل يُرفض ما بقيت فواتير بكمية متبقية أو بيانات من فواتير لم يُؤكَّد توصيلها (`DeliveryPolicy.PendingCountAsync`). لا يمس القيود ولا حركات المخزون؛ دورة الاتفاقيات والبيانات المستقلة خارجها.
- صلاحية إنشاء بيان التسليم من فاتورة: `sales-invoice-delivery-notes` (ترث `sales`)؛ سند الاستلام من فاتورة بـ `purchase-receipt-tracking`.

## ضوابط تدقيق 2026-12-05 (المرحلة الأولى)

- منع تكرار الإنشاء (AUD-04): `ClientRequestId` في `CreateInvoiceDto` و`CreateReturnInvoiceRequestDto` و`CreateVoucherDto` و`CreateJournalEntryDto`. `IdempotencyClaims.ClaimAsync` أول معاملة الإنشاء يحجزه في `IdempotencyRecord` (فريد `TenantId+Scope+Key`)؛ المعرّف المكتمل يُرجع المستند الأول، والمتزامن يُرفض `DuplicateRequestInProgress`. إنشاء جديد بمسار عام: احجز ثم `Complete`/`CompleteAsync` بمعرّف المستند داخل المعاملة نفسها.
- الرصيد السالب للخزينة (AUD-05): `AccountingSettings.NegativeTreasuryPolicy` (`allow` / `prohibit_cash_boxes` الافتراضي / `prohibit_all`). يفرضه `AccountingPostingService.EnsureTreasuryPolicyAsync` في كل ترحيل واستبدال قيد: يُرفض ما ينزل بحساب مشمول تحت الصفر أو يزيد سالبه؛ العكس والإقفال والافتتاحي مستثناة. الصندوق: تحت مجموعة الصناديق وليس تحت البنوك ولا مرتبطاً ببطاقة بنك (`TreasuryAccounts.Snapshot.IsCashBox`). الهجرة تُبقي «allow» لمن في صناديقه سالب الآن.
- تعديل فاتورة مرحّلة (AUD-08): `UnpostForEditAsync` يرفض التعديل المالي لفاتورة بيع/شراء عليها مرتجع مرحّل (`PostedInvoiceEditHasReturns`) أو سند موزّع (`PostedInvoiceEditHasPayments`). تعديل بيانات المشتريات غير المالية لا يمر به فيبقى مسموحاً.
- البيع بالسالب (AUD-01) صلاحية مقصودة بقرار الإدارة؛ لا تُغيَّر.

## الجلسة الواحدة وعناوين البيئة

- الـ JWT يحمل `sid`، وكل دخول (`AuthService`: الدخول، تسجيل المنشأة، قبول الدعوة) يكتب `User.ActiveSessionId` في تحديث واحد ذري. سياسة الجلسة الواحدة مفعّلة افتراضياً، ويمكن ضبط افتراض المنصة والسماح بتجاوز المنشأة عبر `PlatformSetting Security.*`؛ عند تفعيلها يرفض `SessionValidationMiddleware` (بعد `TenantMiddleware`) بـ 401 و`Errors=["SESSION_REPLACED"]` الرمز غير المطابق. السياسة الفعلية من `ISessionPolicyService` محفوظة في الذاكرة دقيقة وتُسقط عند تغييرها. `POST auth/logout` ينهي جلسة الجهاز إن كانت النشطة. لا Refresh Tokens.
- `PublicApiUrl` (Webhook الدفع وواتساب) و`FrontendUrl` (نتيجة الدفع وبوابة الموظف) وCORS لكل بيئة: الإنتاج في `appsettings.json` والمحلي في `appsettings.Development.json`.

## تصحيح فواتير المشتريات المرحّلة

- `PurchaseInvoiceCorrection` + `PurchaseInvoiceCorrectionLine` (ترحيل `20261207090000_PurchaseInvoiceCorrections`): أنواع `PriceAdjustment` (سعر/خصم/ضريبة بإشعار المورد)، `CostCenterReclass` (قيد إعادة تصنيف بتاريخ التصحيح)، `SupplementaryQuantity` (فاتورة مشتريات تكميلية مرتبطة). الحالات Draft → Posted → Cancelled؛ مسودة واحدة مفتوحة لكل فاتورة (فهرس فريد مُرشَّح).
- الخدمة `PurchaseInvoiceCorrectionService` و`api/v1/purchase-invoice-corrections` (شاشة `purchase-invoice-corrections` ترث `purchases`، وسياسة اعتماد `purchase_invoice_correction`). التصحيح بتاريخه في فترة مفتوحة، على الكمية الصافية بعد المرتجعات، ولا يمس قيد الفاتورة ولا حركتها؛ «غير المستلمة» مستثناة، والفاتورة بلا حساب مورد تُسوّى على خزينة/بنك.
- فرق التكلفة عبر `InventoryCostAdjustment.ApplyAsync` (المشترك مع التكاليف الإضافية): المخزون بتغيّر قيمته الفعلي والباقي تكلفة مبيعات أو فرق سعر حسب طريقة التكلفة. `PurchaseCorrections` مصدر القيم السارية للمرتجع والتصحيح التالي، والمستحق في `InvoiceBalances`.
- `TradeInvoiceEngine.UpdateCoreAsync` لفاتورة مشتريات مرحّلة: البيان ورقم فاتورة المورد يُحفظان دون عكس (`PURCHASE_POSTED_METADATA_EDITED`)؛ وتغيير يمس القيد يُرفض بـ 409 إذا وُجدت تصحيحات أو حركات لاحقة/نقص رصيد (`PostedPurchaseEditBlocked` بالمستهلك والمتاح). الاختبارات: `tests/ERP.Tests/Accounting/PurchaseInvoiceCorrectionTests.cs`.

## العنوان الوطني وتكامل سبل

- عناوين العميل: `CustomerDeliveryLocation` بحقول العنوان الوطني وحالة التحقق (`AddressVerificationStatuses`) ومصدرها (`AddressSources`)؛ الحالة يحسبها الخادم ولا يقبل «spl» من الواجهة. لقطة التوصيل `Delivery*` على `SalesInvoice` و`DeliveryNote` منفصلة عن `Party*` (عنوان المشتري للهيئة)، وتنتقل من الفاتورة للبيان (`DeliverySources.InvoiceDeliveryAsync`).
- سبل مركزي (`Services/Shared/NationalAddress`): المزوّد `SplNationalAddressProvider` بالعمليات الموثقة فقط (verify، fixed، free-text، geocode)؛ المفتاح من `NationalAddress:Spl:ApiKey` (أسرار/بيئة) ولا يُسجَّل الرابط (عميل HTTP بلا سجلات). `NationalAddressEngine` يفرض الإتاحة (تشغيل المنصة + موافقة سبل بمرجعها + تفعيل المنشأة + عدم الإيقاف)، والتخزين المؤقت المشترك، والحد الشهري للمنشأة، وحدود الباقة، والقاطع (`NationalAddressGate`)، ويحتسب الاستهلاك اليومي في القاعدة المشتركة (`NationalAddressUsageDay`). فشل سبل حالة في النتيجة لا استثناء، ولا يمس حفظ الفواتير والتسليم. أرقام عنوان أكّدها سبل مؤخراً (`NationalAddressCache`) تجعل حفظ العنوان أو لقطة الفاتورة «محققاً» بلا طلب جديد.
- البحث بالعنوان المختصر غير منشور رسمياً: `short-address/{code}` يعيد `not_supported` دون اتصال.
