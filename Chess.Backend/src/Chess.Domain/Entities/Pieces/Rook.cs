using Chess.Domain.Aggregates.BoardAggregate;
using Chess.Domain.Enums;
using Chess.Domain.ValueObjects;

namespace Chess.Domain.Entities.Pieces;

public sealed class Rook : Piece
{
    public override PieceType Type => PieceType.Rook;

    public Rook(Color color) : base(color) { }

    public override IEnumerable<Position> GetPseudoLegalMoves(Board board, Position current)
    {
        return GetSlidingMoves(board, current, board.GetPiece(current)!.Color,
            new (int, int)[] { (0, 1), (0, -1), (1, 0), (-1, 0) });
    }

    internal static IEnumerable<Position> GetSlidingMoves(Board board, Position current, Color pieceColor,
        (int fileDelta, int rankDelta)[] directions)
    {
        foreach (var (df, dr) in directions)
        {
            var file = current.File + df;
            var rank = current.Rank + dr;

            while (file is >= 0 and <= 7 && rank is >= 0 and <= 7)
            {
                var pos = new Position(file, rank);
                if (board.IsEmpty(pos))
                {
                    yield return pos;
                }
                else
                {
                    if (board.GetPiece(pos)!.Color != pieceColor)
                        yield return pos;
                    break;
                }
                file += df;
                rank += dr;
            }
        }
    }

    public override Piece Clone() => new Rook(Color) { HasMoved = HasMoved };
}
