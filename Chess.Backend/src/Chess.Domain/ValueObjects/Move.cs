using Chess.Domain.Enums;

namespace Chess.Domain.ValueObjects;

/// <summary>
/// Represents a chess move from one position to another.
/// </summary>
public sealed record Move
{
    public Position From { get; }
    public Position To { get; }
    public MoveType MoveType { get; }
    public PieceType? PromotionPiece { get; }

    public Move(Position from, Position to, MoveType moveType = MoveType.Normal, PieceType? promotionPiece = null)
    {
        From = from;
        To = to;
        MoveType = moveType;
        PromotionPiece = promotionPiece;
    }
}
