using Chess.Domain.Enums;
using Chess.Domain.ValueObjects;

namespace Chess.Domain.Aggregates.BoardAggregate;

/// <summary>
/// Game Aggregate Root — the central entry point for all chess game operations.
/// Manages the board, turn order, move history, and game status.
/// </summary>
public sealed class Game
{
    public Guid Id { get; } = Guid.NewGuid();
    public Board Board { get; internal set; }
    public GameStatus Status { get; set; } = GameStatus.NotStarted;
    public Color CurrentTurn { get; set; } = Color.White;
    public DateTime CreatedAt { get; } = DateTime.UtcNow;
    public DateTime? StartedAt { get; private set; }
    public DateTime? EndedAt { get; internal set; }

    /// <summary>
    /// All moves made in the game, in order.
    /// </summary>
    public List<Move> MoveHistory { get; } = [];

    /// <summary>
    /// Half-move clock for 50-move rule (reset on pawn move or capture).
    /// </summary>
    public int HalfMoveClock { get; set; }

    /// <summary>
    /// Full move number (increments after Black's move).
    /// </summary>
    public int FullMoveNumber { get; set; } = 1;

    /// <summary>
    /// Position hashes for threefold repetition detection.
    /// </summary>
    public List<string> PositionHistory { get; } = [];

    /// <summary>
    /// Result description (e.g., "White wins by checkmate", "Draw by stalemate").
    /// </summary>
    public string? ResultDescription { get; set; }

    /// <summary>
    /// The color that has an active draw offer pending, or null when no draw
    /// offer is on the table. A player cannot accept their own offer.
    /// </summary>
    public Color? DrawOfferBy { get; internal set; }

    private Game()
    {
        Board = Board.CreateInitialPosition();
    }

    /// <summary>
    /// Create a new game with the standard starting position.
    /// </summary>
    public static Game Create()
    {
        var game = new Game
        {
            Status = GameStatus.InProgress,
            StartedAt = DateTime.UtcNow
        };
        // Record initial position
        game.PositionHistory.Add(game.Board.GetPositionHash());
        return game;
    }

    /// <summary>
    /// Create a custom game from a specific board state (for testing/scenarios).
    /// </summary>
    public static Game CreateFromBoard(Board board, Color currentTurn = Color.White)
    {
        var game = new Game
        {
            Status = GameStatus.InProgress,
            StartedAt = DateTime.UtcNow,
            CurrentTurn = currentTurn
        };
        game.Board = board;
        game.PositionHistory.Add(board.GetPositionHash());
        return game;
    }

    /// <summary>
    /// Resign the game for the given player.
    /// </summary>
    public void Resign(Color resigningColor)
    {
        if (Status is GameStatus.Checkmate or GameStatus.Stalemate
            or GameStatus.Draw or GameStatus.Resigned)
            return;

        Status = GameStatus.Resigned;
        EndedAt = DateTime.UtcNow;
        ResultDescription = $"{(resigningColor == Color.White ? "Black" : "White")} wins by resignation.";
    }

    /// <summary>
    /// One player offers a draw. The offer stays pending until the opponent
    /// accepts (<see cref="AcceptDraw"/>) or declines (<see cref="DeclineDraw"/>).
    /// Making a move also implicitly clears any pending offer from the mover.
    /// </summary>
    public void OfferDraw(Color offeringColor)
    {
        if (Status is GameStatus.Checkmate or GameStatus.Stalemate
            or GameStatus.Draw or GameStatus.Resigned)
            return;

        DrawOfferBy = offeringColor;
    }

    /// <summary>
    /// The opponent accepts the pending draw offer. The game ends in a draw.
    /// </summary>
    public bool AcceptDraw(Color acceptingColor)
    {
        if (Status is GameStatus.Checkmate or GameStatus.Stalemate
            or GameStatus.Draw or GameStatus.Resigned)
            return false;

        // An offer must be on the table, and the accepting player cannot be
        // the one who offered (you can't accept your own draw offer).
        if (DrawOfferBy is null || DrawOfferBy == acceptingColor)
            return false;

        Status = GameStatus.Draw;
        EndedAt = DateTime.UtcNow;
        DrawOfferBy = null;
        ResultDescription = "Draw by agreement.";
        return true;
    }

    /// <summary>
    /// The opponent declines the pending draw offer; play continues.
    /// </summary>
    public void DeclineDraw()
    {
        DrawOfferBy = null;
    }

    /// <summary>
    /// Agree to an immediate draw (both sides consent). Kept for callers that
    /// already guarantee mutual consent (e.g. local hot-seat play).
    /// </summary>
    public void AgreeToDraw()
    {
        if (Status is GameStatus.Checkmate or GameStatus.Stalemate
            or GameStatus.Draw or GameStatus.Resigned)
            return;

        Status = GameStatus.Draw;
        EndedAt = DateTime.UtcNow;
        DrawOfferBy = null;
        ResultDescription = "Draw by agreement.";
    }
}
