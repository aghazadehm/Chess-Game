using Chess.Domain.Enums;

namespace Chess.Application.DTOs;

public class GameStateDto
{
    public Guid GameId { get; set; }
    public GameStatus Status { get; set; }
    public Color CurrentTurn { get; set; }
    public int FullMoveNumber { get; set; }
    public string? ResultDescription { get; set; }
    /// <summary>Color that currently has a draw offer pending, or null.</summary>
    public Color? DrawOfferBy { get; set; }
    public BoardDto Board { get; set; } = null!;
    public List<MoveDto> MoveHistory { get; set; } = [];
}

public class BoardDto
{
    public List<SquareDto> Squares { get; set; } = [];
}

public class SquareDto
{
    public int File { get; set; }
    public int Rank { get; set; }
    public string Algebraic { get; set; } = null!;
    public PieceDto? Piece { get; set; }
}

public class PieceDto
{
    public PieceType Type { get; set; }
    public Color Color { get; set; }
    public string Symbol => GetSymbol();

    private string GetSymbol() => (Type, Color) switch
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
}

public class MoveDto
{
    public string From { get; set; } = null!;
    public string To { get; set; } = null!;
    public MoveType MoveType { get; set; }
    public PieceType? PromotionPiece { get; set; }
}

public class GameHistoryDto
{
    public Guid GameId { get; set; }
    public List<MoveDto> Moves { get; set; } = [];
}
