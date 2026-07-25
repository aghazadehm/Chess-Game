using Chess.Domain.Enums;

namespace Chess.Domain.ValueObjects;

/// <summary>
/// Result of attempting to make a move.
/// </summary>
public sealed record MoveResult
{
    public bool Success { get; }
    public string? ErrorMessage { get; }
    public GameStatus NewGameStatus { get; }
    public bool IsCheck { get; }
    public Move? ExecutedMove { get; }
    public Position? CapturedPosition { get; }

    private MoveResult(bool success, string? errorMessage, GameStatus newGameStatus,
        bool isCheck, Move? executedMove, Position? capturedPosition)
    {
        Success = success;
        ErrorMessage = errorMessage;
        NewGameStatus = newGameStatus;
        IsCheck = isCheck;
        ExecutedMove = executedMove;
        CapturedPosition = capturedPosition;
    }

    public static MoveResult Successful(Move move, GameStatus newStatus, bool isCheck, Position? capturedPosition = null)
        => new(true, null, newStatus, isCheck, move, capturedPosition);

    public static MoveResult Failed(string errorMessage)
        => new(false, errorMessage, GameStatus.InProgress, false, null, null);
}
