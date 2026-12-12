using Edufern.AI;
using Edufern.Core;
using Edufern.Data;
using Edufern.Web.Components;

var builder = WebApplication.CreateBuilder(args);
// Only this computer can reach the app.
builder.WebHost.UseUrls("http://localhost:5080");
builder.Services.AddRazorComponents().AddInteractiveServerComponents();

var data = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Edufern");
var models = Path.GetFullPath(builder.Configuration["ModelsFolder"] ?? "../../models", builder.Environment.ContentRootPath);
builder.Services.AddSingleton<IBookStore>(_ => new BookStore(Path.Combine(data, "books.db")));
builder.Services.AddSingleton<ITextGenerator>(_ => new LlamaGenerator(models));

var app = builder.Build();
app.UseAntiforgery();
app.MapStaticAssets();
app.MapRazorComponents<App>().AddInteractiveServerRenderMode();
app.Run();
