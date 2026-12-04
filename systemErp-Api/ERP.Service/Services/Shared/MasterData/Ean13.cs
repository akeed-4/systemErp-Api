namespace ERP.Service.Services.Shared;

/// <summary>رمز EAN-13: 13 رقماً آخرها رقم تحقق (مجموع الأرقام بأوزان 1 و3 بالتناوب).</summary>
public static class Ean13
{
    /// <summary>رقم التحقق لأول 12 رقماً.</summary>
    public static int CheckDigit(string twelveDigits)
    {
        var sum = 0;
        for (var i = 0; i < 12; i++) sum += (twelveDigits[i] - '0') * (i % 2 == 0 ? 1 : 3);
        return (10 - sum % 10) % 10;
    }

    public static bool IsValid(string? code)
        => code is { Length: 13 } && code.All(char.IsAsciiDigit) && CheckDigit(code) == code[12] - '0';
}
