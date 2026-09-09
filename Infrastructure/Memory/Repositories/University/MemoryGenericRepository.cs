using System.Collections.Concurrent;
using ApplicationCore.Commons;
using ApplicationCore.Commons.Repository;
using ApplicationCore.Commons.Specification;
using ApplicationCore.Models.University;

namespace Infrastructure.Memory.Repositories.University;

/// Repozytorium encji dziekanatu trzymane w pamieci (Lab 2, zadanie 4).
///
/// Ta sama umowa co w wariancie EF: metody mutujace nie "zapisuja" niczego
/// trwale, a UnitOfWork.SaveChangesAsync jest no-opem. Dzieki temu serwisy
/// dzialaja identycznie na obu implementacjach.
///
/// Nazwa nie koliduje z MemoryGenericRepository&lt;T, K&gt; obslugujacym quiz
/// z Laboratorium 1 - to inny typ, o innej liczbie parametrow generycznych.
public class MemoryGenericRepository<T> : IGenericRepositoryAsync<T> where T : EntityBase
{
    private readonly ConcurrentDictionary<Guid, T> _data = new();

    public Task<T?> FindByIdAsync(Guid id) =>
        Task.FromResult(_data.TryGetValue(id, out var entity) ? entity : null);

    public Task<IReadOnlyList<T>> FindAllAsync() =>
        Task.FromResult<IReadOnlyList<T>>(_data.Values.ToList());

    public Task<PagedResult<T>> FindPagedAsync(int page, int pageSize)
    {
        if (page < 1) page = 1;
        if (pageSize < 1) pageSize = 10;

        var all = _data.Values.ToList();
        var items = all.Skip((page - 1) * pageSize).Take(pageSize).ToList();

        return Task.FromResult(new PagedResult<T>(items, all.Count, page, pageSize));
    }

    public Task<T> AddAsync(T entity)
    {
        if (entity.Id == Guid.Empty) entity.Id = Guid.NewGuid();
        _data[entity.Id] = entity;
        return Task.FromResult(entity);
    }

    public Task<T> UpdateAsync(T entity)
    {
        _data[entity.Id] = entity;
        return Task.FromResult(entity);
    }

    public Task<bool> RemoveByIdAsync(Guid id) => Task.FromResult(_data.TryRemove(id, out _));

    public IEnumerable<T> FindBySpecification(ISpecification<T>? specification = null) =>
        specification is null
            ? _data.Values
            : MemorySpecificationEvaluator<T>.GetQuery(_data.Values.AsQueryable(), specification);
}
