using Chess.Domain.Enums;
using MediatR;

namespace Chess.Application.Commands.ResignGame;

public record ResignGameCommand : IRequest<ResignGameResult>
{
    public Guid GameId { get; init; }
    public Color ResigningColor { get; init; }
}

public record ResignGameResult
{
    public bool Success { get; init; }
    public string? ErrorMessage { get; init; }
    public string? ResultDescription { get; init; }
}
