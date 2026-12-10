using System.Text.RegularExpressions;

namespace GdprDataResidency;

/// <summary>
/// Replaces email addresses and telephone numbers in log text.
/// Names, postal addresses, and government identifiers are left unchanged.
/// </summary>
public static partial class PiiRedactor
{
    public const string EmailToken = "[REDACTED_EMAIL]";
    public const string PhoneToken = "[REDACTED_PHONE]";

    public static string Redact(string? value)
    {
        if (string.IsNullOrEmpty(value))
            return value ?? string.Empty;

        // Email first so a plus-address is not read as a phone number.
        var withoutEmail = Email().Replace(value, EmailToken);
        return Phone().Replace(withoutEmail, ReplacePhone);
    }

    private static string ReplacePhone(Match match)
    {
        var text = match.Value;
        if (CountDigits(text) < 8 || IsoDate().IsMatch(text))
            return text;

        // ponytail: separator-and-length heuristic. Misses numbers written as words
        // and separator-free national numbers. Swap in libphonenumber if a real log
        // corpus shows those misses.
        if (!text.StartsWith('+') && !HasThreeDigitRun(text))
            return text;

        return PhoneToken;
    }

    private static int CountDigits(string text)
    {
        var count = 0;
        foreach (var c in text)
        {
            if (c is >= '0' and <= '9')
                count++;
        }

        return count;
    }

    private static bool HasThreeDigitRun(string text)
    {
        var run = 0;
        foreach (var c in text)
        {
            if (c is >= '0' and <= '9')
            {
                if (++run >= 3)
                    return true;
            }
            else
            {
                run = 0;
            }
        }

        return false;
    }

    [GeneratedRegex(
        @"[A-Za-z0-9._%+\-]+@[A-Za-z0-9.\-]+\.[A-Za-z]{2,}",
        RegexOptions.CultureInvariant)]
    private static partial Regex Email();

    [GeneratedRegex(
        @"(?<![\w])(?:\+\d{8,15}(?!\d)|\+\d{1,3}(?:[\s.\-]\(?\d{1,4}\)?){2,6}|\(?\d{2,4}\)?(?:[\s.\-]\d{2,4}){2,4})",
        RegexOptions.CultureInvariant)]
    private static partial Regex Phone();

    [GeneratedRegex(@"^\d{4}-\d{2}-\d{2}$", RegexOptions.CultureInvariant)]
    private static partial Regex IsoDate();
}
