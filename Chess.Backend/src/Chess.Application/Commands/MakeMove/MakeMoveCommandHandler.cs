using Chess.Application.DTOs;
using Chess.Application.Interfaces;
using Chess.Application.Queries.GetGameState;
using Chess.Domain.Aggregates.BoardAggregate;
using Chess.Domain.Enums;
using Chess.Domain.Services;
using Chess.Domain.ValueObjects;
using MediatR;

namespace Chess.Application.Commands.MakeMove;

public class MakeMoveCommandHandler : IRequestHandler<MakeMoveCommand, MakeMoveResult>
{
    private readonly IGameRepository _gameRepository;
    private readonly IGameRulesService _gameRulesService;

    public MakeMoveCommandHandler(IGameRepository gameRepository, IGameRulesService gameRulesService)
    {
        _gameRepository = gameRepository;
        _gameRulesService = gameRulesService;
    }

    public Task<MakeMoveResult> Handle(MakeMoveCommand request, CancellationToken cancellationToken)
    {
        var game = _gameRepository.GetById(request.GameId);
        if (game is null)
            return Task.FromResult(new MakeMoveResult
            {
                Success = false,
                ErrorMessage = "Game not found.",
                GameStatus = GameStatus.NotStarted
            });

        if (game.Status is GameStatus.Checkmate or GameStatus.Stalemate
            or GameStatus.Draw or GameStatus.Resigned)
        {
            return Task.FromResult(new MakeMoveResult
            {
                Success = false,
                ErrorMessage = $"Game is already finished: {game.Status}.",
                GameStatus = game.Status,
                ResultDescription = game.ResultDescription
            });
        }

        var result = _gameRulesService.MakeMove(game, request.From, request.To, request.PromotionPiece);

        if (result.Success)
        {
            // Update result description based on game end
            if (result.NewGameStatus == GameStatus.Checkmate)
            {
                var winner = game.CurrentTurn == Color.White ? Color.Black : Color.White; // Turn already switched, so opponent wins
                game.ResultDescription = $"{(winner == Color.White ? "White" : "Black")} wins by checkmate.";
                game.EndedAt = DateTime.UtcNow;
            }
            else if (result.NewGameStatus == GameStatus.Stalemate)
            {
                game.ResultDescription = "Draw by stalemate.";
                game.EndedAt = DateTime.UtcNow;
            }
            else if (result.NewGameStatus == GameStatus.Draw)
            {
                game.ResultDescription = _gameRulesService.GetDrawReason(game);
                game.EndedAt = DateTime.UtcNow;
            }

            _gameRepository.Update(game);
        }

        return Task.FromResult(new MakeMoveResult
        {
            Success = result.Success,
            ErrorMessage = result.ErrorMessage,
            GameStatus = result.NewGameStatus,
            IsCheck = result.IsCheck,
            ResultDescription = game.ResultDescription
        });
    }
}
