using Chess.Domain.Aggregates.BoardAggregate;
using Chess.Domain.Entities.Pieces;
using Chess.Domain.Enums;
using Chess.Domain.ValueObjects;

namespace Chess.Domain.Rules;

/// <summary>
/// Validates chess moves: pseudo-legal filtering + check/pin resolution.
/// </summary>
public class MoveValidationService : Services.IMoveValidationService
{
    public IEnumerable<Position> GetLegalMoves(Game game, Position from)
    {
        var piece = game.Board.GetPiece(from);
        if (piece is null) return [];

        var pseudoLegalMoves = piece.GetPseudoLegalMoves(game.Board, from);

        var legalMoves = new List<Position>();
        foreach (var to in pseudoLegalMoves)
        {
            if (IsMoveLegalAfterCheck(game, from, to, piece))
                legalMoves.Add(to);
        }

        return legalMoves;
    }

    public bool IsLegalMove(Game game, Position from, Position to)
    {
        return GetLegalMoves(game, from).Contains(to);
    }

    public bool HasLegalMoves(Game game, Color color)
    {
        foreach (var pos in Position.All)
        {
            var piece = game.Board.GetPiece(pos);
            if (piece is null || piece.Color != color) continue;

            if (GetLegalMoves(game, pos).Any())
                return true;
        }

        return false;
    }

    /// <summary>
    /// Simulate a move and check if it leaves the own king in check.
    /// </summary>
    private bool IsMoveLegalAfterCheck(Game game, Position from, Position to, Piece piece)
    {
        var boardClone = game.Board.Clone();

        // Handle en passant capture on clone
        if (piece.Type == PieceType.Pawn && game.Board.EnPassantTarget == to)
        {
            var capturedPawnRank = piece.Color == Color.White ? to.Rank - 1 : to.Rank + 1;
            boardClone.RemovePiece(new Position(to.File, capturedPawnRank));
        }

        // Handle castling on clone — also move the rook
        if (piece.Type == PieceType.King && Math.Abs(to.File - from.File) == 2)
        {
            if (to.File == 6) // King-side
            {
                var rookFrom = new Position(7, from.Rank);
                var rookTo = new Position(5, from.Rank);
                boardClone.MovePiece(rookFrom, rookTo);
            }
            else if (to.File == 2) // Queen-side
            {
                var rookFrom = new Position(0, from.Rank);
                var rookTo = new Position(3, from.Rank);
                boardClone.MovePiece(rookFrom, rookTo);
            }
        }

        boardClone.MovePiece(from, to);
        return !boardClone.IsInCheck(piece.Color);
    }
}
