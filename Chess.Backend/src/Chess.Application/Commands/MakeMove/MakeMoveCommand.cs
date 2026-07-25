using Chess.Domain.Enums;
using Chess.Domain.ValueObjects;
using MediatR;

namespace Chess.Application.Commands.MakeMove;

public record MakeMoveCommand : IRequest<MakeMoveResult>
{
    public Guid GameId { get; init; }
    public Position From { get; init; } = null!;
    public Position To { get; init; } = null!;
    public PieceType? PromotionPiece { get; init; }
}

public record MakeMoveResult
{
    public bool Success { get; init; }
    public string? ErrorMessage { get; init; }
    public GameStatus GameStatus { get; init; }
    public bool IsCheck { get; init; }
    public string? ResultDescription { get; init; }
}
