# Implementation Guide

## Development Setup

### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- IDE: Visual Studio 2022+, Rider, or VS Code with C# extension

### Building

```bash
# Build backend
cd Chess.Backend
dotnet build

# Build frontend
cd Chess.Frontend
dotnet build
```

### Running

**Backend (API + SignalR Hub):**

```bash
cd Chess.Backend
dotnet run --project src/Chess.Api
```

Available at:
- HTTP: `http://localhost:5000`
- HTTPS: `https://localhost:7001`
- Swagger: `http://localhost:5000/swagger`

**Frontend (Blazor Server):**

```bash
cd Chess.Frontend
dotnet run --project Chess.Blazor.Server
```

Available at the port shown in terminal output.

### Running Tests

```bash
cd Chess.Backend
dotnet test
```

## Project Configuration

### Backend Kestrel Configuration

The backend listens on all network interfaces for LAN access:

```csharp
// src/Chess.Api/Program.cs
builder.WebHost.ConfigureKestrel(serverOptions =>
{
    serverOptions.ListenAnyIP(5000);        // HTTP
    serverOptions.ListenAnyIP(7001, lo =>   // HTTPS
    {
        lo.UseHttps();
    });
});
```

### CORS Configuration

The backend allows all origins for LAN play:

```csharp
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
```

### Frontend Backend URL

The Blazor frontend connects to the backend at `http://localhost:5000` by default. This is configurable in `appsettings.json` or via the UI in Online Game mode.

## Key Code Paths

### Making a Move (Local Mode)

```
1. User clicks square → LocalGame.HandleSquareClick()
2. SelectSquare(algebraic) → LocalChessGameService.GetValidMoves()
3. User clicks valid target → AttemptMove(from, to)
4. Promotion check → PromotionDialog if needed
5. ExecuteMove(from, to, promotionPiece)
6. LocalChessGameService.MakeMove()
7. GameRulesService.MakeMove(game, from, to, promotionPiece)
8. MoveValidationService.IsLegalMove() — filters pseudo-legal moves
9. GameRulesService.ExecuteMove() — applies the move to the board
10. GameRulesService.DetermineGameStatus() — checks for check/mate/draw
11. OnGameChanged event fires → Component refreshes
```

### Making a Move (Online Mode)

```
1. User clicks square → OnlineGame.HandleSquareClick()
2. SelectSquare(algebraic) → OnlineChessGameService.GetValidMovesAsync()
3. User clicks valid target → AttemptMove(from, to)
4. ExecuteMoveAsync(from, to, promotionPiece)
5. OnlineChessGameService.MakeMoveAsync()
6. SignalR: InvokeAsync("MakeMove", gameId, from, to, promotionPiece)
7. GameHub.MakeMove() → MediatR → MakeMoveCommandHandler
8. Same domain logic as local mode (steps 7-10 above)
9. Hub broadcasts GameStateUpdated to game group
10. Client receives state → OnlineChessGameService updates CurrentState
11. OnGameChanged event fires → Component refreshes
```

### Adding a New Command

1. Create command record in `Chess.Application/Commands/NewCommand/`
2. Create handler class in same folder
3. Register in MediatR (auto-discovered from assembly)
4. Add REST endpoint in `GamesController` or SignalR method in `GameHub`

### Adding a New Query

1. Create query record in `Chess.Application/Queries/NewQuery/`
2. Create handler class in same folder
3. Register in MediatR (auto-discovered from assembly)
4. Add REST endpoint or SignalR method

### Adding a New Piece Type

1. Add enum value to `PieceType`
2. Create piece class in `Chess.Domain/Entities/Pieces/`
3. Implement `GetPseudoLegalMoves()` — return raw move positions
4. Add to `PieceFactory.Create()` switch
5. Update `PieceViewModel.Symbol` for UI display
6. Update `LocalChessGameService.PieceSymbol()` for captured pieces display

## Testing

### Domain Tests

Test the pure chess logic without any infrastructure dependencies:

```bash
dotnet test tests/Chess.Domain.Tests
```

Focus areas:
- Move generation for each piece type
- Special moves (castling, en passant, promotion)
- Check/checkmate/stalemate detection
- Draw conditions (50-move, threefold, insufficient material)

### Application Tests

Test command/query handlers:

```bash
dotnet test tests/Chess.Application.Tests
```

### Adding Tests

Tests use xUnit. Add test methods to existing test classes or create new ones:

```csharp
[Fact]
public void Pawn_MovesForwardOneSquare()
{
    var board = Board.CreateInitialPosition();
    var pawn = board.GetPiece(new Position(4, 1)); // e2
    var moves = pawn.GetPseudoLegalMoves(board, new Position(4, 1));
    Assert.Contains(new Position(4, 2), moves); // e3
}
```

## Deployment

### Self-Contained Deployment

```bash
# Backend
dotnet publish src/Chess.Api -c Release -r win-x64 --self-contained

# Frontend
dotnet publish Chess.Blazor.Server -c Release -r win-x64 --self-contained
```

### Docker (future)

```dockerfile
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
# ... build steps ...

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
ENTRYPOINT ["dotnet", "Chess.Api.dll"]
```

### LAN Deployment

1. Build and run the backend on the host machine
2. Build and run the frontend on the host machine
3. Ensure firewall allows ports 5000 and 7001
4. Players connect to `http://<host-ip>:5000` for the backend
5. Players open `http://<host-ip>:<frontend-port>` in their browser

## Extending the Application

### Adding Persistence

Replace `InMemoryGameRepository` with an EF Core implementation:

1. Install NuGet packages: `Microsoft.EntityFrameworkCore.SqlServer`
2. Create `ChessDbContext` with `Game` entity configuration
3. Implement `IGameRepository` using the context
4. Update DI registration in `Program.cs`

### Adding Authentication

1. Add ASP.NET Core Identity
2. Add `[Authorize]` to `GamesController` and `GameHub`
3. Store player names from authenticated users
4. Add player profiles and game history

### Adding Time Controls

1. Add clock fields to `Game` aggregate
2. Implement timer logic in `GameRulesService`
3. Add `TimeOut` status handling
4. Broadcast clock updates via SignalR

### Adding AI Opponent

1. Create `IChessEngine` interface in Domain
2. Implement minimax/alpha-beta pruning engine
3. Create `AiGameService` that makes moves via the engine
4. Add AI difficulty levels

## Common Issues

### SignalR Connection Fails

- Check that the backend is running and accessible
- Verify CORS configuration allows the frontend origin
- Check browser console for WebSocket errors
- Ensure no proxy/firewall is blocking WebSocket upgrade

### Board Not Updating

- Verify `OnGameChanged` event is subscribed in the component
- Check that `StateHasChanged()` is called after state updates
- For online mode, verify SignalR connection is active

### Pieces Not Moving

- Check that it's the correct player's turn
- Verify the move is legal (king not left in check)
- Check browser console for error messages
