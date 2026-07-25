using Chess.Domain.Aggregates.BoardAggregate;
using Chess.Domain.Enums;
using Chess.Domain.Services;

namespace Chess.Domain.Rules;

public class CheckDetectionService : ICheckDetectionService
{
    private readonly IMoveValidationService _moveValidation;

    public CheckDetectionService(IMoveValidationService moveValidation)
    {
        _moveValidation = moveValidation;
    }

    public bool IsInCheck(Game game, Color color)
    {
        return game.Board.IsInCheck(color);
    }

    public bool IsCheckmate(Game game, Color color)
    {
        return IsInCheck(game, color) && !_moveValidation.HasLegalMoves(game, color);
    }

    public bool IsStalemate(Game game, Color color)
    {
        return !IsInCheck(game, color) && !_moveValidation.HasLegalMoves(game, color);
    }
}
