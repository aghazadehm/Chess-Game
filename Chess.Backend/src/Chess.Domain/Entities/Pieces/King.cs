using Chess.Domain.Aggregates.BoardAggregate;
using Chess.Domain.Enums;
using Chess.Domain.ValueObjects;

namespace Chess.Domain.Entities.Pieces;

public sealed class King : Piece
{
    public override PieceType Type => PieceType.King;

    private static readonly (int File, int Rank)[] Offsets =
    [
        (-1, -1), (-1, 0), (-1, 1),
        (0, -1),           (0, 1),
        (1, -1),  (1, 0),  (1, 1)
    ];

    public King(Color color) : base(color) { }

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

        // Castling moves (pseudo-legal — will be validated by rules engine)
        if (!HasMoved && !board.IsInCheck(Color))
        {
            var opponent = Color == Color.White ? Color.Black : Color.White;
            var rank = current.Rank;

            // King-side castling: king travels e -> g (files 4 -> 6), passing through f (5).
            var kingSideRookPos = new Position(7, rank);
            if (CanCastleSide(board, current, kingSideRookPos, files: [5, 6]) &&
                !board.IsAttackedBy(new Position(5, rank), opponent) && // transit square
                !board.IsAttackedBy(new Position(6, rank), opponent))  // landing square
            {
                yield return new Position(current.File + 2, rank);
            }

            // Queen-side castling: king travels e -> c (files 4 -> 2), passing through d (3).
            var queenSideRookPos = new Position(0, rank);
            if (CanCastleSide(board, current, queenSideRookPos, files: [1, 2, 3]) &&
                !board.IsAttackedBy(new Position(3, rank), opponent) && // transit square
                !board.IsAttackedBy(new Position(2, rank), opponent))  // landing square
            {
                yield return new Position(current.File - 2, rank);
            }
        }
    }

    private bool CanCastleSide(Board board, Position kingPos, Position rookPos, int[] files)
    {
        var rook = board.GetPiece(rookPos);
        if (rook is null || rook.Type != PieceType.Rook || rook.Color != Color || rook.HasMoved)
            return false;

        // All squares between king and rook must be empty
        foreach (var file in files)
        {
            if (!board.IsEmpty(new Position(file, kingPos.Rank)))
                return false;
        }

        return true;
    }

    public override Piece Clone() => new King(Color) { HasMoved = HasMoved };
}
