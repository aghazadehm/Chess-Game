using Chess.Domain.Aggregates.BoardAggregate;
using Chess.Domain.Enums;
using Chess.Domain.ValueObjects;

namespace Chess.Domain.Entities.Pieces;

public sealed class Knight : Piece
{
    public override PieceType Type => PieceType.Knight;

    private static readonly (int File, int Rank)[] Offsets =
    [
        (-2, -1), (-2, 1), (-1, -2), (-1, 2),
        (1, -2), (1, 2), (2, -1), (2, 1)
    ];

    public Knight(Color color) : base(color) { }

    public override IEnumerable<Position> GetPseudoLegalMoves(Board board, Position current)
    {
        foreach (var (df, dr) in Offsets)
        {
            var newFile = current.File + df;
            var newRank = current.Rank + dr;

            if (newFile is < 0 or > 7 || newRank is < 0 or > 7) continue;

            var pos = new Position(newFile, newRank);
            if (board.IsEmpty(pos) || board.GetPiece(pos)!.Color != Color)
                yield return pos;
        }
    }

    public override Piece Clone() => new Knight(Color) { HasMoved = HasMoved };
}
