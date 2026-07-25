using Chess.Domain.Enums;
using Chess.Domain.ValueObjects;

namespace Chess.Domain.Interfaces;

/// <summary>
/// Interface for chess engine integration.
/// Designed for future AI/Engine support (e.g., Stockfish).
/// </summary>
public interface IChessEngine
{
    /// <summary>
    /// Get the best move for the given color using the engine.
    /// </summary>
    Move GetBestMove(Aggregates.BoardAggregate.Game game, Color engineColor);

    /// <summary>
    /// Evaluate the current position (positive = white advantage, negative = black advantage).
    /// </summary>
    int EvaluatePosition(Aggregates.BoardAggregate.Game game);
}
