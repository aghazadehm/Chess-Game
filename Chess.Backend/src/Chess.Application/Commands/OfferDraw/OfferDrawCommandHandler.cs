using Chess.Application.Interfaces;
using Chess.Domain.Aggregates.BoardAggregate;
using Chess.Domain.Enums;
using MediatR;

namespace Chess.Application.Commands.OfferDraw;

public class OfferDrawCommandHandler : IRequestHandler<OfferDrawCommand, OfferDrawResult>
{
    private readonly IGameRepository _gameRepository;

    public OfferDrawCommandHandler(IGameRepository gameRepository)
    {
        _gameRepository = gameRepository;
    }

    public Task<OfferDrawResult> Handle(OfferDrawCommand request, CancellationToken cancellationToken)
    {
        var game = _gameRepository.GetById(request.GameId);
        if (game is null)
            return Task.FromResult(new OfferDrawResult
            {
                Success = false,
                ErrorMessage = "Game not found."
            });

        if (game.Status is GameStatus.Checkmate or GameStatus.Stalemate
            or GameStatus.Draw or GameStatus.Resigned)
        {
            return Task.FromResult(new OfferDrawResult
            {
                Success = false,
                ErrorMessage = "Game is already finished."
            });
        }

        switch (request.Action)
        {
            case DrawAction.Offer:
                game.OfferDraw(request.Color);
                return Task.FromResult(new OfferDrawResult
                {
                    Success = true,
                    DrawOfferBy = game.DrawOfferBy,
                    ResultDescription = $"{(request.Color == Color.White ? "White" : "Black")} offers a draw."
                });

            case DrawAction.Accept:
                if (!game.AcceptDraw(request.Color))
                {
                    return Task.FromResult(new OfferDrawResult
                    {
                        Success = false,
                        ErrorMessage = "No draw offer from the opponent to accept."
                    });
                }
                _gameRepository.Update(game);
                return Task.FromResult(new OfferDrawResult
                {
                    Success = true,
                    ResultDescription = game.ResultDescription
                });

            case DrawAction.Decline:
                game.DeclineDraw();
                _gameRepository.Update(game);
                return Task.FromResult(new OfferDrawResult
                {
                    Success = true,
                    DrawOfferBy = game.DrawOfferBy,
                    ResultDescription = "Draw offer declined."
                });

            default:
                return Task.FromResult(new OfferDrawResult
                {
                    Success = false,
                    ErrorMessage = "Unknown draw action."
                });
        }
    }
}
