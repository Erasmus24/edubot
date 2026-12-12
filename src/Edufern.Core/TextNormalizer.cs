using System.Text.RegularExpressions;

namespace Edufern.Core;

public static class TextNormalizer
{
    private static readonly Regex RepeatedLetters = new(@"(\p{L})\1+", RegexOptions.Compiled);
    private static readonly Regex Separators = new(@"[^\p{L}\p{N}]+", RegexOptions.Compiled);
    private static readonly Regex Spaces = new(@"\s+", RegexOptions.Compiled);

    public static string Normalize(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return "";

        var normalized = text.ToLowerInvariant().Replace('’', '\'');
        normalized = Regex.Replace(normalized, @"'s\b", "");
        normalized = RepeatedLetters.Replace(normalized, "$1");
        normalized = Separators.Replace(normalized, " ");
        normalized = Spaces.Replace(normalized, " ").Trim();
        normalized = Regex.Replace(normalized, @"\bwhats\b", "what");
        normalized = Regex.Replace(normalized, @"\bwat\b", "what");
        normalized = Regex.Replace(normalized, @"\bu\b", "you");
        normalized = Regex.Replace(normalized, @"\bur\b", "your");
        normalized = Regex.Replace(normalized, @"\br\b", "are");
        normalized = Regex.Replace(normalized, @"\b2\b", "to");
        return normalized;
    }
}
