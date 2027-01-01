using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace CartIQ.Domain.Utils;

public static class StringUtils
{
    public static string Normalize(string input)
    {
        if (string.IsNullOrWhiteSpace(input))
            return string.Empty;

        input = RemoveQuantities(input);
        input = TransliterateGermanCharacters(input);
        input = RemoveDiacritics(input);
        input = NormalizeWhitespace(input);

        return input.ToLowerInvariant();
    }

    private static string RemoveQuantities(string input)
    {
        // Examples: 600g, 1.5kg, 200L, 500 ml, 2x500g
        return Regex.Replace(
            input,
            @"\b\d+\s*[x×]\s*\d+(?:[.,]\d+)?\s*(?:kg|g|mg|l|ml|cl|dl|oz|lb|lbs|stk|stück|stueck)\b|\b\d+(?:[.,]\d+)?\s*(?:kg|g|mg|l|ml|cl|dl|oz|lb|lbs|stk|stück|stueck)\b",
            " ",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    }

    private static string TransliterateGermanCharacters(string input)
    {
        return input
            .Replace("ä", "ae")
            .Replace("ö", "oe")
            .Replace("ü", "ue")
            .Replace("Ä", "Ae")
            .Replace("Ö", "Oe")
            .Replace("Ü", "Ue")
            .Replace("ß", "ss")
            .Replace("ẞ", "SS");
    }

    private static string RemoveDiacritics(string input)
    {
        var normalized = input.Normalize(NormalizationForm.FormD);
        var result = new StringBuilder(normalized.Length);

        foreach (var c in normalized)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) !=
                UnicodeCategory.NonSpacingMark)
            {
                result.Append(c);
            }
        }

        return result.ToString().Normalize(NormalizationForm.FormC);
    }

    private static string NormalizeWhitespace(string input)
    {
        return Regex.Replace(input, @"\s+", " ").Trim();
    }
}