# System Dziekanatu — Backend API

**Autor:** KokeKoke1
**Przedmiot:** Programowanie Aplikacji Backend (WSEI), ścieżka niestacjonarna — projekt „Dziekanat"

REST API symulujące system dziekanatu: studenci, oceny, dane słownikowe uczelni,
konta użytkowników z rolami i autoryzacją JWT.

---

## Spis treści

1. [Uruchomienie](#uruchomienie)
2. [Architektura](#architektura)
3. [Model autoryzacji](#model-autoryzacji)
4. [Endpointy API](#endpointy-api)
5. [Dane startowe](#dane-startowe)
6. [Walidacja](#walidacja)
7. [Testy](#testy)
8. [Technologie](#technologie)
9. [Mapowanie na laboratoria](#mapowanie-na-laboratoria)

---

## Uruchomienie

### Wymagania

.NET SDK w wersji 9 lub nowszej. Projekty celują w `net9.0`, ale mają ustawione
`<RollForward>LatestMajor</RollForward>`, więc uruchamiają się także na nowszym
runtime (sprawdzone na .NET 10) bez instalowania dokładnie wersji 9.

### Kroki

```bash
git clone https://github.com/KokeKoke1/projekt-dziekanat
cd projekt-dziekanat
dotnet run --project Web/Web.csproj
```

Adresy: **https://localhost:7077** oraz **http://localhost:5058**
(HTTP przekierowuje na HTTPS).

Baza SQLite `university.db` tworzy się automatycznie przy pierwszym starcie —
migracje i dane startowe wykonują się same.

### Klucz JWT

W środowisku **Development** klucz podpisujący jest w `appsettings.Development.json`
i projekt działa zaraz po sklonowaniu, bez konfiguracji.

Poza Development klucza nie ma w repozytorium — trzeba go podać samemu:

```bash
export JwtSettings__SecretKey="dowolny-losowy-ciag-min-32-znaki"
```

Aplikacja **nie wystartuje** z pustym lub zbyt krótkim kluczem — zamiast działać
z niebezpieczną konfiguracją, przerywa start z komunikatem, czego brakuje.

### Swagger

```
https://localhost:7077/swagger
```

Aby wywołać chroniony endpoint: `POST /api/auth/login`, skopiuj `accessToken`,
kliknij **Authorize** i wklej `Bearer {token}`.

### Testy

```bash
dotnet test UnitTest/UnitTest.csproj
```

---

## Architektura

Clean Architecture, cztery projekty:

```
ApplicationCore/          rdzeń — bez zależności od frameworków webowych
│   Models/University/    encje: Student, Lecturer, Grade, Course, AcademicYear, DegreeProgram
│   DTOs/                 obiekty transferu danych
│   Interfaces/           kontrakty repozytoriów i serwisów
│   Services/             logika aplikacyjna (StudentService, LecturerService, ...)
│   Validators/           reguły FluentValidation
│   Exceptions/           wyjątki domenowe
│   Auth/                 nazwy ról i polityk autoryzacji

Infrastructure/           implementacje zależności zewnętrznych
│   EF/                   DbContext, repozytoria EF Core, Unit of Work, seeder, migracje
│   Memory/               repozytoria in-memory (alternatywna implementacja tych samych interfejsów)
│   Identity/             ApplicationUser, RefreshToken
│   Security/             AuthService, JwtSettings

Web/                      warstwa prezentacji (ASP.NET Core)
│   Controllers/          Students, Auth, Lecturers, Courses, AcademicYears, DegreePrograms
│   Exceptions/           ProblemDetailsExceptionHandler
│   Mapper/               profil AutoMapper
│   Pages/                RazorPages — quiz z Laboratorium 1 (zachowany osobno od dziekanatu)

UnitTest/                 testy jednostkowe i integracyjne
```

### Repository + Unit of Work

Repozytoria **wyłącznie śledzą** zmiany — nie zapisują ich. Jedynym miejscem
zatwierdzającym jest `IUniversityUnitOfWork.SaveChangesAsync()`. Dzięki temu
operacja dotykająca kilku repozytoriów trafia do bazy jako jeden zapis,
a `BeginTransactionAsync` / `CommitTransactionAsync` / `RollbackTransactionAsync`
mają realne znaczenie.

Metody `Add` / `Update` / `RemoveById` są synchroniczne celowo: w EF Core operują
tylko na change trackerze w pamięci i nie mają odpowiedników asynchronicznych.

### Specification

`FindBySpecification` w repozytorium EF przepuszcza specyfikację przez
`EfSpecificationEvaluator` (kryteria, sortowanie, `Include`). Wariant in-memory
robi to samo przez `MemorySpecificationEvaluator`.

---

## Model autoryzacji

Trzy role: **Admin**, **Pracownik**, **User**. Nowe konto z rejestracji dostaje **User**.

Stosowane są dwa niezależne mechanizmy:

**1. Własność wpisu** — dla studentów i ocen. Modyfikować może twórca wpisu
albo Admin. Próba edycji cudzego wpisu kończy się `403 Forbidden`
(wyjątek domenowy `ForbiddenOperationException`, nie wyjątek frameworkowy).

**2. Polityki ról** — dla danych słownikowych uczelni:

| Polityka | Role | Zastosowanie |
|---|---|---|
| `StaffOrAdmin` | Admin, Pracownik | dodawanie i edycja wykładowców, przedmiotów, lat, kierunków |
| `AdminOnly` | Admin | usuwanie wykładowców i przedmiotów |

Odczyt wszystkich zasobów jest publiczny i nie wymaga tokenu.

### Tokeny

`POST /api/auth/login` zwraca access token (15 min) i refresh token (7 dni).
Refresh token jest jednorazowy — po użyciu zostaje unieważniony i wydany nowy.
`POST /api/auth/revoke` unieważnia refresh token (wylogowanie).

---

## Endpointy API

### Autoryzacja

| Metoda | Ścieżka | Opis |
|---|---|---|
| `POST` | `/api/auth/register` | rejestracja, zwraca tokeny |
| `POST` | `/api/auth/login` | logowanie, zwraca tokeny |
| `POST` | `/api/auth/refresh` | odświeżenie sesji |
| `POST` | `/api/auth/revoke` | wylogowanie — unieważnia refresh token |

### Studenci i oceny

| Metoda | Ścieżka | Dostęp |
|---|---|---|
| `GET` | `/api/students?page=1&size=10` | publiczny |
| `GET` | `/api/students/{id}` | publiczny |
| `POST` | `/api/students` | zalogowany |
| `PUT` | `/api/students/{id}` | twórca lub Admin |
| `DELETE` | `/api/students/{id}` | twórca lub Admin |
| `GET` | `/api/students/{id}/grades` | publiczny |
| `POST` | `/api/students/{id}/grades` | zalogowany |
| `PUT` | `/api/students/{id}/grades/{gradeId}` | twórca lub Admin |

Edycja oceny zmienia wyłącznie wartość, typ i datę. Powiązania z przedmiotem,
wykładowcą i rokiem akademickim są niezmienne.

### Dane słownikowe

| Metoda | Ścieżka | Dostęp |
|---|---|---|
| `GET` | `/api/lecturers`, `/api/lecturers/{id}` | publiczny |
| `POST`, `PUT` | `/api/lecturers` | StaffOrAdmin |
| `DELETE` | `/api/lecturers/{id}` | AdminOnly |
| `GET` | `/api/courses`, `/api/courses/{id}` | publiczny |
| `POST`, `PUT` | `/api/courses` | StaffOrAdmin |
| `DELETE` | `/api/courses/{id}` | AdminOnly |
| `GET` | `/api/academic-years`, `/api/degree-programs` | publiczny |
| `POST` | `/api/academic-years`, `/api/degree-programs` | StaffOrAdmin |

Identyfikatory potrzebne do wystawienia oceny bierze się z `GET /api/courses`,
`GET /api/lecturers` i `GET /api/academic-years`.

### Kody odpowiedzi

| Kod | Kiedy |
|---|---|
| `400` | błąd walidacji ciała żądania |
| `401` | brak tokenu, błędne dane logowania, zły lub unieważniony refresh token |
| `403` | zalogowany, ale nie właściciel wpisu / rola bez uprawnień |
| `404` | zasób z adresu URL nie istnieje |
| `422` | identyfikator w ciele żądania wskazuje na nieistniejący przedmiot, wykładowcę lub rok |

Błędy zwracane są w formacie RFC 7807 Problem Details przez globalny
`IExceptionHandler`.

---

## Dane startowe

Seeder jest idempotentny — przy każdym starcie uzupełnia tylko to, czego brakuje.

### Konta

| Email | Hasło | Rola |
|---|---|---|
| `admin@wsei.edu.pl` | `Admin@123!` | Admin |
| `dziekanat@wsei.edu.pl` | `Dziekanat@123!` | Pracownik |

### Pozostałe dane

6 studentów (Wiśniewski, Zając, Lewandowski, Kowalczyk, Maj, Dąbrowska),
3 wykładowców, 6 przedmiotów, 3 kierunki (INF, ZIF, EIT),
2 lata akademickie (2023/2024, 2024/2025) oraz 7 wystawionych ocen.

---

## Walidacja

FluentValidation, komunikaty po polsku, błędy jako `400` z listą pól.

**Student:** imię i nazwisko wymagane (max 100 znaków), poprawny e-mail,
PESEL dokładnie 11 cyfr, kod kierunku wymagany, rok studiów 1–5.

**Ocena:** identyfikatory przedmiotu, wykładowcy i roku wymagane;
wartość wyłącznie ze zbioru `20, 30, 35, 40, 45, 50` (czyli 2.0–5.0);
data wystawienia wymagana i nie może być przyszła.

### Słowniki wartości

**Status studenta:** `0` aktywny, `1` zawieszony, `2` absolwent, `3` skreślony

**Typ oceny:** `0` egzamin, `1` zaliczenie, `2` zaliczenie z oceną

---

## Testy

**43 testy, wszystkie przechodzą.**

| Klasa | Liczba | Zakres |
|---|---|---|
| `GradesIntegrationTests` | 11 | pełny cykl oceny, uprawnienia, kody błędów |
| `DictionaryEndpointsTests` | 11 | endpointy słownikowe i egzekwowanie polityk |
| `StudentsIntegrationTests` | 7 | CRUD studenta, autoryzacja, paginacja |
| `AuthIntegrationTests` | 7 | rejestracja, logowanie, refresh, revoke |
| `GenericRepositoryTest` | 4 | repozytorium generyczne (Lab 1) |
| `MemoryQuizServiceTest` | 3 | serwis quizu (Lab 1) |

Testy integracyjne uruchamiają prawdziwą aplikację przez `WebApplicationFactory`
na bazie SQLite w pamięci.

---

## Technologie

| Technologia | Wersja | Zastosowanie |
|---|---|---|
| ASP.NET Core | 9.0 | framework webowy |
| Entity Framework Core | 9.0 | ORM, migracje |
| SQLite | — | baza danych |
| ASP.NET Core Identity | 9.0 | użytkownicy i role |
| JWT Bearer | 9.0 | autoryzacja tokenowa |
| FluentValidation | 11.3 | walidacja |
| AutoMapper | 12.0 | mapowanie encji na DTO |
| Swashbuckle | 6.9 | Swagger |
| xUnit | 2.4 | testy |

---

## Mapowanie na laboratoria

| Laboratorium | Realizacja |
|---|---|
| Lab 1 — Czysta architektura | podział na warstwy, RazorPages quizu w `Web/Pages/Quiz` |
| Lab 2 — encje, DTO, repozytoria | model domenowy, `IGenericRepository`, `PagedResult`, repozytoria in-memory |
| Lab 3 — mapowanie, UoW, serwisy | `IUniversityUnitOfWork` z transakcjami, `StudentService`, `StudentsController` |
| Lab 4 — walidacja, AutoMapper | walidatory FluentValidation, profil AutoMapper, endpointy GET/POST/PUT |
| Lab 5 — oceny | wystawianie, odczyt i edycja ocen, wyjątki domenowe, `ProblemDetailsExceptionHandler` |
| Lab 6 — EF Core + Identity | `UniversityDbContext`, repozytoria EF, migracje, seeder, role |
| Lab 7 — JWT | `AuthService`, refresh token, `revoke`, polityki `AppPolicies` |
| Lab 8 — testy integracyjne | `CustomWebApplicationFactory`, 36 testów integracyjnych |

**Nie zrealizowane:** MongoDB, RabbitMQ + Docker, SignalR, gRPC.
