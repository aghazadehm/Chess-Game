using Chess.Application.DTOs;
using MediatR;

namespace Chess.Application.Queries.GetGameState;

public record GetGameStateQuery : IRequest<GameStateDto?>
{
    public Guid GameId { get; init; }
}
