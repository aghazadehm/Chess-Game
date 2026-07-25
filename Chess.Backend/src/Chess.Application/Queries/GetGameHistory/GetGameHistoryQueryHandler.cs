using Chess.Application.DTOs;
using Chess.Application.Interfaces;
using MediatR;

namespace Chess.Application.Queries.GetGameHistory;

public class GetGameHistoryQueryHandler : IRequestHandler<GetGameHistoryQuery, GameHistoryDto?>
{
    private readonly IGameRepository _gameRepository;

    public GetGameHistoryQueryHandler(IGameRepository gameRepository)
    {
        _gameRepository = gameRepository;
    }

    public Task<GameHistoryDto?> Handle(GetGameHistoryQuery request, CancellationToken cancellationToken)
    {
        var game = _gameRepository.GetById(request.GameId);
        if (game is null) return Task.FromResult<GameHistoryDto?>(null);

        var dto = new GameHistoryDto
        {
            GameId = game.Id,
            Moves = game.MoveHistory.Select(m => new MoveDto
            {
                From = m.From.ToAlgebraic(),
                To = m.To.ToAlgebraic(),
                MoveType = m.MoveType,
                PromotionPiece = m.PromotionPiece
            }).ToList()
        };

        return Task.FromResult<GameHistoryDto?>(dto);
    }
}
