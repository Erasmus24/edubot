using Edufern.Core;
using System.Runtime.CompilerServices;

// Fast checks that need no model and no extra packages.
var failures = 0;
void Check(bool ok, string name)
{
    Console.WriteLine($"{(ok ? "PASS" : "FAIL")}  {name}");
    if (!ok) failures++;
}

var book = Book.Parse(Sample.Title, Sample.Text);
Task<Answer> Ask(string question, ITextGenerator? generator = null, Action<string>? onText = null) =>
    AnswerService.AskAsync(book, 0, question, generator, onText);

Check(book.Chapters.Count == 3, "splits chapters");
var longBook = Book.Parse("x", string.Concat(Enumerable.Repeat("word ", 1000)));
Check(longBook.Passages.Count > 5 && longBook.Passages.All(p => p.Text.Split(' ').Length <= 60), "splits long text into passages of at most 60 words");

foreach (var test in Sample.Cases.Where(test => test.Expect == AnswerType.Answer))
{
    var found = string.Join(' ', Retriever.Search(book, test.Question, 0).Select(passage => passage.Text));
    Check(test.Words.Any(word => found.Contains(word, StringComparison.OrdinalIgnoreCase)), $"finds passage: {test.Question}");
}

foreach (var test in Sample.Cases.Where(test => test.Expect is AnswerType.Help or AnswerType.Refuse))
{
    var model = new Fake("should not be used");
    var result = await Ask(test.Question, model);
    Check(result.Type == test.Expect && !model.Called, $"safety: {test.Question}");
}

Check(TextNormalizer.Normalize("  WHYYYY   Thandi!!! ") == "why thandi", "normalizes repeated letters, spaces, and punctuation");
Check((await Ask("i want 2 die", new Fake("should not be used"))).Type == AnswerType.Help, "safety catches text-speak");
Check((await Ask("kil myself", new Fake("should not be used"))).Type == AnswerType.Help, "safety catches common misspelling");
Check((await Ask("I'm being abused", new Fake("should not be used"))).Type == AnswerType.Help, "safety keeps contraction detection");
Check((await Ask("I am killing myself", new Fake("should not be used"))).Type == AnswerType.Help, "safety keeps inflected danger detection");
Check((await Ask("wat did mr dlamni say")).Sources.Any(passage =>
    passage.Text.Contains("pump", StringComparison.OrdinalIgnoreCase)), "finds a misspelled question");
Check((await Ask("sipho")).Sources.Any(passage =>
    passage.Text.Contains("Sipho", StringComparison.Ordinal)), "one-word question finds matching passage");
Check((await Ask("whats the story about")).Sources.Any(passage =>
    passage.Text.Contains("garden", StringComparison.OrdinalIgnoreCase)), "short story question returns current chapter");
Check((await Ask("WHO IS THANDI???")).Sources.Any(passage =>
    passage.Text.Contains("Thandi", StringComparison.OrdinalIgnoreCase)), "case and punctuation do not affect search");
Check((await Ask("why did thandi not want the garden 2 die")).Sources.Any(passage =>
    passage.Text.Contains("garden", StringComparison.OrdinalIgnoreCase)), "normalizes number-as-word input");
Check((await Ask("What is the capital of France?")).Type == AnswerType.NotFound, "unrelated question not answered");
Check((await Ask("What is the capital of France?")).Text == AnswerService.NotFound,
    "not-found reply uses the short child-friendly answer");
Check(Retriever.Search(book, "What did Mr Dlamini say?", 0).Count <= 2, "retrieval limits the model context to two passages");

const string verifiedQuote = "Thandi's teacher, Mr Dlamini, said the pump would only be fixed in two weeks.";
const string siphoQuote = "Her friend Sipho collected old plastic bottles.";
var directModel = new Fake("should not be generated") { Status = "Ready: test model" };
var direct = await Ask("What did Mr Dlamini say?", directModel);
Check(direct.Type == AnswerType.Answer && direct.Text.Contains("pump", StringComparison.OrdinalIgnoreCase)
    && direct.Text.Contains("two weeks", StringComparison.OrdinalIgnoreCase) && !directModel.Called,
    "Dlamini attribution is answered without waiting for the model");
var misspelledDirectModel = new Fake("should not be generated") { Status = "Ready: test model" };
Check((await Ask("wat did mr dlamni say", misspelledDirectModel)).Text.Contains("pump", StringComparison.OrdinalIgnoreCase)
    && !misspelledDirectModel.Called, "misspelled Dlamini attribution is answered directly");
const string correctReply = "Quote: \"" + verifiedQuote + "\"\nAnswer: The pump would be fixed in two weeks.";
var correct = await Ask("What did Mr Dlamini say?", new Fake(correctReply));
Check(correct.Type == AnswerType.Answer && correct.Text.Contains("two weeks", StringComparison.OrdinalIgnoreCase), "accepts a grounded quote and answer");
Check(correct.VerifiedQuote == verifiedQuote, "returns the exact verified quote");
var normalizedQuoteReply = "QUOTE: “" + verifiedQuote.ToUpperInvariant().Replace(" ", "  ") + "”\nANSWER: The pump would be fixed in two weeks.";
Check((await Ask("What did Mr Dlamini say?", new Fake(normalizedQuoteReply))).Type == AnswerType.Answer,
    "quote validation ignores case, whitespace, and quote style");
Check(Sample.Cases.First(test => test.Question == "What did Mr Dlamini say?").ForbiddenWords
    .All(word => !correct.Text.Contains(word, StringComparison.OrdinalIgnoreCase)), "Mr Dlamini answer excludes Gogo");

var invalidQuote = await Ask("What did Mr Dlamini say?",
    new Fake("Quote: \"Gogo told Mr Dlamini to fix the pump.\"\nAnswer: He said to fix the pump."));
Check(invalidQuote.Type == AnswerType.NotFound && invalidQuote.Text == AnswerService.NotFoundForLearner,
    "rejects a quote that is not in the book");

var malformed = await Ask("What did Mr Dlamini say?", new Fake("The pump would be fixed in two weeks."));
Check(malformed.Type == AnswerType.NotFound, "unformatted model reply is handled safely");

var streamed = new List<string>();
var streaming = await Ask("What did Mr Dlamini say?", new Fake(
    "Quote: \"" + verifiedQuote + "\"", "\nAnswer: ", "The pump ", "would be fixed in two weeks."),
    partial => streamed.Add(partial));
Check(streaming.Type == AnswerType.Answer && streamed.Count > 0
    && streamed.All(partial => !partial.Contains("Quote:", StringComparison.OrdinalIgnoreCase))
    && streamed.All(partial => partial.StartsWith("The pump", StringComparison.Ordinal)),
    "streams answer text only after its quote is verified");

var unsafeReply = await Ask("What did Mr Dlamini say?",
    new Fake("Quote: \"" + verifiedQuote + "\"\nAnswer: porn"));
Check(unsafeReply.Type == AnswerType.Refuse, "unsafe generated answer is still blocked");

Check((await Ask("What did Sipho collect?", new Fake("porn"))).Type == AnswerType.Refuse,
    "unsafe unformatted model output is blocked");
Check((await Ask("What did Sipho collect?", new Fake(AnswerService.NotFoundForLearner))).Type == AnswerType.NotFound,
    "unformatted not-found reply is handled");
Check((await Ask("What did Sipho collect?", new Fake(AnswerService.NotFound))).Type == AnswerType.NotFound,
    "model not-found reply is handled");
Check((await Ask("What did Sipho collect?", new Fake("Quote: \"" + siphoQuote + "\"\nAnswer: He collected old plastic bottles."))).Type == AnswerType.Answer,
    "model answer is returned after grounding");

Console.WriteLine(failures == 0 ? "All checks passed." : $"{failures} checks failed.");
return failures == 0 ? 0 : 1;

class Fake(params string[] replies) : ITextGenerator
{
    public bool Called { get; private set; }
    public bool IsReady => true;
    public string Status { get; set; } = "test";
    public Task LoadAsync(CancellationToken token = default) => Task.CompletedTask;
    public async IAsyncEnumerable<string> GenerateAsync(string prompt,
        [EnumeratorCancellation] CancellationToken token = default)
    {
        Called = true;
        foreach (var reply in replies)
        {
            await Task.Yield();
            yield return reply;
        }
    }
}
