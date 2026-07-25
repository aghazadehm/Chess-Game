using Chess.Domain.Aggregates.BoardAggregate;
using Chess.Domain.Enums;
using Chess.Domain.ValueObjects;

namespace Chess.Domain.Services;

/// <summary>
/// Validates whether a move is legal (pseudo-legal + doesn't leave own king in check).
/// </summary>
public interface IMoveValidationService
{
    /// <summary>
    /// Get all legal moves for a piece at the given position.
    /// Filters pseudo-legal moves to remove those that leave the king in check.
    /// </summary>
    IEnumerable<Position> GetLegalMoves(Game game, Position from);

    /// <summary>
    /// Check if a specific move is legal.
    /// </summary>
    bool IsLegalMove(Game game, Position from, Position to);

    /// <summary>
    /// Check if the given color has any legal moves.
    /// </summary>
    bool HasLegalMoves(Game game, Color color);
}
