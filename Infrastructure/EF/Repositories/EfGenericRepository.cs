using ApplicationCore.Commons;
using ApplicationCore.Commons.Repository;
using ApplicationCore.Commons.Specification;
using ApplicationCore.Models.University;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.EF.Repositories;

/// Repozytorium wylacznie sledzi zmiany w kontekscie - nie zapisuje ich.
/// Zatwierdzenie nalezy do Unit of Work (IUniversityUnitOfWork.SaveChangesAsync),
/// dzieki czemu kilka operacji na roznych repozytoriach trafia do bazy razem.
public class EfGenericRepository<T> : IGenericRepositoryAsync<T> where T : EntityBase
{
    protected readonly UniversityDbContext _db;
    protected readonly DbSet<T> _set;

    public EfGenericRepository(UniversityDbContext db)
    {
        _db = db;
        _set = db.Set<T>();
    }

    public async Task<T?> FindByIdAsync(Guid id) => await _set.FindAsync(id);

    public async Task<IReadOnlyList<T>> FindAllAsync() => await _set.ToListAsync();

    public async Task<PagedResult<T>> FindPagedAsync(int page, int pageSize)
    {
        if (page < 1) page = 1;
        if (pageSize < 1) pageSize = 10;

        var total = await _set.CountAsync();
        var items = await _set.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();

        return new PagedResult<T>(items, total, page, pageSize);
    }

    public Task<T> AddAsync(T entity)
    {
        _set.Add(entity);
        return Task.FromResult(entity);
    }

    public Task<T> UpdateAsync(T entity)
    {
        // Encja pobrana wczesniej przez FindByIdAsync jest juz sledzona - wtedy
        // wystarczy sam SaveChanges. Update() dokladamy tylko dla encji odlaczonych.
        if (_db.Entry(entity).State == EntityState.Detached)
            _set.Update(entity);

        return Task.FromResult(entity);
    }

    public async Task<bool> RemoveByIdAsync(Guid id)
    {
        var entity = await _set.FindAsync(id);
        if (entity is null) return false;

        _set.Remove(entity);
        return true;
    }

    public IEnumerable<T> FindBySpecification(ISpecification<T>? specification = null) =>
        specification is null
            ? _set.AsEnumerable()
            : EfSpecificationEvaluator<T>.GetQuery(_set.AsQueryable(), specification).AsEnumerable();
}
