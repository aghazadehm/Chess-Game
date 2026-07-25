using Chess.Application.Interfaces;
using Chess.Domain.Aggregates.BoardAggregate;
using MediatR;

namespace Chess.Application.Commands.CreateGame;

public class CreateGameCommandHandler : IRequestHandler<CreateGameCommand, CreateGameResult>
{
    private readonly IGameRepository _gameRepository;

    public CreateGameCommandHandler(IGameRepository gameRepository)
    {
        _gameRepository = gameRepository;
    }

    public Task<CreateGameResult> Handle(CreateGameCommand request, CancellationToken cancellationToken)
    {
        var game = Game.Create();
        _gameRepository.Add(game);

        return Task.FromResult(new CreateGameResult
        {
            GameId = game.Id,
            WhitePlayerName = request.WhitePlayerName,
            BlackPlayerName = request.BlackPlayerName,
            CreatedAt = game.CreatedAt
        });
    }
}
