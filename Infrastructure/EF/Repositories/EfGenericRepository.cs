using ApplicationCore.Commons.Repository;
using ApplicationCore.Commons.Specification;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.EF.Repositories;

public class EfGenericRepository<T, K> : IGenericRepository<T, K>
    where T : class, IIdentity<K>
    where K : IComparable<K>
{
    protected readonly UniversityDbContext _db;
    protected readonly DbSet<T> _set;

    public EfGenericRepository(UniversityDbContext db)
    {
        _db = db;
        _set = db.Set<T>();
    }

    public async Task<T?> FindByIdAsync(K id) => await _set.FindAsync(id);
    public async Task<List<T>> FindAllAsync() => await _set.ToListAsync();
    public T? FindById(K id) => _set.Find(id);
    public List<T> FindAll() => _set.ToList();

    public T Add(T entity)
    {
        _set.Add(entity);
        _db.SaveChanges();
        return entity;
    }

    public void RemoveById(K id)
    {
        var entity = _set.Find(id);
        if (entity != null) { _set.Remove(entity); _db.SaveChanges(); }
    }

    public void Update(K id, T entity)
    {
        _set.Update(entity);
        _db.SaveChanges();
    }

    public IEnumerable<T> FindBySpecification(ISpecification<T>? specification = null) =>
        _set.AsEnumerable();
}
