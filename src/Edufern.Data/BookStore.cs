using Edufern.Core;
using Microsoft.EntityFrameworkCore;

namespace Edufern.Data;

public class BookEntity
{
    public int Id { get; set; }
    public required string Title { get; set; }
    public required string Text { get; set; }
}

public class EdufernDb(DbContextOptions<EdufernDb> options) : DbContext(options)
{
    public DbSet<BookEntity> Books => Set<BookEntity>();
}

public class BookStore : IBookStore
{
    private readonly DbContextOptions<EdufernDb> _options;

    public BookStore(string databasePath)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(databasePath)!);
        _options = new DbContextOptionsBuilder<EdufernDb>().UseSqlite($"Data Source={databasePath}").Options;
        using var db = new EdufernDb(_options);
        db.Database.EnsureCreated();
    }

    public async Task<IReadOnlyList<SavedBook>> ListAsync()
    {
        await using var db = new EdufernDb(_options);
        return await db.Books.OrderBy(b => b.Id).Select(b => new SavedBook(b.Id, b.Title, b.Text)).ToListAsync();
    }

    public async Task<SavedBook> AddAsync(string title, string text)
    {
        await using var db = new EdufernDb(_options);
        var book = new BookEntity { Title = title, Text = text };
        db.Books.Add(book);
        await db.SaveChangesAsync();
        return new SavedBook(book.Id, book.Title, book.Text);
    }
}
