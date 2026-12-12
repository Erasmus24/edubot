using System.Text.RegularExpressions;

namespace Edufern.Core;

public static class Retriever
{
    private static readonly HashSet<string> Stop = [.. ("a an and are as at be been but by can could did do does for from had has have he her hers him his how i in is it its " +
        "me my of on or our she so story chapter summary summarize summarise page that the their them then there these they this those to was we were what when where which " +
        "who why will with would you your about tell explain happen happened please mean mr s").Split(' ')];

    private static string Stem(string word) =>
        word.Length > 5 && word.EndsWith("ing", StringComparison.Ordinal) ? word[..^3] :
        word.Length > 4 && word.EndsWith("ed", StringComparison.Ordinal) ? word[..^2] :
        word.Length > 3 && word.EndsWith('s') && !word.EndsWith("ss", StringComparison.Ordinal) ? word[..^1] : word;

    private static List<string> Tokens(string text) =>
        Regex.Matches(TextNormalizer.Normalize(text), @"[\p{L}\p{N}]+")
            .Select(match => Stem(match.Value))
            .Where(word => !Stop.Contains(word))
            .ToList();

    public static IReadOnlyList<Passage> Search(Book book, string question, int chapter, int limit = 2)
    {
        var normalizedQuestion = TextNormalizer.Normalize(question);
        if (Regex.IsMatch(normalizedQuestion, @"\b(chapter|story|summary|summarize|summarise)\b"))
            return book.Passages.Where(passage => passage.Chapter == chapter).Take(limit).ToList();

        var terms = Tokens(normalizedQuestion).Distinct().ToList();
        if (terms.Count == 0) return [];

        var docs = book.Passages
            .Select(passage => Tokens(passage.ChapterTitle + " " + passage.Text))
            .ToList();
        if (docs.Count == 0 || docs.All(doc => doc.Count == 0)) return [];

        var vocabulary = docs.SelectMany(doc => doc).ToHashSet(StringComparer.Ordinal);
        terms = terms.Select(term => vocabulary.Contains(term) ? term : ClosestBookWord(term, vocabulary))
            .Where(term => term is not null)
            .Select(term => term!)
            .Distinct()
            .ToList();
        if (terms.Count == 0) return [];

        var average = docs.Where(doc => doc.Count > 0).Average(doc => doc.Count);
        var ranked = docs.Select((doc, index) =>
            {
                double score = 0;
                foreach (var term in terms)
                {
                    var frequency = doc.Count(word => word == term);
                    if (frequency == 0) continue;
                    var documentFrequency = docs.Count(candidate => candidate.Contains(term));
                    var inverseFrequency = Math.Log(1 + (docs.Count - documentFrequency + 0.5) / (documentFrequency + 0.5));
                    score += inverseFrequency * (frequency * 2.2) /
                        (frequency + 1.2 * (0.25 + 0.75 * doc.Count / average));
                }

                if (book.Passages[index].Chapter == chapter) score *= 1.25;
                return (Passage: book.Passages[index], Score: score);
            })
            .Where(result => result.Score > 0)
            .OrderByDescending(result => result.Score)
            .Take(limit)
            .Select(result => result.Passage)
            .ToList();

        return ranked;
    }

    private static string? ClosestBookWord(string word, HashSet<string> vocabulary)
    {
        var maxDistance = word.Length switch
        {
            < 4 => 0,
            <= 6 => 1,
            _ => 2
        };
        if (maxDistance == 0) return null;

        string? closest = null;
        var bestDistance = maxDistance + 1;
        foreach (var candidate in vocabulary)
        {
            if (Math.Abs(candidate.Length - word.Length) > maxDistance) continue;
            var distance = EditDistance(word, candidate, maxDistance);
            if (distance < bestDistance)
            {
                closest = candidate;
                bestDistance = distance;
                if (distance == 1) break;
            }
        }

        return closest;
    }

    private static int EditDistance(string left, string right, int limit)
    {
        if (left == right) return 0;
        var previous = Enumerable.Range(0, right.Length + 1).ToArray();
        var current = new int[right.Length + 1];

        for (var i = 1; i <= left.Length; i++)
        {
            current[0] = i;
            for (var j = 1; j <= right.Length; j++)
            {
                current[j] = Math.Min(
                    Math.Min(current[j - 1] + 1, previous[j] + 1),
                    previous[j - 1] + (left[i - 1] == right[j - 1] ? 0 : 1));
            }

            (previous, current) = (current, previous);
        }

        return previous[right.Length];
    }
}
