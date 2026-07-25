using Chess.Domain.Aggregates.BoardAggregate;
using Chess.Domain.Enums;
using Chess.Domain.ValueObjects;

namespace Chess.Domain.Entities.Pieces;

public sealed class Queen : Piece
{
    public override PieceType Type => PieceType.Queen;

    public Queen(Color color) : base(color) { }

    public override IEnumerable<Position> GetPseudoLegalMoves(Board board, Position current)
    {
        var directions = new (int, int)[]
        {
            (0, 1), (0, -1), (1, 0), (-1, 0),
            (1, 1), (1, -1), (-1, 1), (-1, -1)
        };

        return Rook.GetSlidingMoves(board, current, Color, directions);
    }

    public override Piece Clone() => new Queen(Color) { HasMoved = HasMoved };
}
