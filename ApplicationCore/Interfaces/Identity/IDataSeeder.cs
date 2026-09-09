namespace ApplicationCore.Interfaces.Identity;

/// Inicjalizacja danych startowych (Lab 7).
///
/// Implementacja musi byc idempotentna - wywolanie przy kazdym starcie aplikacji
/// uzupelnia wylacznie to, czego brakuje, i nie duplikuje istniejacych rekordow.
public interface IDataSeeder
{
    Task SeedAsync(CancellationToken cancellationToken = default);
}
