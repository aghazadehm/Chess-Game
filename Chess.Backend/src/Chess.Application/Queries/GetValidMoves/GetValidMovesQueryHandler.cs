using Chess.Application.Interfaces;
using Chess.Domain.Services;
using MediatR;

namespace Chess.Application.Queries.GetValidMoves;

public class GetValidMovesQueryHandler : IRequestHandler<GetValidMovesQuery, GetValidMovesResult>
{
    private readonly IGameRepository _gameRepository;
    private readonly IMoveValidationService _moveValidationService;

    public GetValidMovesQueryHandler(IGameRepository gameRepository, IMoveValidationService moveValidationService)
    {
        _gameRepository = gameRepository;
        _moveValidationService = moveValidationService;
    }

    public Task<GetValidMovesResult> Handle(GetValidMovesQuery request, CancellationToken cancellationToken)
    {
        var game = _gameRepository.GetById(request.GameId);
        if (game is null)
            return Task.FromResult(new GetValidMovesResult());

        var legalMoves = _moveValidationService.GetLegalMoves(game, request.From);
        var result = new GetValidMovesResult
        {
            ValidMoves = legalMoves.Select(m => m.ToAlgebraic()).ToList()
        };

        return Task.FromResult(result);
    }
}
