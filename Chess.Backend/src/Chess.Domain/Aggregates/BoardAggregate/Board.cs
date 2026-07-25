using Chess.Domain.Entities.Pieces;
using Chess.Domain.Enums;
using Chess.Domain.ValueObjects;

namespace Chess.Domain.Aggregates.BoardAggregate;

/// <summary>
/// Represents the chess board with all 64 squares.
/// </summary>
public sealed class Board
{
    private readonly Square[,] _squares = new Square[8, 8];

    /// <summary>
    /// Position of a pawn that can be captured en passant, or null.
    /// This is the square behind the pawn that just moved two squares.
    /// </summary>
    public Position? EnPassantTarget { get; set; }

    public Board()
    {
        InitializeEmptyBoard();
    }

    private void InitializeEmptyBoard()
    {
        for (var rank = 0; rank < 8; rank++)
            for (var file = 0; file < 8; file++)
                _squares[rank, file] = new Square(new Position(file, rank));
    }

    /// <summary>
    /// Create a new board with standard chess starting position.
    /// </summary>
    public static Board CreateInitialPosition()
    {
        var board = new Board();

        // Place pawns
        for (var file = 0; file < 8; file++)
        {
            board.SetPiece(new Position(file, 1), new Pawn(Color.White));
            board.SetPiece(new Position(file, 6), new Pawn(Color.Black));
        }

        // Place major pieces (White on rank 0, Black on rank 7)
        var backRankOrder = new[] { PieceType.Rook, PieceType.Knight, PieceType.Bishop,
            PieceType.Queen, PieceType.King, PieceType.Bishop, PieceType.Knight, PieceType.Rook };

        for (var file = 0; file < 8; file++)
        {
            board.SetPiece(new Position(file, 0), PieceFactory.Create(backRankOrder[file], Color.White));
            board.SetPiece(new Position(file, 7), PieceFactory.Create(backRankOrder[file], Color.Black));
        }

        return board;
    }

    public Square GetSquare(Position pos) => _squares[pos.Rank, pos.File];

    public Piece? GetPiece(Position pos) => _squares[pos.Rank, pos.File].Piece;

    public void SetPiece(Position pos, Piece piece) => _squares[pos.Rank, pos.File].PlacePiece(piece);

    public Piece? RemovePiece(Position pos) => _squares[pos.Rank, pos.File].RemovePiece();

    public bool IsEmpty(Position pos) => _squares[pos.Rank, pos.File].IsEmpty;

    public void MovePiece(Position from, Position to)
    {
        var piece = GetPiece(from)!;
        RemovePiece(from);
        SetPiece(to, piece);
        piece.MarkAsMoved();
    }

    /// <summary>
    /// Check if a given position is on the board.
    /// </summary>
    public static bool IsValidPosition(int file, int rank) =>
        file is >= 0 and <= 7 && rank is >= 0 and <= 7;

    /// <summary>
    /// Find the position of a specific piece type for a given color.
    /// </summary>
    public Position? FindPiece(Color color, PieceType type)
    {
        foreach (var pos in Position.All)
        {
            var piece = GetPiece(pos);
            if (piece is not null && piece.Color == color && piece.Type == type)
                return pos;
        }
        return null;
    }

    /// <summary>
    /// Get all pieces of a given color.
    /// </summary>
    public IEnumerable<(Position Position, Piece Piece)> GetPieces(Color color)
    {
        foreach (var pos in Position.All)
        {
            var piece = GetPiece(pos);
            if (piece is not null && piece.Color == color)
                yield return (pos, piece);
        }
    }

    /// <summary>
    /// Create a deep copy of the board.
    /// </summary>
    public Board Clone()
    {
        var clone = new Board();
        foreach (var pos in Position.All)
        {
            clone.SetPiece(pos, GetPiece(pos)?.Clone()!);
        }
        clone.EnPassantTarget = EnPassantTarget;
        return clone;
    }

    /// <summary>
    /// Check if any piece of the given color attacks the given position.
    /// </summary>
    public bool IsAttackedBy(Position position, Color attackingColor)
    {
        foreach (var pos in Position.All)
        {
            var piece = GetPiece(pos);
            if (piece is null || piece.Color != attackingColor) continue;

            // For pawns, we need to check diagonal attacks specifically
            if (piece.Type == PieceType.Pawn)
            {
                var direction = piece.Color == Color.White ? 1 : -1;
                if (pos.File - 1 == position.File && pos.Rank + direction == position.Rank)
                    return true;
                if (pos.File + 1 == position.File && pos.Rank + direction == position.Rank)
                    return true;
                continue;
            }

            // For kings, check adjacent squares (but not castling)
            if (piece.Type == PieceType.King)
            {
                var fileDiff = Math.Abs(pos.File - position.File);
                var rankDiff = Math.Abs(pos.Rank - position.Rank);
                if (fileDiff <= 1 && rankDiff <= 1 && (fileDiff + rankDiff > 0))
                    return true;
                continue;
            }

            if (piece.CanMoveTo(this, pos, position))
                return true;
        }

        return false;
    }

    /// <summary>
    /// Get a hash representing the current board position (for repetition detection).
    /// </summary>
    public string GetPositionHash()
    {
        var sb = new System.Text.StringBuilder();
        foreach (var pos in Position.All)
        {
            var piece = GetPiece(pos);
            if (piece is null)
                sb.Append("--");
            else
                sb.Append($"{(piece.Color == Color.White ? "W" : "B")}{piece.Type}");
        }
        return sb.ToString();
    }

    /// <summary>
    /// Check if the king of the given color is in check.
    /// </summary>
    public bool IsInCheck(Color color)
    {
        var kingPos = FindPiece(color, PieceType.King);
        if (kingPos is null) return false;

        var opponent = color == Color.White ? Color.Black : Color.White;
        return IsAttackedBy(kingPos, opponent);
    }
}
