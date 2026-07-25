using Chess.Domain.Entities.Pieces;
using Chess.Domain.ValueObjects;

namespace Chess.Domain.Aggregates.BoardAggregate;

/// <summary>
/// Represents a single square on the chess board.
/// </summary>
public sealed class Square
{
    public Position Position { get; }
    public Piece? Piece { get; private set; }

    public bool IsEmpty => Piece is null;

    public Square(Position position, Piece? piece = null)
    {
        Position = position;
        Piece = piece;
    }

    public void PlacePiece(Piece piece) => Piece = piece;

    public Piece? RemovePiece()
    {
        var removed = Piece;
        Piece = null;
        return removed;
    }

    public Square Clone()
    {
        return new Square(Position, Piece?.Clone());
    }
}
