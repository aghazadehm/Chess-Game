using Chess.Application.DTOs;
using MediatR;

namespace Chess.Application.Queries.GetGameHistory;

public record GetGameHistoryQuery : IRequest<GameHistoryDto?>
{
    public Guid GameId { get; init; }
}
