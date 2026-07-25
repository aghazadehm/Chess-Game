namespace Chess.Domain.Enums;

public enum GameStatus
{
    NotStarted,
    InProgress,
    Check,
    Checkmate,
    Stalemate,
    Draw,
    Resigned,
    TimeOut
}
