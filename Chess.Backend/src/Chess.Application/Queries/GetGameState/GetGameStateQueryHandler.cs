using Chess.Application.DTOs;
using Chess.Application.Interfaces;
using Chess.Domain.Aggregates.BoardAggregate;
using MediatR;

namespace Chess.Application.Queries.GetGameState;

public class GetGameStateQueryHandler : IRequestHandler<GetGameStateQuery, GameStateDto?>
{
    private readonly IGameRepository _gameRepository;

    public GetGameStateQueryHandler(IGameRepository gameRepository)
    {
        _gameRepository = gameRepository;
    }

    public Task<GameStateDto?> Handle(GetGameStateQuery request, CancellationToken cancellationToken)
    {
        var game = _gameRepository.GetById(request.GameId);
        if (game is null) return Task.FromResult<GameStateDto?>(null);

        var dto = new GameStateDto
        {
            GameId = game.Id,
            Status = game.Status,
            CurrentTurn = game.CurrentTurn,
            FullMoveNumber = game.FullMoveNumber,
            ResultDescription = game.ResultDescription,
            DrawOfferBy = game.DrawOfferBy,
            Board = MapBoard(game.Board),
            MoveHistory = game.MoveHistory.Select(m => new MoveDto
            {
                From = m.From.ToAlgebraic(),
                To = m.To.ToAlgebraic(),
                MoveType = m.MoveType,
                PromotionPiece = m.PromotionPiece
            }).ToList()
        };

        return Task.FromResult<GameStateDto?>(dto);
    }

    private static BoardDto MapBoard(Domain.Aggregates.BoardAggregate.Board board)
    {
        var squares = new List<SquareDto>();
        foreach (var pos in Domain.ValueObjects.Position.All)
        {
            var piece = board.GetPiece(pos);
            squares.Add(new SquareDto
            {
                File = pos.File,
                Rank = pos.Rank,
                Algebraic = pos.ToAlgebraic(),
                Piece = piece is null ? null : new PieceDto
                {
                    Type = piece.Type,
                    Color = piece.Color
                }
            });
        }
        return new BoardDto { Squares = squares };
    }
}
