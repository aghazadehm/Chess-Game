using Chess.Domain.Aggregates.BoardAggregate;
using Chess.Domain.Enums;

namespace Chess.Domain.Services;

/// <summary>
/// Detects check, checkmate, and stalemate conditions.
/// </summary>
public interface ICheckDetectionService
{
    bool IsInCheck(Game game, Color color);
    bool IsCheckmate(Game game, Color color);
    bool IsStalemate(Game game, Color color);
}
