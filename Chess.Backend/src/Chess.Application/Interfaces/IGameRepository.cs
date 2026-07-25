using Chess.Domain.Aggregates.BoardAggregate;

namespace Chess.Application.Interfaces;

/// <summary>
/// Repository interface for game persistence.
/// </summary>
public interface IGameRepository
{
    Game? GetById(Guid id);
    void Add(Game game);
    void Update(Game game);
    void Remove(Guid id);
    IEnumerable<Game> GetAll();
}
