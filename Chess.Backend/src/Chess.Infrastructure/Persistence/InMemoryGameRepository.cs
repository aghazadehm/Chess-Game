using Chess.Application.Interfaces;
using Chess.Domain.Aggregates.BoardAggregate;

namespace Chess.Infrastructure.Persistence;

/// <summary>
/// In-memory game repository for current implementation.
/// Can be replaced with EF Core or other persistence in the future.
/// </summary>
public class InMemoryGameRepository : IGameRepository
{
    private readonly Dictionary<Guid, Game> _games = new();

    public Game? GetById(Guid id)
    {
        _games.TryGetValue(id, out var game);
        return game;
    }

    public void Add(Game game)
    {
        _games[game.Id] = game;
    }

    public void Update(Game game)
    {
        if (_games.ContainsKey(game.Id))
            _games[game.Id] = game;
        else
            _games.Add(game.Id, game);
    }

    public void Remove(Guid id)
    {
        _games.Remove(id);
    }

    public IEnumerable<Game> GetAll()
    {
        return _games.Values;
    }
}
