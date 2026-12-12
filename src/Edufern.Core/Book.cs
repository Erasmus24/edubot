using System.Text.RegularExpressions;

namespace Edufern.Core;

public record Chapter(string Title, string Text);
public record Passage(int Chapter, string ChapterTitle, string Text);

public record Book(string Title, IReadOnlyList<Chapter> Chapters, IReadOnlyList<Passage> Passages)
{
    private const int MaxWords = 60;

    // Chapters start with a line like "# Title". Passages are built from whole sentences.
    public static Book Parse(string title, string text)
    {
        var chapters = new List<Chapter>();
        var name = "Start";
        var body = new List<string>();
        void Close()
        {
            var joined = string.Join('\n', body).Trim();
            if (joined.Length > 0) chapters.Add(new Chapter(name, joined));
            body.Clear();
        }

        foreach (var line in text.Replace("\r", "").Split('\n'))
        {
            var heading = Regex.Match(line, @"^#{1,3}\s+(.*)");
            if (heading.Success) { Close(); name = heading.Groups[1].Value.Trim(); }
            else body.Add(line);
        }
        Close();

        var passages = new List<Passage>();
        for (var c = 0; c < chapters.Count; c++)
        {
            var chunk = new List<string[]>();
            var fresh = false;
            void Push() => passages.Add(new Passage(c, chapters[c].Title,
                string.Join(' ', chunk.SelectMany(w => w))));

            foreach (var words in Sentences(chapters[c].Text))
            {
                if (fresh && chunk.Sum(w => w.Length) + words.Length > MaxWords)
                {
                    Push();
                    var last = chunk[^1];
                    chunk.Clear();
                    if (last.Length <= 15 && last.Length + words.Length <= MaxWords)
                        chunk.Add(last); // Keep a small overlap without exceeding the passage limit.
                }
                chunk.Add(words);
                fresh = true;
            }
            if (fresh) Push();
        }
        return new Book(title, chapters, passages);
    }

    // Very long text without punctuation is cut so it cannot overflow the model.
    private static IEnumerable<string[]> Sentences(string text) =>
        Regex.Split(text, @"(?<=[.!?][""'”’]?)\s+")
            .SelectMany(s => s.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Chunk(MaxWords));
}
