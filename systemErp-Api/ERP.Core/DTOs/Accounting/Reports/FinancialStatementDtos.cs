namespace ERP.Core.DTOs.Accounting;

/// <summary>سطر قائمة مالية: حساب بمبلغه في الفترة ومبلغه في فترة المقارنة (إن طُلبت).</summary>
public class StatementLineDto
{
    public string AccountCode { get; set; } = string.Empty;
    public string NameAr { get; set; } = string.Empty;
    public string NameEn { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public decimal Comparative { get; set; }
}

/// <summary>قسم من قائمة: سطوره ومجموعه للفترة ولفترة المقارنة.</summary>
public class StatementSectionDto
{
    public List<StatementLineDto> Lines { get; set; } = new();
    public decimal Total { get; set; }
    public decimal Comparative { get; set; }
}

/// <summary>قائمة الدخل لفترة، من سطور القيود المرحّلة (دون قيود إقفال السنة)، مع فترة مقارنة اختيارية.</summary>
public class IncomeStatementDto
{
    public DateTime From { get; set; }
    public DateTime To { get; set; }
    public DateTime? CompareFrom { get; set; }
    public DateTime? CompareTo { get; set; }
    /// <summary>مرشّح مركز التكلفة (يشمل فروعه)؛ فارغ = المنشأة كلها.</summary>
    public Guid? CostCenterId { get; set; }
    /// <summary>الموقع الذي أُعدّت له قائمة الدخل؛ فارغ = كل المواقع.</summary>
    public Guid? WarehouseId { get; set; }
    public StatementSectionDto Revenue { get; set; } = new();
    public StatementSectionDto CostOfSales { get; set; } = new();
    public StatementSectionDto GrossProfit { get; set; } = new();
    public StatementSectionDto OperatingExpenses { get; set; } = new();
    public StatementSectionDto NetProfit { get; set; } = new();
}

/// <summary>قائمة المركز المالي في تاريخ، مع تاريخ مقارنة اختياري: الأصول = الخصوم + حقوق الملكية + نتيجة غير مقفلة.</summary>
public class FinancialPositionDto
{
    public DateTime AsOf { get; set; }
    public DateTime? CompareAsOf { get; set; }
    /// <summary>الموقع الذي نُسبت إليه الأرصدة؛ null = المنشأة كاملة.</summary>
    public Guid? WarehouseId { get; set; }
    public StatementSectionDto CurrentAssets { get; set; } = new();
    public StatementSectionDto NonCurrentAssets { get; set; } = new();
    public StatementSectionDto TotalAssets { get; set; } = new();
    public StatementSectionDto Liabilities { get; set; } = new();
    public StatementSectionDto Equity { get; set; } = new();
    /// <summary>صافي الإيرادات ناقص المصروفات التي لم تُقفل بعد في الأرباح المبقاة.</summary>
    public StatementSectionDto UnclosedProfit { get; set; } = new();
    public StatementSectionDto TotalLiabilitiesAndEquity { get; set; } = new();
    public bool IsBalanced { get; set; }
    /// <summary>تنبيهات تمس صحة القائمة (مثل قيود جرد دوري قديمة لم تُعالج فأظهرت المخزون أقل من حقيقته).</summary>
    public List<string> Warnings { get; set; } = new();

    /// <summary>الالتزامات المتداولة وغير المتداولة (بالتصنيف المستقل للحساب)؛ مجموعهما = <see cref="Liabilities"/>.</summary>
    public StatementSectionDto CurrentLiabilities { get; set; } = new();
    public StatementSectionDto NonCurrentLiabilities { get; set; } = new();
    /// <summary>بداية السنة المالية التي يقع فيها تاريخ القائمة وتاريخ المقارنة (حسب إعداد المنشأة).</summary>
    public DateTime FiscalYearStart { get; set; }
    public DateTime? CompareFiscalYearStart { get; set; }
    /// <summary>
    /// تقسيم <see cref="UnclosedProfit"/>: صافي ربح السنة المالية الحالية حتى التاريخ (صفر بعد قيد إقفالها)،
    /// وأرباح سنوات سابقة لم تُقفل بعد في الأرباح المبقاة. مجموعهما = UnclosedProfit، فلا تُضاف النتيجة مرتين.
    /// </summary>
    public StatementSectionDto CurrentYearProfit { get; set; } = new();
    public StatementSectionDto PriorYearsUnclosedProfit { get; set; } = new();
    /// <summary>المؤشرات من بيانات القائمة نفسها: إجمالي الالتزامات، حقوق الملكية شاملة النتيجة غير المقفلة، رأس المال العامل.</summary>
    public StatementSectionDto TotalLiabilities { get; set; } = new();
    public StatementSectionDto TotalEquity { get; set; } = new();
    public StatementSectionDto WorkingCapital { get; set; } = new();
    /// <summary>القائمة الهرمية: لكل قسم (ca, nca, cl, ncl, eq) شجرة حساباته مسطّحة بترتيب العرض.</summary>
    public List<PositionSectionDto> Sections { get; set; } = new();
}

/// <summary>قسم من الميزانية بشجرة حساباته (مرتبة: الأب قبل أبنائه) ومجموعه.</summary>
public class PositionSectionDto
{
    /// <summary>ca = أصول متداولة، nca = غير متداولة، cl = التزامات متداولة، ncl = غير متداولة، eq = حقوق الملكية.</summary>
    public string Key { get; set; } = string.Empty;
    public List<PositionNodeDto> Nodes { get; set; } = new();
    public decimal Total { get; set; }
    public decimal Comparative { get; set; }
}

/// <summary>
/// حساب في شجرة الميزانية: رصيده بطبيعة القسم (الحساب المقابل كمجمع الإهلاك سالب)، والتجميعي = رصيده المباشر + فروعه.
/// الحساب الأب الذي تمتد فروعه على أكثر من قسم (مثل «الأصول») لا يظهر، وفروعه جذور أقسامها.
/// </summary>
public class PositionNodeDto
{
    public string AccountCode { get; set; } = string.Empty;
    public string NameAr { get; set; } = string.Empty;
    public string NameEn { get; set; } = string.Empty;
    /// <summary>الأب داخل شجرة القسم (فارغ = جذر).</summary>
    public string? ParentCode { get; set; }
    public int Depth { get; set; }
    public bool HasChildren { get; set; }
    public decimal Amount { get; set; }
    public decimal Comparative { get; set; }
    public decimal Difference { get; set; }
    /// <summary>نسبة التغيّر عن المقارنة؛ فارغة إن كان رصيد المقارنة صفراً.</summary>
    public decimal? ChangePercent { get; set; }
}

/// <summary>
/// قائمة التدفقات النقدية (الطريقة المباشرة): كل حركة على النقدية والبنوك تُنسب إلى الحساب المقابل لها في قيدها،
/// وتُصنَّف تشغيلية أو استثمارية (الأصول الثابتة) أو تمويلية (حقوق الملكية والقروض طويلة الأجل).
/// </summary>
public class CashFlowDto
{
    /// <summary>الموقع المختار؛ فارغ = كل المواقع.</summary>
    public Guid? WarehouseId { get; set; }
    public DateTime From { get; set; }
    public DateTime To { get; set; }
    public DateTime? CompareFrom { get; set; }
    public DateTime? CompareTo { get; set; }
    public StatementSectionDto OpeningCash { get; set; } = new();
    public StatementSectionDto Operating { get; set; } = new();
    public StatementSectionDto Investing { get; set; } = new();
    public StatementSectionDto Financing { get; set; } = new();
    public StatementSectionDto NetChange { get; set; } = new();
    public StatementSectionDto ClosingCash { get; set; } = new();
}
