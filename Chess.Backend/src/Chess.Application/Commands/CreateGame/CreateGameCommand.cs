using MediatR;

namespace Chess.Application.Commands.CreateGame;

public record CreateGameCommand : IRequest<CreateGameResult>
{
    public string WhitePlayerName { get; init; } = "White";
    public string BlackPlayerName { get; init; } = "Black";
}

public record CreateGameResult
{
    public Guid GameId { get; init; }
    public string WhitePlayerName { get; init; } = null!;
    public string BlackPlayerName { get; init; } = null!;
    public DateTime CreatedAt { get; init; }
}
