using Chess.Application.Commands.CreateGame;
using Chess.Application.Interfaces;
using Chess.Domain.Rules;
using Chess.Domain.Services;
using Chess.Infrastructure.Persistence;
using Chess.Infrastructure.SignalR;
using MediatR;
using System.Reflection;

var builder = WebApplication.CreateBuilder(args);

// Configure Kestrel to listen on all interfaces for LAN access
builder.WebHost.ConfigureKestrel(serverOptions =>
{
    serverOptions.ListenAnyIP(5000); // HTTP for LAN access
    serverOptions.ListenAnyIP(7001, listenOptions =>
    {
        listenOptions.UseHttps();
    });
});

// Register MediatR from Application layer
builder.Services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(CreateGameCommand).Assembly));

// Domain services
builder.Services.AddTransient<IMoveValidationService, MoveValidationService>();
builder.Services.AddTransient<ICheckDetectionService, CheckDetectionService>();
builder.Services.AddTransient<IGameRulesService, GameRulesService>();

// Infrastructure
builder.Services.AddSingleton<IGameRepository, InMemoryGameRepository>();

// SignalR
builder.Services.AddSignalR();

// CORS — allow the Blazor frontend to connect
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.SetIsOriginAllowed(_ => true)
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials();
    });
});

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

app.UseCors();
app.UseSwagger();
app.UseSwaggerUI();

app.MapControllers();
app.MapHub<GameHub>("/gamehub");
app.MapGet("/", () => "Chess Backend API. Connect to /gamehub for SignalR or use /swagger for REST API.");

app.Run();
