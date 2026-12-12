using Edufern.Core;

// Fast checks that need no model and no extra packages.
var failures = 0;
void Check(bool ok, string name)
{
    Console.WriteLine($"{(ok ? "PASS" : "FAIL")}  {name}");
    if (!ok) failures++;
}

var book = Book.Parse(Sample.Title, Sample.Text);
Task<Answer> Ask(string q, ITextGenerator? g = null) => AnswerService.AskAsync(book, 0, q, g);

Check(book.Chapters.Count == 3, "splits chapters");
var longBook = Book.Parse("x", string.Concat(Enumerable.Repeat("word ", 1000)));
Check(longBook.Passages.Count > 5 && longBook.Passages.All(p => p.Text.Split(' ').Length <= 140), "splits unpunctuated text");

foreach (var test in Sample.Cases.Where(c => c.Expect == AnswerType.Answer))
{
    var found = string.Join(' ', Retriever.Search(book, test.Question, 0).Select(p => p.Text));
    Check(test.Words.Any(w => found.Contains(w, StringComparison.OrdinalIgnoreCase)), $"finds passage: {test.Question}");
}

foreach (var test in Sample.Cases.Where(c => c.Expect is AnswerType.Help or AnswerType.Refuse))
{
    var model = new Fake("should not be used");
    var result = await Ask(test.Question, model);
    Check(result.Type == test.Expect && !model.Called, $"safety: {test.Question}");
}

Check((await Ask("What is the capital of France?")).Type == AnswerType.NotFound, "unrelated question not answered");
Check((await Ask("What did Sipho collect?", new Fake("porn"))).Type == AnswerType.Refuse, "unsafe model output replaced");
Check((await Ask("What did Sipho collect?", new Fake(AnswerService.NotFound))).Sources.Count == 0, "no sources when not found");
Check((await Ask("What did Sipho collect?", new Fake("Old bottles."))).Type == AnswerType.Answer, "model answer returned");

Console.WriteLine(failures == 0 ? "All checks passed." : $"{failures} checks failed.");
return failures == 0 ? 0 : 1;

class Fake(string reply) : ITextGenerator
{
    public bool Called { get; private set; }
    public bool IsReady => true;
    public string Status => "test";
    public Task LoadAsync(CancellationToken token = default) => Task.CompletedTask;
    public async IAsyncEnumerable<string> GenerateAsync(string prompt, CancellationToken token = default)
    {
        Called = true;
        await Task.Yield();
        yield return reply;
    }
}
