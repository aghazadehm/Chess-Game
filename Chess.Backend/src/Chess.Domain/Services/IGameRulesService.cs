using Chess.Domain.Aggregates.BoardAggregate;
using Chess.Domain.Enums;
using Chess.Domain.ValueObjects;

namespace Chess.Domain.Services;

/// <summary>
/// Core game rules service that handles making moves and game state transitions.
/// </summary>
public interface IGameRulesService
{
    /// <summary>
    /// Attempt to make a move in the game. Returns the result including any status changes.
    /// </summary>
    MoveResult MakeMove(Game game, Position from, Position to, PieceType? promotionPiece = null);

    /// <summary>
    /// Check if the game should end in a draw due to various conditions.
    /// </summary>
    bool IsDraw(Game game);

    /// <summary>
    /// Get the reason for a draw if one exists.
    /// </summary>
    string? GetDrawReason(Game game);
}
