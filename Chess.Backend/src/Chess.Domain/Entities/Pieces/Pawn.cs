using Chess.Domain.Aggregates.BoardAggregate;
using Chess.Domain.Enums;
using Chess.Domain.ValueObjects;

namespace Chess.Domain.Entities.Pieces;

public sealed class Pawn : Piece
{
    public override PieceType Type => PieceType.Pawn;

    private const int WhitePawnStartingRank = 1;
    private const int BlackPawnStartingRank = 6;
    private const int WhitePromotionRank = 7;
    private const int BlackPromotionRank = 0;

    public Pawn(Color color) : base(color) { }

    public override IEnumerable<Position> GetPseudoLegalMoves(Board board, Position current)
    {
        var moves = new List<Position>();
        int direction = Color == Color.White ? 1 : -1;
        int startRank = Color == Color.White ? WhitePawnStartingRank : BlackPawnStartingRank;

        // One square forward
        var oneForward = new Position(current.File, current.Rank + direction);
        if (board.IsEmpty(oneForward))
        {
            moves.Add(oneForward);

            // Two squares forward from starting position
            if (current.Rank == startRank)
            {
                var twoForward = new Position(current.File, current.Rank + 2 * direction);
                if (board.IsEmpty(twoForward))
                    moves.Add(twoForward);
            }
        }

        // Captures (diagonal)
        foreach (var fileOffset in new[] { -1, 1 })
        {
            var newFile = current.File + fileOffset;
            if (newFile is < 0 or > 7) continue;

            var capturePos = new Position(newFile, current.Rank + direction);

            // Normal capture
            if (!board.IsEmpty(capturePos) && board.GetPiece(capturePos)!.Color != Color)
                moves.Add(capturePos);

            // En passant capture
            if (board.EnPassantTarget == capturePos)
                moves.Add(capturePos);
        }

        return moves;
    }

    /// <summary>
    /// Check if this pawn can be promoted at the given position.
    /// </summary>
    public bool CanBePromoted(Position position)
    {
        return (Color == Color.White && position.Rank == WhitePromotionRank) ||
               (Color == Color.Black && position.Rank == BlackPromotionRank);
    }

    public override Piece Clone() => new Pawn(Color) { HasMoved = HasMoved };
}
