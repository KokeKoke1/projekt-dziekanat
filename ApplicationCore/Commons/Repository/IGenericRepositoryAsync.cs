using ApplicationCore.Commons.Specification;
using ApplicationCore.Models.University;

namespace ApplicationCore.Commons.Repository;

/// Generyczne repozytorium encji dziekanatu (Lab 2).
///
/// Wszystkie encje dziedzicza po EntityBase i maja klucz Guid, wiec kontrakt
/// nie potrzebuje drugiego parametru typu - inaczej niz starsze
/// IGenericRepository&lt;T, K&gt;, ktore obsluguje quiz z Laboratorium 1.
///
/// Metody mutujace sa asynchroniczne, ale SAME NIE ZAPISUJA do bazy - zmiany
/// zatwierdza IUniversityUnitOfWork.SaveChangesAsync(). Async wynika z tego,
/// ze implementacja moze potrzebowac odczytu (np. RemoveByIdAsync musi najpierw
/// odnalezc encje).
public interface IGenericRepositoryAsync<T> where T : EntityBase
{
    Task<T?> FindByIdAsync(Guid id);

    Task<IReadOnlyList<T>> FindAllAsync();

    Task<PagedResult<T>> FindPagedAsync(int page, int pageSize);

    Task<T> AddAsync(T entity);

    Task<T> UpdateAsync(T entity);

    /// Zwraca false, gdy encji o podanym identyfikatorze nie bylo.
    Task<bool> RemoveByIdAsync(Guid id);

    IEnumerable<T> FindBySpecification(ISpecification<T>? specification = null);
}
