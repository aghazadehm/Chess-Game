using Chess.Application.Interfaces;
using Chess.Domain.Aggregates.BoardAggregate;
using Chess.Domain.Enums;
using MediatR;

namespace Chess.Application.Commands.ResignGame;

public class ResignGameCommandHandler : IRequestHandler<ResignGameCommand, ResignGameResult>
{
    private readonly IGameRepository _gameRepository;

    public ResignGameCommandHandler(IGameRepository gameRepository)
    {
        _gameRepository = gameRepository;
    }

    public Task<ResignGameResult> Handle(ResignGameCommand request, CancellationToken cancellationToken)
    {
        var game = _gameRepository.GetById(request.GameId);
        if (game is null)
            return Task.FromResult(new ResignGameResult
            {
                Success = false,
                ErrorMessage = "Game not found."
            });

        game.Resign(request.ResigningColor);
        _gameRepository.Update(game);

        return Task.FromResult(new ResignGameResult
        {
            Success = true,
            ResultDescription = game.ResultDescription
        });
    }
}
