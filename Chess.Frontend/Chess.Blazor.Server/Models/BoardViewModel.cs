using Chess.Domain.Enums;

namespace Chess.Blazor.Server.Models;

/// <summary>
/// Represents a square on the board for UI display.
/// </summary>
public class SquareViewModel
{
    public int File { get; set; }
    public int Rank { get; set; }
    public string Algebraic { get; set; } = null!;
    public PieceViewModel? Piece { get; set; }

    /// <summary>
    /// True if this square is currently a valid move target (highlighted).
    /// </summary>
    public bool IsValidMoveTarget { get; set; }

    /// <summary>
    /// True if this square is currently selected.
    /// </summary>
    public bool IsSelected { get; set; }

    /// <summary>
    /// True if the king on this square is in check.
    /// </summary>
    public bool IsCheck { get; set; }

    /// <summary>
    /// Light or dark square color.
    /// </summary>
    public bool IsLightSquare => (File + Rank) % 2 == 1;
}

public class PieceViewModel
{
    public PieceType Type { get; set; }
    public Color Color { get; set; }

    public string Symbol => (Type, Color) switch
    {
        (PieceType.Pawn, Color.White) => "♙",
        (PieceType.Rook, Color.White) => "♖",
        (PieceType.Knight, Color.White) => "♘",
        (PieceType.Bishop, Color.White) => "♗",
        (PieceType.Queen, Color.White) => "♕",
        (PieceType.King, Color.White) => "♔",
        (PieceType.Pawn, Color.Black) => "♟",
        (PieceType.Rook, Color.Black) => "♜",
        (PieceType.Knight, Color.Black) => "♞",
        (PieceType.Bishop, Color.Black) => "♝",
        (PieceType.Queen, Color.Black) => "♛",
        (PieceType.King, Color.Black) => "♚",
        _ => "?"
    };

    public string CssClass => $"{Color.ToString().ToLower()}-{Type.ToString().ToLower()}";
}

public class BoardViewModel
{
    public List<SquareViewModel> Squares { get; set; } = [];

    /// <summary>
    /// Get a square by file/rank.
    /// </summary>
    public SquareViewModel GetSquare(int file, int rank)
    {
        return Squares.First(s => s.File == file && s.Rank == rank);
    }

    /// <summary>
    /// Get a square by algebraic notation.
    /// </summary>
    public SquareViewModel GetSquare(string algebraic)
    {
        return Squares.First(s => s.Algebraic == algebraic);
    }
}

public class MoveHistoryEntry
{
    public int MoveNumber { get; set; }
    public string WhiteMove { get; set; } = null!;
    public string? BlackMove { get; set; }
}

public class GameInfoViewModel
{
    public GameStatus Status { get; set; }
    public Color CurrentTurn { get; set; }
    public int MoveNumber { get; set; }
    public string? ResultDescription { get; set; }
    public List<MoveHistoryEntry> MoveHistory { get; set; } = [];
    public List<string> CapturedWhitePieces { get; set; } = [];
    public List<string> CapturedBlackPieces { get; set; } = [];
}
