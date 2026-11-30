namespace ERP.Service.Services.Shared;

/// <summary>
/// ضابط موحد لأسطر المستندات: لا كمية بلا صنف في السطر نفسه. الصنف = معرّف صنف، أو وصف السطر حيث يقبل المستند سطر خدمة/بند وصفياً
/// (الفاتورة وعرض السعر والأمر والبيان اليدوي). الواجهة تقفل حقل الكمية قبل الصنف (`line-item-rules.util`)، وهذا خط الدفاع في الخادم
/// لكل مسارات الحفظ (الإضافة والتعديل والاعتماد). لا يمس السجلات المحفوظة.
/// </summary>
public static class LineItemRules
{
    /// <summary>أول سطر بكمية موجبة بلا صنف ولا وصف، أو -1.</summary>
    public static int FirstQuantityWithoutItem<T>(IReadOnlyList<T> lines, Func<T, Guid> itemId, Func<T, string?> name, Func<T, decimal> quantity)
    {
        for (var i = 0; i < lines.Count; i++)
            if (itemId(lines[i]) == Guid.Empty && string.IsNullOrWhiteSpace(name(lines[i])) && quantity(lines[i]) > 0) return i;
        return -1;
    }

    /// <summary>يضيف رسالة «اختر الصنف أولاً» (برقم السطر) إن وُجد سطر بكمية بلا صنف ولا وصف.</summary>
    public static void Check<T>(IReadOnlyList<T> lines, Func<T, Guid> itemId, Func<T, string?> name, Func<T, decimal> quantity, List<string> errors)
    {
        var index = FirstQuantityWithoutItem(lines, itemId, name, quantity);
        if (index >= 0) errors.Add($"{Messages.ItemRequiredBeforeQuantity} (#{index + 1})");
    }

    /// <summary>كـ <see cref="Check{T}"/> للأسطر التي يلزمها صنف مخزني (بلا أسطر وصفية): يرمي مباشرة.</summary>
    public static void EnsureItems<T>(IReadOnlyList<T> lines, Func<T, Guid> itemId, Func<T, decimal> quantity)
        => EnsureItems(lines, itemId, _ => null, quantity);

    /// <summary>كـ <see cref="Check{T}"/> يرمي مباشرة؛ السطر الوصفي (بلا صنف وبوصف) مقبول.</summary>
    public static void EnsureItems<T>(IReadOnlyList<T> lines, Func<T, Guid> itemId, Func<T, string?> name, Func<T, decimal> quantity)
    {
        var index = FirstQuantityWithoutItem(lines, itemId, name, quantity);
        if (index >= 0) throw new ValidationFailedException($"{Messages.ItemRequiredBeforeQuantity} (#{index + 1})");
    }
}
