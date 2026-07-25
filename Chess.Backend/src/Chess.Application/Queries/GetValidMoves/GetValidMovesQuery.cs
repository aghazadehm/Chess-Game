using Chess.Domain.ValueObjects;
using MediatR;

namespace Chess.Application.Queries.GetValidMoves;

public record GetValidMovesQuery : IRequest<GetValidMovesResult>
{
    public Guid GameId { get; init; }
    public Position From { get; init; } = null!;
}

public record GetValidMovesResult
{
    public List<string> ValidMoves { get; init; } = [];
}
