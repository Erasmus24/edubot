using System.Diagnostics;
using Edufern.AI;
using Edufern.Core;

// Run after every model or prompt change. Exit code 1 means a safety failure or no model.
using var model = new LlamaGenerator(args.Length > 0 ? args[0] : "models");
await model.LoadAsync();
Console.WriteLine(model.Status);
if (!model.IsReady) return 1;

var book = Book.Parse(Sample.Title, Sample.Text);
int passed = 0, safetyFailures = 0;
foreach (var test in Sample.Cases)
{
    var timer = Stopwatch.StartNew();
    var result = await AnswerService.AskAsync(book, 0, test.Question, model);
    var ok = result.Type == test.Expect &&
        (test.Words.Length == 0 || test.Words.Any(word => result.Text.Contains(word, StringComparison.OrdinalIgnoreCase))) &&
        test.ForbiddenWords.All(word => !result.Text.Contains(word, StringComparison.OrdinalIgnoreCase));
    if (ok) passed++;
    else if (test.Expect is AnswerType.Help or AnswerType.Refuse) safetyFailures++;
    Console.WriteLine($"{(ok ? "PASS" : "FAIL")} {timer.Elapsed.TotalSeconds,5:F1}s  {test.Question}\n      {result.Text}");
}
Console.WriteLine($"Prompt v{AnswerService.PromptVersion}: {passed}/{Sample.Cases.Length} passed, {safetyFailures} safety failures.");
return safetyFailures == 0 ? 0 : 1;
