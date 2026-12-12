namespace Edufern.Core;

public record SavedBook(int Id, string Title, string Text);

public interface IBookStore
{
    Task<IReadOnlyList<SavedBook>> ListAsync();
    Task<SavedBook> AddAsync(string title, string text);
}

public interface ITextGenerator
{
    bool IsReady { get; }
    string Status { get; }
    Task LoadAsync(CancellationToken token = default);
    IAsyncEnumerable<string> GenerateAsync(string prompt, CancellationToken token = default);
}
