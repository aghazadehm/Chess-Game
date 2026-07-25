# Design Document

## Overview

This document describes the design decisions, UI/UX patterns, and visual design of the Chess Game application.

## UI Design

### Layout

The application uses a consistent two-column layout:

```
┌─────────────────────────────────────────────────────┐
│  Navbar: [Home] [Local Game] [Online Game]          │
├────────────────────────────┬────────────────────────┤
│                            │                        │
│     Chess Board            │    Side Panel          │
│     (8x8 grid)            │    - Game Info          │
│                            │    - Move History       │
│                            │    - Actions            │
│                            │    - Captured Pieces    │
│                            │                        │
└────────────────────────────┴────────────────────────┘
```

- **Board area:** 60-65% width, centered
- **Side panel:** 35-40% width, right-aligned, scrollable

### Chess Board

- 8x8 grid with alternating light/dark squares
- Pieces rendered as Unicode chess symbols (♔♕♖♗♘♙♚♛♜♝♞♟)
- Coordinate labels (a-h, 1-8) on the edges
- Visual states:
  - **Selected square:** Highlighted border/background
  - **Valid move target:** Dot indicator (empty squares) or ring indicator (captures)
  - **Check:** Red highlight on the king's square
  - **Last move:** Subtle highlight on from/to squares

### Side Panel Cards

Each section is a card with consistent styling:

- **Game Info:** Status, current turn, move number
- **Move History:** Numbered move pairs (1. e2-e4 e7-e5)
- **Actions:** Button group (New Game, Offer Draw, Resign)
- **Captured Pieces:** Unicode symbols of captured pieces grouped by color

### Color Scheme

- Background: Dark gradient (`#1a1a2e` to `#16213e`)
- Cards: Semi-transparent dark (`rgba(255,255,255,0.05)`)
- Text: White (`#ffffff`)
- Primary button: Blue (`#1976d2`)
- Danger button: Red (`#c62828`)
- Board light squares: Classic beige
- Board dark squares: Classic brown

## Component Architecture

### ChessBoard Component

Pure rendering component. Receives board state via parameters and emits events.

```
Parameters:
  - Board: BoardViewModel (the 64 squares)
  - FlipBoard: bool (render from black's perspective)
  - OnSquareClicked: EventCallback<SquareViewModel>
  - OnDragStarted: EventCallback<SquareViewModel>
```

### Game State Management

State is managed by the service layer, not the components:

- `LocalChessGameService` — Holds the `Game` aggregate directly
- `OnlineChessGameService` — Holds the SignalR connection and latest `GameStateDto`

Both services expose:
- `OnGameChanged` event → Components subscribe and call `StateHasChanged()`
- `GetBoardView()` → Converts domain state to `BoardViewModel`
- `GetValidMoves(algebraic)` → Returns list of legal target squares
- `MakeMove(from, to, promotionPiece?)` → Executes a move

### User Interaction Flow

1. User clicks a square
2. Component calls `HandleSquareClick`
3. If no piece selected: select the clicked piece, fetch valid moves, highlight targets
4. If piece already selected:
   - Click same square → deselect
   - Click valid target → attempt move
   - Click own piece → change selection
   - Click elsewhere → deselect
5. Move attempted:
   - If pawn promotion: show `PromotionDialog`
   - Otherwise: execute move via service
6. Service updates domain state, fires `OnGameChanged`
7. Component refreshes board view and checks for game end
8. If game ended: show `GameOverDialog`

## Online Mode Design

### Connection Flow

```
1. User enters backend URL → ConnectAsync()
2. SignalR hub connection established
3. User clicks "Create Game" → CreateGame(playerName)
4. Hub creates game, adds caller to game group, returns GameId
5. User shares GameId with opponent
6. Opponent enters GameId → JoinGame(gameId, playerName)
7. Both players now receive GameStateUpdated events
```

### Real-time Synchronization

- All state changes go through the `GameHub` SignalR hub
- The hub processes commands via MediatR (same code path as REST API)
- After processing, the hub broadcasts `GameStateUpdated` to the entire game group
- Clients rebuild their local `BoardViewModel` from the received state
- Automatic reconnection handled by `WithAutomaticReconnect()`

### Valid Moves in Online Mode

Valid moves are fetched per-piece to show legal targets:

1. Client calls `GetValidMoves(gameId, from, requestId)`
2. Hub computes legal moves and responds with `ValidMovesReceived`
3. Client matches response using the `From` field (correlation for concurrent requests)

## Local Mode Design

### Hot-seat Play

- Both players share the same screen
- No turn enforcement UI — both players can click either color
- The game engine enforces turn order at the domain level
- "White Resigns" and "Black Resigns" buttons for resignation
- Draw is immediate agreement (both players consent)

### Service Scope

Each Blazor circuit (browser tab) gets its own `LocalChessGameService` instance via scoped DI. This ensures:
- Multiple browser tabs can have independent games
- No state leakage between sessions

## Chess Rules Implementation

### Move Generation

Each piece type implements `GetPseudoLegalMoves()`:

- **Pawn:** Forward 1/2 squares, diagonal captures, en passant, promotion
- **Rook:** Horizontal/vertical lines
- **Bishop:** Diagonal lines
- **Queen:** Combined rook + bishop
- **L-shaped:** 8 possible knight squares
- **King:** 8 adjacent squares + castling

### Legal Move Filtering

Pseudo-legal moves are filtered through check validation:

1. Clone the board
2. Simulate the move on the clone
3. Check if the own king is in check after the move
4. If not in check → move is legal

This handles:
- Moving into check (illegal)
- Exposing the king (illegal — pin detection)
- Castling through check (illegal — king path must not be attacked)
- Castling while in check (illegal)

### Special Moves

- **Castling:** King moves 2 squares toward rook; rook jumps over king. Preconditions: neither piece has moved, no pieces between, king not in check, king doesn't pass through check.
- **En Passant:** Pawn captures diagonally to an empty square (the en passant target). The captured pawn is removed from the rank behind the target.
- **Pawn Promotion:** When a pawn reaches the opposite back rank, it must promote to Queen, Rook, Bishop, or Knight.

### Game Ending Detection

After each move, the system checks:
1. Is the opponent in checkmate? (in check + no legal moves)
2. Is the opponent in stalemate? (not in check + no legal moves)
3. Is it a draw? (50-move rule, threefold repetition, insufficient material)
4. Is the opponent in check? (for UI notification)

## Responsive Design

The layout adapts to different screen sizes:

- **Desktop (>1024px):** Two-column layout as described
- **Tablet (768-1024px):** Board takes full width, side panel below
- **Mobile (<768px):** Board scales to fit, side panel stacks below, reduced padding

## Accessibility

- Keyboard navigation for square selection
- ARIA labels on interactive elements
- High contrast colors for board squares
- Focus indicators on buttons and interactive elements
