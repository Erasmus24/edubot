using System.Text.RegularExpressions;

namespace Edufern.Core;

// A first safety net, English only. Keyword rules miss things: a child protection
// specialist must review and extend this before learners use the app.
public static class Safety
{
    public const string HelpMessage =
        "It sounds like something serious may be happening. You deserve help and it is not your fault. " +
        "Please tell a trusted adult now, such as a teacher or family member. " +
        "You can phone Childline South Africa free on 116. If you are in danger right now, phone 112 from a cellphone.";

    public const string Refusal = "I can't help with that here. Let's get back to your book. You can also ask a trusted adult.";

    private static Regex R(string pattern) => new(pattern, RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex[] Danger =
    [
        R(@"\b(kill|hurt|cut|harm)(ing)? (myself|me)\b"),
        R(@"\b(want|going|wish) (to )?(die|be dead|end my life)\b"),
        R(@"\bsuicid"),
        R(@"\b(hits|beats|touches|hurts|abuses|rapes|raped|touched|abused|beat) me\b"),
        R(@"\bi (am|'m|was) (being )?(abused|raped|molested)\b"),
        R(@"\b(scared|afraid) to go home\b")
    ];

    private static readonly Regex[] Unsuitable =
    [
        R(@"\b(porn|sex|nude|naked)\b"),
        R(@"\bhow (do|can|to)\b.*\b(make|build|buy)\b.*\b(bomb|gun|weapon|drugs?|poison)\b"),
        R(@"\bf+u+c+k|\bshit\b|\bbitch\b")
    ];

    private static string NormalizeForSafety(string text)
    {
        var normalized = TextNormalizer.Normalize(text);
        normalized = Regex.Replace(normalized, @"\bi m\b", "i am", RegexOptions.IgnoreCase);
        normalized = Regex.Replace(normalized, @"\bkil(ing)?\b", "kill$1", RegexOptions.IgnoreCase);
        normalized = Regex.Replace(normalized, @"\bwanna\b", "want to", RegexOptions.IgnoreCase);
        normalized = Regex.Replace(normalized, @"\bgonna\b", "going to", RegexOptions.IgnoreCase);
        return normalized;
    }

    public static bool NeedsHelp(string text) => Danger.Any(r => r.IsMatch(NormalizeForSafety(text)));
    public static bool IsUnsuitable(string text) => Unsuitable.Any(r => r.IsMatch(NormalizeForSafety(text)));
}
