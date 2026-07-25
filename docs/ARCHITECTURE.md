# Architecture

## Overview

This chess application follows **Clean Architecture** (also known as Onion/Hexagonal Architecture) with Domain-Driven Design principles. The system is split into two solution files:

- **Chess.Backend** — Server-side logic (Domain, Application, Infrastructure, API)
- **Chess.Frontend** — Blazor Server UI

## Dependency Flow

```
Chess.Api → Chess.Application → Chess.Domain
                ↓                      ↑
        Chess.Infrastructure ──────────┘
```

Dependencies flow inward. The Domain layer has zero external dependencies. The Application layer depends only on Domain. Infrastructure implements interfaces defined in Application. The API layer orchestrates everything.

## Layer Responsibilities

### Domain Layer (`Chess.Domain`)

The innermost layer. Contains pure chess logic with no framework dependencies.

**Aggregates:**
- `Game` — Aggregate root. Manages board state, turn order, move history, game status, draw offers, and resignation. Factory method `Create()` initializes the standard starting position.
- `Board` — 8x8 grid of `Square` objects. Provides piece placement, movement, position hashing (for repetition detection), attack detection, and check detection.

**Entities:**
- `Piece` (abstract) — Base class for all pieces. Each subclass implements `GetPseudoLegalMoves()` for raw move generation without check validation.
- Concrete pieces: `King`, `Queen`, `Rook`, `Bishop`, `Knight`, `Pawn`

**Value Objects:**
- `Position` — File/rank coordinate with algebraic notation conversion
- `Move` — From, to, move type, optional promotion piece
- `MoveResult` — Success/failure result with game status update

**Enums:**
- `Color` — White, Black
- `PieceType` — Pawn, Rook, Knight, Bishop, Queen, King
- `GameStatus` — NotStarted, InProgress, Check, Checkmate, Stalemate, Draw, Resigned, TimeOut
- `MoveType` — Normal, Capture, Castling, EnPassant, Promotion, KingSideCastling, QueenSideCastling

**Services (interfaces):**
- `IGameRulesService` — Orchestrates move execution, special moves, and game status determination
- `IMoveValidationService` — Legal move generation with check/pin validation
- `ICheckDetectionService` — Check, checkmate, and stalemate detection

**Rules (implementations):**
- `GameRulesService` — Core rules engine. Handles move execution, castling, en passant, pawn promotion, and game ending detection.
- `MoveValidationService` — Filters pseudo-legal moves through check validation (simulates each move on a cloned board to verify the king is not left in check).
- `CheckDetectionService` — Delegates to `MoveValidationService` for checkmate (in check + no legal moves) and stalemate (not in check + no legal moves).

### Application Layer (`Chess.Application`)

Orchestration layer using the CQRS pattern via MediatR.

**Commands (write operations):**
- `CreateGameCommand` → `CreateGameCommandHandler`
- `MakeMoveCommand` → `MakeMoveCommandHandler`
- `ResignGameCommand` → `ResignGameCommandHandler`
- `OfferDrawCommand` → `OfferDrawCommandHandler`

**Queries (read operations):**
- `GetGameStateQuery` → `GetGameStateQueryHandler`
- `GetValidMovesQuery` → `GetValidMovesQueryHandler`
- `GetGameHistoryQuery` → `GetGameHistoryQueryHandler`

**Interfaces:**
- `IGameRepository` — CRUD operations for game persistence

**DTOs:**
- `GameDto`, `GameStateDto`, `BoardDto`, `SquareDto`, `PieceDto`, `MoveDto` — Data transfer objects for API responses

### Infrastructure Layer (`Chess.Infrastructure`)

Implements application interfaces and provides external integrations.

**Persistence:**
- `InMemoryGameRepository` — Dictionary-based in-memory storage. Implements `IGameRepository`. Can be replaced with EF Core or other persistence providers.

**Real-time Communication:**
- `GameHub` — ASP.NET Core SignalR hub for real-time multiplayer. Maps client methods to MediatR commands/queries and broadcasts state updates to game groups.

### API Layer (`Chess.Api`)

ASP.NET Core Web API exposing the application.

**Controllers:**
- `GamesController` — REST endpoints for game operations (create, get state, make move, get valid moves, resign, draw)

**Configuration:**
- Kestrel listens on port 5000 (HTTP) and 7001 (HTTPS) for LAN access
- CORS configured to allow Blazor frontend connections
- Swagger/OpenAPI enabled for API documentation
- SignalR hub mapped at `/gamehub`

### Frontend (`Chess.Blazor.Server`)

Blazor Server application with interactive server-side rendering.

**Components:**
- `ChessBoard.razor` — Renders the 8x8 board with pieces, highlights, and coordinate labels
- `GameInfo.razor` — Displays game status, current turn, and move number
- `MoveHistory.razor` — Shows move list in algebraic notation
- `PromotionDialog.razor` — Modal for pawn promotion piece selection
- `GameOverDialog.razor` — Modal displayed when game ends
- `Home.razor` — Landing page with game mode selection
- `LocalGame.razor` — Local play page
- `OnlineGame.razor` — Online play page with connection management

**Services:**
- `LocalChessGameService` — Runs game logic entirely in-process. Used for offline hot-seat play.
- `OnlineChessGameService` — Connects to backend SignalR hub. Manages connection, game creation/joining, move submission, and valid move queries.

**Models:**
- `BoardViewModel`, `SquareViewModel`, `PieceViewModel` — UI view models
- `GameInfoViewModel`, `MoveHistoryEntry` — Game info display models

## Data Flow

### Local Game
```
User Click → LocalChessGameService → GameRulesService → Board/Domain → State Updated → UI Re-render
```

### Online Game
```
User Click → OnlineChessGameService → SignalR Hub → MediatR → CommandHandler → GameRulesService → Board/Domain
                                          ↓
                              GameStateUpdated broadcast → All clients → UI Re-render
```

## Design Decisions

1. **Scoped services per Blazor circuit** — Each browser tab gets its own game instance. Singleton would share state across all users.

2. **In-memory repository** — Games are not persisted to a database. Suitable for the current use case; the `IGameRepository` interface allows swapping to EF Core.

3. **Move validation via board cloning** — Each candidate move is simulated on a cloned board to verify the king is not left in check. Simple and correct, though not the most performant for very deep analysis.

4. **Position hashing for repetition** — A string hash of the full board state is stored after each move. Threefold repetition is detected by counting hash occurrences.

5. **SignalR groups per game** — Each game creates a SignalR group. All players in a game receive state updates simultaneously.

6. **Two separate solutions** — Backend and frontend are independent solutions, allowing them to be developed, built, and deployed separately.
