using ApplicationCore.Commons.Repository;
using ApplicationCore.Commons.Specification;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.EF.Repositories;

/// Repozytorium wylacznie sledzi zmiany w kontekscie - nie zapisuje ich.
/// Zatwierdzenie nalezy do Unit of Work (IUniversityUnitOfWork.SaveChangesAsync),
/// dzieki czemu kilka operacji na roznych repozytoriach trafia do bazy jako jedna transakcja.
///
/// Metody mutujace sa synchroniczne swiadomie: Add/Update/Remove w EF Core operuja
/// tylko na change trackerze w pamieci i nie maja wariantow asynchronicznych.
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
        return entity;
    }

    public void RemoveById(K id)
    {
        var entity = _set.Find(id);
        if (entity != null) _set.Remove(entity);
    }

    public void Update(K id, T entity)
    {
        // Encja pobrana wczesniej przez FindByIdAsync jest juz sledzona - wtedy
        // wystarczy sam SaveChanges. Update() dokladamy tylko dla encji odlaczonych.
        if (_db.Entry(entity).State == EntityState.Detached)
            _set.Update(entity);
    }

    public IEnumerable<T> FindBySpecification(ISpecification<T>? specification = null) =>
        specification is null
            ? _set.AsEnumerable()
            : EfSpecificationEvaluator<T>.GetQuery(_set.AsQueryable(), specification).AsEnumerable();
}
