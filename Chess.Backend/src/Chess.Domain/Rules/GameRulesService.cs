using Chess.Domain.Aggregates.BoardAggregate;
using Chess.Domain.Entities.Pieces;
using Chess.Domain.Enums;
using Chess.Domain.Services;
using Chess.Domain.ValueObjects;

namespace Chess.Domain.Rules;

/// <summary>
/// Core game rules service. Handles making moves, special moves, and detecting game endings.
/// </summary>
public class GameRulesService : IGameRulesService
{
    private readonly IMoveValidationService _moveValidation;
    private readonly ICheckDetectionService _checkDetection;

    public GameRulesService(IMoveValidationService moveValidation, ICheckDetectionService checkDetection)
    {
        _moveValidation = moveValidation;
        _checkDetection = checkDetection;
    }

    public MoveResult MakeMove(Game game, Position from, Position to, PieceType? promotionPiece = null)
    {
        // Validate turn
        var piece = game.Board.GetPiece(from);
        if (piece is null)
            return MoveResult.Failed("No piece at the source position.");

        if (piece.Color != game.CurrentTurn)
            return MoveResult.Failed("It is not this player's turn.");

        // Validate the move is legal
        if (!_moveValidation.IsLegalMove(game, from, to))
            return MoveResult.Failed("Illegal move.");

        // Determine move type and execute
        var moveType = DetermineMoveType(game, from, to, piece);
        var capturedPosition = ExecuteMove(game, from, to, piece, moveType);

        // Handle pawn promotion
        if (piece.Type == PieceType.Pawn && ((Pawn)piece).CanBePromoted(to))
        {
            if (promotionPiece is null || promotionPiece == PieceType.Pawn || promotionPiece == PieceType.King)
                return MoveResult.Failed("Must specify a valid promotion piece (Queen, Rook, Bishop, or Knight).");

            game.Board.RemovePiece(to);
            var promotedPiece = PieceFactory.Create(promotionPiece.Value, piece.Color);
            promotedPiece.MarkAsMoved();
            game.Board.SetPiece(to, promotedPiece);
            moveType = MoveType.Promotion;
        }

        // Create the move record
        var move = new Move(from, to, moveType, promotionPiece);
        game.MoveHistory.Add(move);
        game.HalfMoveClock = (piece.Type == PieceType.Pawn || capturedPosition is not null) ? 0 : game.HalfMoveClock + 1;
        game.FullMoveNumber += (game.CurrentTurn == Color.Black) ? 1 : 0;

        // Making a move clears any draw offer the mover had on the table,
        // per standard chess rules.
        if (game.DrawOfferBy == piece.Color)
            game.DrawOfferBy = null;

        // Record position for threefold repetition
        game.PositionHistory.Add(game.Board.GetPositionHash());

        // Switch turn
        game.CurrentTurn = game.CurrentTurn == Color.White ? Color.Black : Color.White;

        // Check game status
        var newStatus = DetermineGameStatus(game);
        var isCheck = newStatus == GameStatus.Check || newStatus == GameStatus.Checkmate;
        game.Status = newStatus;

        return MoveResult.Successful(move, newStatus, isCheck, capturedPosition);
    }

    private MoveType DetermineMoveType(Game game, Position from, Position to, Piece piece)
    {
        // Castling
        if (piece.Type == PieceType.King && Math.Abs(to.File - from.File) == 2)
        {
            return to.File == 6 ? MoveType.KingSideCastling : MoveType.QueenSideCastling;
        }

        // En passant
        if (piece.Type == PieceType.Pawn && game.Board.EnPassantTarget == to)
            return MoveType.EnPassant;

        // Capture
        if (!game.Board.IsEmpty(to))
            return MoveType.Capture;

        return MoveType.Normal;
    }

    private Position? ExecuteMove(Game game, Position from, Position to, Piece piece, MoveType moveType)
    {
        Position? capturedPosition = null;

        // Handle en passant capture
        if (moveType == MoveType.EnPassant)
        {
            var capturedPawnRank = piece.Color == Color.White ? to.Rank - 1 : to.Rank + 1;
            capturedPosition = new Position(to.File, capturedPawnRank);
            game.Board.RemovePiece(capturedPosition);
            game.Board.MovePiece(from, to);
        }
        // Handle castling
        else if (moveType is MoveType.KingSideCastling or MoveType.QueenSideCastling)
        {
            game.Board.MovePiece(from, to);

            if (moveType == MoveType.KingSideCastling)
            {
                var rookFrom = new Position(7, from.Rank);
                var rookTo = new Position(5, from.Rank);
                game.Board.MovePiece(rookFrom, rookTo);
            }
            else
            {
                var rookFrom = new Position(0, from.Rank);
                var rookTo = new Position(3, from.Rank);
                game.Board.MovePiece(rookFrom, rookTo);
            }
        }
        // Normal move or capture
        else
        {
            if (!game.Board.IsEmpty(to))
                capturedPosition = to;
            game.Board.MovePiece(from, to);
        }

        // Update en passant target
        if (piece.Type == PieceType.Pawn && Math.Abs(to.Rank - from.Rank) == 2)
        {
            var epRank = (from.Rank + to.Rank) / 2;
            game.Board.EnPassantTarget = new Position(from.File, epRank);
        }
        else
        {
            game.Board.EnPassantTarget = null;
        }

        return capturedPosition;
    }

    private GameStatus DetermineGameStatus(Game game)
    {
        // Check for checkmate
        if (_checkDetection.IsCheckmate(game, game.CurrentTurn))
            return GameStatus.Checkmate;

        // Check for stalemate
        if (_checkDetection.IsStalemate(game, game.CurrentTurn))
            return GameStatus.Stalemate;

        // Check for draw conditions
        if (IsDraw(game))
            return GameStatus.Draw;

        // Check if current player is in check
        if (_checkDetection.IsInCheck(game, game.CurrentTurn))
            return GameStatus.Check;

        return GameStatus.InProgress;
    }

    public bool IsDraw(Game game)
    {
        return GetDrawReason(game) is not null;
    }

    public string? GetDrawReason(Game game)
    {
        // 50-move rule
        if (game.HalfMoveClock >= 100) // 50 moves = 100 half-moves
            return "Draw by 50-move rule.";

        // Threefold repetition
        var currentPosition = game.Board.GetPositionHash();
        var count = game.PositionHistory.Count(h => h == currentPosition);
        if (count >= 3)
            return "Draw by threefold repetition.";

        // Insufficient material
        if (IsInsufficientMaterial(game))
            return "Draw by insufficient material.";

        return null;
    }

    private static bool IsInsufficientMaterial(Game game)
    {
        var whitePieces = game.Board.GetPieces(Color.White).ToList();
        var blackPieces = game.Board.GetPieces(Color.Black).ToList();

        // King vs King
        if (whitePieces.Count == 1 && blackPieces.Count == 1)
            return true;

        // King + Bishop vs King or King + Knight vs King
        if (whitePieces.Count == 1 && blackPieces.Count == 2)
        {
            var minorPiece = blackPieces.FirstOrDefault(p => p.Piece.Type is PieceType.Bishop or PieceType.Knight);
            if (minorPiece.Piece is not null)
                return true;
        }
        if (blackPieces.Count == 1 && whitePieces.Count == 2)
        {
            var minorPiece = whitePieces.FirstOrDefault(p => p.Piece.Type is PieceType.Bishop or PieceType.Knight);
            if (minorPiece.Piece is not null)
                return true;
        }

        // King + Bishop vs King + Bishop (same color bishops)
        if (whitePieces.Count == 2 && blackPieces.Count == 2)
        {
            var whiteBishop = whitePieces.FirstOrDefault(p => p.Piece.Type == PieceType.Bishop);
            var blackBishop = blackPieces.FirstOrDefault(p => p.Piece.Type == PieceType.Bishop);

            if (whiteBishop.Piece is not null && blackBishop.Piece is not null)
            {
                var whiteOnLight = (whiteBishop.Position.File + whiteBishop.Position.Rank) % 2 == 0;
                var blackOnLight = (blackBishop.Position.File + blackBishop.Position.Rank) % 2 == 0;
                if (whiteOnLight == blackOnLight)
                    return true;
            }
        }

        return false;
    }
}
