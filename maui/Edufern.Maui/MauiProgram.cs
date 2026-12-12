using Edufern.AI;
using Edufern.Core;
using Edufern.Data;

namespace Edufern.Maui;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder.UseMauiApp<App>();
        builder.Services.AddMauiBlazorWebView();
        var data = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Edufern");
        builder.Services.AddSingleton<IBookStore>(_ => new BookStore(Path.Combine(data, "books.db")));
        builder.Services.AddSingleton<ITextGenerator>(_ => new LlamaGenerator(Path.Combine(data, "models")));
        return builder.Build();
    }
}
