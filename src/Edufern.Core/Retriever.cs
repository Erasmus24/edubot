using System.Text.RegularExpressions;

namespace Edufern.Core;

public static class Retriever
{
    private static readonly HashSet<string> Stop = [.. ("a an and are as at be been but by can could did do does for from had has have he her hers him his how i in is it its " +
        "me my of on or our she so story chapter book page that the their them then there these they this those to was we were what when where which " +
        "who why will with would you your about tell explain happen happened please mean").Split(' ')];

    private static string Stem(string w) =>
        w.Length > 5 && w.EndsWith("ing") ? w[..^3] :
        w.Length > 4 && w.EndsWith("ed") ? w[..^2] :
        w.Length > 3 && w.EndsWith('s') && !w.EndsWith("ss") ? w[..^1] : w;

    private static List<string> Tokens(string text) =>
        Regex.Matches(Regex.Replace(text.ToLowerInvariant(), @"['’]s\b", ""), @"[\p{L}\p{N}]+")
            .Select(m => m.Value).Where(w => !Stop.Contains(w)).Select(Stem).ToList();

    // BM25 ranking with a small boost for the chapter on screen.
    public static IReadOnlyList<Passage> Search(Book book, string question, int chapter, int limit = 3)
    {
        var terms = Tokens(question).Distinct().ToList();
        if (terms.Count == 0)
        {
            // "What is this chapter about?" has no keywords, so use the current chapter.
            return Regex.IsMatch(question, @"\b(chapter|story|page|this|summar)", RegexOptions.IgnoreCase)
                ? book.Passages.Where(p => p.Chapter == chapter).Take(limit).ToList() : [];
        }

        var docs = book.Passages.Select(p => Tokens(p.ChapterTitle + " " + p.Text)).ToList();
        if (docs.Count == 0) return [];
        var average = docs.Average(d => d.Count);

        return docs.Select((doc, i) =>
            {
                double score = 0;
                foreach (var term in terms)
                {
                    var tf = doc.Count(w => w == term);
                    if (tf == 0) continue;
                    var df = docs.Count(d => d.Contains(term));
                    var idf = Math.Log(1 + (docs.Count - df + 0.5) / (df + 0.5));
                    score += idf * (tf * 2.2) / (tf + 1.2 * (0.25 + 0.75 * doc.Count / average));
                }
                if (book.Passages[i].Chapter == chapter) score *= 1.25;
                return (Passage: book.Passages[i], Score: score);
            })
            .Where(r => r.Score > 0).OrderByDescending(r => r.Score).Take(limit).Select(r => r.Passage).ToList();
    }
}
