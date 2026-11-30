using PizzaDelivery.Infrastructure;
using PizzaDelivery.Web.Components;
using PizzaDelivery.Web.Services;

Console.OutputEncoding = System.Text.Encoding.UTF8; // Kazakh text in the log

var builder = WebApplication.CreateBuilder(args);

// Serve package static assets (bootstrap from wwwroot, blazor.web.js) also outside Development.
builder.WebHost.UseStaticWebAssets();

// Same data/ folder as the console app. "PizzaDelivery:DataPath" in appsettings.json:
// a relative path is resolved against the solution root, an absolute path is used as is.
var dataPath = DataDirectory.Resolve(builder.Configuration["PizzaDelivery:DataPath"]);

// All services are singletons: the repositories keep one in-memory instance of every order,
// and all browser tabs must see (and change) the same objects.
builder.Services.AddPizzaDelivery(dataPath);
builder.Services.AddSingleton<StatusFeed>();

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

var app = builder.Build();

// Load the JSON files now and turn on auto-saving and the status feed before the first request.
app.Services.StartPizzaDelivery();
app.Services.GetRequiredService<StatusFeed>();
app.Logger.LogInformation("Деректер папкасы: {DataPath}", dataPath);

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
}

app.UseStaticFiles();
app.UseAntiforgery();

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
