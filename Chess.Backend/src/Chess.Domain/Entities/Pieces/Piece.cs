using Chess.Domain.Aggregates.BoardAggregate;
using Chess.Domain.Enums;
using Chess.Domain.ValueObjects;

namespace Chess.Domain.Entities.Pieces;

/// <summary>
/// Abstract base class for all chess pieces.
/// Each piece knows how to compute its pseudo-legal moves (raw moves without check validation).
/// </summary>
public abstract class Piece
{
    public abstract PieceType Type { get; }
    public Color Color { get; }
    public bool HasMoved { get; protected set; }

    protected Piece(Color color)
    {
        Color = color;
    }

    /// <summary>
    /// Get pseudo-legal moves for this piece (without check/pin validation).
    /// </summary>
    public abstract IEnumerable<Position> GetPseudoLegalMoves(Board board, Position current);

    /// <summary>
    /// Check if this piece can move from current position to target position (pseudo-legal).
    /// </summary>
    public bool CanMoveTo(Board board, Position current, Position target)
    {
        return GetPseudoLegalMoves(board, current).Contains(target);
    }

    public void MarkAsMoved() => HasMoved = true;

    public abstract Piece Clone();
}

/// <summary>
/// Helper for creating a deep copy of a piece.
/// </summary>
public static class PieceFactory
{
    public static Piece Create(PieceType type, Color color)
    {
        return type switch
        {
            PieceType.Pawn => new Pawn(color),
            PieceType.Rook => new Rook(color),
            PieceType.Knight => new Knight(color),
            PieceType.Bishop => new Bishop(color),
            PieceType.Queen => new Queen(color),
            PieceType.King => new King(color),
            _ => throw new ArgumentException($"Unknown piece type: {type}", nameof(type))
        };
    }
}
