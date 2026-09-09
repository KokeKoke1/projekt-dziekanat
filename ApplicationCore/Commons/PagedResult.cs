namespace ApplicationCore.Commons;

/// Porcja danych z repozytorium wraz z informacja o stronicowaniu (Lab 2).
///
/// Odpowiednik warstwy domenowej - do API trafia dopiero PagedResultDto,
/// zeby kontrakt HTTP nie byl przywiazany do typu repozytorium.
public record PagedResult<T>(
    IReadOnlyList<T> Items,
    int TotalCount,
    int Page,
    int PageSize
)
{
    public int TotalPages => PageSize <= 0 ? 0 : (int)Math.Ceiling((double)TotalCount / PageSize);
    public bool HasNext => Page < TotalPages;
    public bool HasPrevious => Page > 1;

    public static PagedResult<T> Empty(int page, int pageSize) => new([], 0, page, pageSize);
}
