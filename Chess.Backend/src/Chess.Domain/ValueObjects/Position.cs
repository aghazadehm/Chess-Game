namespace Chess.Domain.ValueObjects;

/// <summary>
/// Represents a position on the chess board (file/rank) or (column/row).
/// File: a-h (0-7), Rank: 1-8 (0-7 internally).
/// </summary>
public sealed record Position
{
    public int File { get; }
    public int Rank { get; }

    public Position(int file, int rank)
    {
        if (file is < 0 or > 7)
            throw new ArgumentOutOfRangeException(nameof(file), "File must be between 0 and 7.");
        if (rank is < 0 or > 7)
            throw new ArgumentOutOfRangeException(nameof(rank), "Rank must be between 0 and 7.");

        File = file;
        Rank = rank;
    }

    /// <summary>
    /// Create a Position from algebraic notation (e.g., "e4").
    /// </summary>
    public static Position FromAlgebraic(string notation)
    {
        if (string.IsNullOrWhiteSpace(notation) || notation.Length != 2)
            throw new ArgumentException("Invalid algebraic notation.", nameof(notation));

        var file = notation[0] - 'a';
        var rank = notation[1] - '1';

        return new Position(file, rank);
    }

    /// <summary>
    /// Returns algebraic notation (e.g., "e4").
    /// </summary>
    public string ToAlgebraic() => $"{(char)('a' + File)}{Rank + 1}";

    public override string ToString() => ToAlgebraic();

    /// <summary>
    /// Get all positions on the board.
    /// </summary>
    public static readonly Position[] All = [.. GetAllPositions()];

    private static IEnumerable<Position> GetAllPositions()
    {
        for (var rank = 0; rank < 8; rank++)
            for (var file = 0; file < 8; file++)
                yield return new Position(file, rank);
    }
}
