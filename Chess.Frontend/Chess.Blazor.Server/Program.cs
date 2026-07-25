using Chess.Blazor.Server.Components;
using Chess.Blazor.Server.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

// Chess game services — Scoped so each Blazor circuit (browser tab/user)
// gets its own independent game instance. With Singleton, every connected
// user would share the same board and "New Game" from one user would reset
// everyone else's game.
builder.Services.AddScoped<LocalChessGameService>();
builder.Services.AddScoped<OnlineChessGameService>();

// Configure the backend URL for online mode (LAN)
builder.Configuration["BackendUrl"] ??= "http://localhost:5000";

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

app.UseStatusCodePages();
app.UseHttpsRedirection();

app.UseAntiforgery();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
