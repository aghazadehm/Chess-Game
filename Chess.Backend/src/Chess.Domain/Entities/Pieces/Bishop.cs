using Chess.Domain.Aggregates.BoardAggregate;
using Chess.Domain.Enums;
using Chess.Domain.ValueObjects;

namespace Chess.Domain.Entities.Pieces;

public sealed class Bishop : Piece
{
    public override PieceType Type => PieceType.Bishop;

    public Bishop(Color color) : base(color) { }

    public override IEnumerable<Position> GetPseudoLegalMoves(Board board, Position current)
    {
        return Rook.GetSlidingMoves(board, current, Color,
            new (int, int)[] { (1, 1), (1, -1), (-1, 1), (-1, -1) });
    }

    public override Piece Clone() => new Bishop(Color) { HasMoved = HasMoved };
}
