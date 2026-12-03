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
