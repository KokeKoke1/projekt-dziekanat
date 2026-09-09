# Plan poprawy projektu „Dziekanat" — z oceny 2 na zaliczenie

Dokument roboczy. Diagnoza oparta na uruchomieniu aplikacji i odpytaniu API, nie na czytaniu README.

---

## Status

**Zrobione (etapy 0–8, poza dwoma drobiazgami):** projekt uruchamia się na nowszym
runtime, oceny działają, kody HTTP się zgadzają, Unit of Work i Specification robią
to, co deklarują, doszły endpointy słownikowe z politykami, `revoke`, cztery
integracje (SignalR, RabbitMQ + Docker, MongoDB, gRPC), a na końcu domknięcie
struktury z materiałów: `ISystemUser` + `AppUser`/`AppRole`, `IDataSeeder`,
moduły DI, `IGenericRepositoryAsync` i testy jednostkowe domeny.

Testy: **102, wszystkie przechodzą** (było 18). Cały zestaw działa bez Dockera.

**Zostało:** rozdzielenie `UnitTest` na dwa projekty (`UnitTests` / `IntegrationTests`)
oraz zbicie 21 ostrzeżeń nullability — wszystkie w kodzie quizu z Laboratorium 1.

### Uwaga do diagnozy 1.6

Publiczne repozytorium kolegi, które dostało 5, ma **4 commity z jednego dnia**
i również nie ma historii per laboratorium. Historia repozytorium najwyraźniej
nie ważyła na ocenie — punktowała zgodność struktury z materiałami i to,
czy aplikacja faktycznie działa. Punkt 1.6 zostawiam jako higienę, nie jako
przyczynę oceny.

---

## 1. Dlaczego to dostało 2 — dowody

### 1.1 Oceny są „write-only" — główna funkcja projektu nie działa

To jest przyczyna numer jeden. Odtworzony scenariusz z README:

```
POST /api/students/{id}/grades   ->  201 Created
                                     {"id":"9246816d...","courseName":"Bazy danych",
                                      "lecturerName":"Jan Kowalski","value":45}

GET  /api/students/{id}/grades   ->  []                      <-- PUSTE
GET  /api/students/{id}          ->  {..., "grades": []}     <-- PUSTE
```

Ocena **jest** w bazie — sprawdzone bezpośrednio w SQLite, tabela `Grades` zawiera 8 rekordów
z poprawnym `StudentId` (7 z seedera + 1 dodana testowo). Tylko nikt ich nigdy nie odczytuje.

**Przyczyna** — [`Infrastructure/EF/UniversityDbContext.cs:27`](Infrastructure/EF/UniversityDbContext.cs#L27):

```csharp
builder.Entity<Student>().Ignore(s => s.Grades);
```

Nawigacja `Student.Grades` jest jawnie wyłączona z modelu EF. Wobec tego:

- `MemoryStudentService.GetGradesAsync()` zwraca `student.Grades` → zawsze pusta lista
- `GetByIdAsync()` → `BuildGradeSummaries(student.Grades)` → zawsze pusta lista
- `AddGradeAsync()` robi `student.Grades.Add(grade)` + `_uow.Students.Update(...)` → zapisuje w próżnię

Co gorsza, seeder wpisuje oceny przykładowym studentom, więc prowadzący, który po prostu
kliknął „pokaż oceny Marka Wiśniewskiego", zobaczył `[]` już na danych startowych.
README obiecuje „Pobieranie pełnej listy ocen studenta z nazwami przedmiotów i wykładowców" —
to nie jest prawda.

### 1.2 Edycja cudzej oceny zwraca 500 zamiast 403

```
PUT /api/students/{id}/grades/{gradeId}   (token innego użytkownika)
->  500 {"title":"Błąd serwera","detail":"Brak uprawnień do edycji tej oceny."}
```

`MemoryStudentService.UpdateGradeAsync()` rzuca `UnauthorizedAccessException`, a
[`ProblemDetailsExceptionHandler`](Web/Exceptions/ProblemDetailsExceptionHandler.cs) nie ma dla
niego przypadku w `switch` → wpada w `_ => 500`. README obiecuje 403.
Żaden test tego nie łapie — testy sprawdzają 403 tylko dla edycji *studenta*, gdzie kontroler
zwraca `Forbid()` samodzielnie.

### 1.3 Wzorzec Unit of Work jest atrapą

To temat całego Lab 3 i Lab 6, więc waży dużo.

[`EfGenericRepository`](Infrastructure/EF/Repositories/EfGenericRepository.cs) woła
`_db.SaveChanges()` **wewnątrz każdej metody** `Add`, `Update`, `RemoveById` — synchronicznie,
w ścieżkach async. Skutki:

- `EfUniversityUnitOfWork.SaveChangesAsync()` oraz `BeginTransactionAsync/Commit/Rollback`
  **nie są wołane ani razu** w całym projekcie — to martwy kod
- nie ma żadnej atomowości: `AddGradeAsync` wykonuje dwa niezależne commity
  (`Grades.Add` → SaveChanges, potem `Students.Update` → drugi SaveChanges)
- UoW degeneruje się do worka na repozytoria

### 1.4 Wzorzec Specification jest martwy

```csharp
public IEnumerable<T> FindBySpecification(ISpecification<T>? specification = null) =>
    _set.AsEnumerable();          // parametr ignorowany, zwraca CAŁĄ tabelę
```

`EFSpecificationEvaluator` istnieje w projekcie i nie jest używany przez nic.

### 1.5 Projekt nie uruchomi się na innym SDK

Wszystkie 4 projekty mają `<TargetFramework>net9.0</TargetFramework>` bez `RollForward`.
Na tej maszynie (SDK 10.0.102, runtime 8.0.23 + 10.0.2) `dotnet test` **kończy się błędem**:

```
You must install or update .NET to run this application.
Framework: 'Microsoft.NETCore.App', version '9.0.0'
```

Jeśli prowadzący miał .NET 10 albo 8, projekt u niego nie wystartował w ogóle.
To wystarcza na 2 bez otwierania jednego pliku źródłowego.

### 1.6 Historia repozytorium wygląda jak zrzut

`github.com/KokeKoke1/projekt-dziekanat`:

- jedyna gałąź nazywa się **`lab-01`** i jest domyślna — a leży na niej cały projekt dziekanatu
- 6 commitów projektowych powstało **5.06.2026 między 16:23 a 17:05** — cały semestr w 42 minuty
- brak tagów, brak gałęzi per laboratorium
- w repo zacommitowane `.idea/` i `BackendLab01.sln.DotSettings.user`
- sekret JWT w `Web/appsettings.json` (`"SecretKey": "DziekanatSuperSecretKey2024..."`)

### 1.7 Puste zaliczenia z laboratoriów

| Lab | Wymaganie | Stan |
|---|---|---|
| Lab 7 | endpoint `revoke` (wylogowanie) | **brak** — jest tylko register/login/refresh |
| Lab 7 | `AppPolicies` + polityki na endpointach | polityki `AdminOnly`/`PracownikOrAdmin` zdefiniowane w `Program.cs` i **nieużyte nigdzie**; rola `Pracownik` nie jest egzekwowana |
| Lab 6 | `ISystemUser` w rdzeniu, `AppUser`/`AppRole` z `Activate()`/`Deactivate()` | brak — jest `ApplicationUser` i goły `IdentityRole` |
| Lab 6 | metoda rozszerzająca DI `AddXxxEfModule()` w Infrastructure | brak — wszystko inline w `Program.cs` |
| Lab 6 | serwisy bez prefiksu `Memory` po migracji na EF | `MemoryStudentService` — serwis EF o nazwie „Memory", w folderze `Interfaces/` |
| Lab 2 z.5 | testy jednostkowe repozytorium studentów | brak — istniejące `GenericRepositoryTest`/`MemoryQuizServiceTest` to testy quizu z Lab 1 |
| Lab 8 | `UnitTest.csproj` na `Microsoft.NET.Sdk.Web` | jest `Microsoft.NET.Sdk` |
| Lab 8 | MongoDB | **nie zaczęte** |
| Docker | RabbitMQ producent + subskrybent | **nie zaczęte** |
| Lab 10 | gRPC | **nie zaczęte** |
| — | SignalR | **nie zaczęte** |

Brakuje też kontrolerów dla `Lecturer`, `Course`, `AcademicYear`, `DegreeProgram`.
Zamiast nich jest `app.MapGet("/api/debug")` zrzucający całą bazę — publicznie, bez autoryzacji.
To wygląda dokładnie na to, czym jest: obejście, żeby dało się ręcznie wykleić GUID-y do Swaggera.

---

## 2. Plan naprawy

Kolejność jest celowa: najpierw to, co sprawia, że aplikacja *kłamie*, potem wzorce będące
tematem przedmiotu, na końcu rozszerzenia zakresu.

### Etap 0 — środowisko  ✅ ZROBIONE

1. Doinstalować **.NET 9 runtime** albo dodać do wszystkich `.csproj`:
   ```xml
   <RollForward>LatestMajor</RollForward>
   ```
   Rekomendacja: jedno i drugie. Prowadzący nie będzie debugował Twojego targetu.
2. Dodać `global.json` przypinający SDK, żeby build był powtarzalny.
3. Zweryfikować na czysto: `dotnet build && dotnet test` bez zmiennych środowiskowych.

**Gotowe, gdy:** `dotnet test` przechodzi bez `DOTNET_ROLL_FORWARD`.

### Etap 1 — naprawa ocen  ✅ ZROBIONE

4. Usunąć `Ignore(s => s.Grades)` z `UniversityDbContext` i skonfigurować prawdziwą relację
   jeden-do-wielu `Student 1—* Grade` z kluczem obcym `Grade.StudentId` i `OnDelete(Cascade)`.
   Analogicznie dodać relacje `Grade → Course`, `Grade → Lecturer`, `Grade → AcademicYear`
   oraz `Student → DegreeProgram` (pole `DegreeProgramId` istnieje i jest dziś nieużywane).
5. Wygenerować nową migrację EF.
6. W `IStudentRepository` dodać `FindByIdWithGradesAsync(Guid id)` z `.Include(s => s.Grades)`,
   a w `IGradeRepository` — `FindByStudentIdAsync(Guid studentId)`.
7. Przepisać `GetGradesAsync` i `GetByIdAsync`, żeby czytały oceny z bazy.
8. Usunąć z `AddGradeAsync` sztuczne `student.Grades.Add(grade)` + `Students.Update(...)`.
9. **Wyeliminować pętlę N+1** w `BuildGradeSummaries` — dziś dla każdej oceny leci osobne
   zapytanie po kurs, wykładowcę i rok. Po dodaniu relacji zastąpić to jednym `Include`/`join`.

**Gotowe, gdy:** POST oceny, a potem GET zwraca ją z nazwą przedmiotu i wykładowcy — i jest
na to test integracyjny, który dziś nie istnieje.

### Etap 2 — poprawność HTTP i uprawnienia  ✅ ZROBIONE

10. Dodać do `ProblemDetailsExceptionHandler` mapowanie `UnauthorizedAccessException → 403`.
    Lepiej: wprowadzić własny `ForbiddenOperationException` w warstwie domenowej i nie używać
    do logiki biznesowej wyjątku z `System`.
11. Ujednolicić kody: `LecturerNotFound`/`CourseNotFound`/`AcademicYearNotFound` mapują się dziś
    na 400. Dla ciała żądania wskazującego nieistniejący zasób właściwsze jest 422 albo błąd
    walidacji 400 z `errors[]` — ale wtedy walidacja ma być w walidatorze, nie w serwisie.
    Wybrać jedno podejście i opisać je w README.
12. Wynieść sprawdzanie właściciela z kontrolera do serwisu, żeby reguła
    „twórca lub Admin" była w jednym miejscu dla studentów i dla ocen.

### Etap 3 — Unit of Work naprawdę (Lab 3, Lab 6)  ✅ ZROBIONE

13. Usunąć `SaveChanges()` z `EfGenericRepository`. Repozytoria tylko śledzą zmiany.
14. Zmienić `IGenericRepository` na async (`AddAsync`, `UpdateAsync`, `RemoveByIdAsync`)
    i wołać `await _uow.SaveChangesAsync()` w serwisie, raz na operację.
15. `AddGradeAsync` opakować w transakcję (`BeginTransactionAsync`/`Commit`/`Rollback`) —
    to pokazuje, że UoW jest użyty świadomie, a nie tylko zadeklarowany.
16. Zaimplementować `FindBySpecification` przez istniejący `EFSpecificationEvaluator`
    i użyć go w co najmniej jednym realnym zapytaniu (np. filtr studentów po kierunku i roku).

### Etap 4 — zgodność ze strukturą z laboratoriów (Lab 6, Lab 7)  ✅ ZROBIONE

17. Przenieść `MemoryStudentService` → `ApplicationCore/Services/StudentService.cs`.
    Serwis nie ma prawa siedzieć w folderze `Interfaces/`.
18. **ZOSTAŁO.** Dodać `ISystemUser` w `ApplicationCore`, przemianować `ApplicationUser` → `AppUser`,
    dodać `AppRole : IdentityRole`, metody `Activate()`/`Deactivate()` z walidacją przejścia stanu.
19. **ZOSTAŁO.** Dodać `AddUniversityEfModule(this IServiceCollection, IConfiguration)` w `Infrastructure`
    i odchudzić `Program.cs`.
20. Dodać `POST /api/auth/revoke` + `AppPolicies` jako enum, i **faktycznie użyć** polityk:
    np. wystawianie ocen tylko dla `Pracownik`/`Admin`, usuwanie studenta tylko dla `Admin`.
21. Sekret JWT wyjąć do user-secrets / zmiennej środowiskowej; w `appsettings.json` zostawić
    pusty placeholder. Do README dopisać, jak to ustawić.

### Etap 5 — API dziekanatu do końca  ⚠️ CZĘŚCIOWO

22. Kontrolery `LecturersController`, `CoursesController`, `AcademicYearsController`,
    `DegreeProgramsController` — pełny CRUD z tymi samymi regułami autoryzacji.
23. Usunąć `/api/debug`. Zastąpić go normalnymi `GET /api/courses`, `GET /api/lecturers`.
24. **ZOSTAŁO.** Dodać filtrowanie i sortowanie listy studentów (`?program=INF&year=2&status=0`),
    wykorzystując Specification z punktu 16.

### Etap 6 — testy (Lab 2 z.5, Lab 8)  ⚠️ CZĘŚCIOWO (zostało rozdzielenie projektu testowego)

25. **ZOSTAŁO.** `UnitTest.csproj` → `Microsoft.NET.Sdk.Web` (Lab 8 wymaga tego wprost).
26. **ZOSTAŁO.** Testy *jednostkowe* domeny dziekanatu (dodane 25 testów to testy integracyjne):
    `MemoryGenericRepositoryTest` na studentach, testy walidatorów
    (`GradeCreateDtoValidator` — wartości 7, 1.5, 3.75 mają odpaść; data przyszła ma odpaść),
    testy `StudentService` na repozytoriach in-memory.
27. Testy integracyjne domykające dziury: pełny cykl oceny (POST → GET), 403 przy edycji
    cudzej oceny, 404 dla nieistniejącego studenta przy wystawianiu oceny, paginacja.
28. **ZOSTAŁO.** Rozdzielić `UnitTest` na `UnitTests` i `IntegrationTests` — dziś testy jednostkowe
    i integracyjne leżą w jednym projekcie, co Lab 8 rozdziela.

### Etap 7 — rozszerzenia zakresu  ✅ ZROBIONE

Do decyzji, ile z tego jest wymagane na Twoim zaliczeniu — ale każdy z tych labów jest
w materiałach i żaden nie jest ruszony.

29. **MongoDB** (Lab 8) — druga implementacja repozytorium + `/api/v2/...`
30. **RabbitMQ + Docker** — producent zdarzeń „wystawiono ocenę" + konsola-subskrybent,
    `docker-compose.yml` z RabbitMQ i aplikacją
31. **SignalR** — hub powiadamiający o nowej ocenie w czasie rzeczywistym
32. **gRPC** (Lab 10) — usługa `StudentService` po gRPC

### Etap 8 — porządki i prezentacja  ⚠️ CZĘŚCIOWO

33. **ZOSTAŁO.** Zmienić `RootNamespace` z `BackendLab01` na `Dziekanat` w całym rozwiązaniu.
34. Usunąć resztki quizu z Lab 1 albo świadomie je zostawić i **opisać w README**, że to Lab 1.
    Dziś `Pages/Quiz`, `QuizAggregate`, `QuizUserService`, `QuizAdminService` mieszają się
    z dziekanatem bez wyjaśnienia.
35. `.gitignore` — dodać `.idea/`, `*.DotSettings.user`, `*.db`, `*.db-wal`, `*.db-shm`.
    Usunąć te pliki z historii repo.
36. **ZOSTAŁO.** Zbić 21 ostrzeżeń nullability do zera (wszystkie w kodzie quizu z Lab 1).
37. Przepisać README tak, żeby opisywał stan faktyczny. Obecny obiecuje działające oceny
    i 403 — obie rzeczy są nieprawdą. To jest ten rodzaj rozbieżności, który prowadzącego
    kosztuje minutę, a Ciebie ocenę.
38. Uporządkować repozytorium: gałąź `main` jako domyślna, sensowne commity opisujące
    kolejne laboratoria, tagi `lab-2` … `lab-8`.

---

## 3. Kolejność, gdyby czasu było mało

Jeśli poprawka ma być oddana szybko, minimum dające skok z 2 na 3–4:

**Etap 0 + Etap 1 + Etap 2 + punkt 25–27.**

To znaczy: żeby się uruchamiało u prowadzącego, żeby oceny działały, żeby kody HTTP
się zgadzały z opisem, i żeby był test, który tego pilnuje. Bez tego reszta nie ma znaczenia —
aplikacja, w której nie da się odczytać wystawionej oceny, nie jest systemem dziekanatu.

Etapy 3–4 to wzorce, które są tematem przedmiotu i najprawdopodobniej pozycją w karcie oceny.
Etap 7 podnosi ocenę wyżej, ale tylko na już działającej podstawie.
