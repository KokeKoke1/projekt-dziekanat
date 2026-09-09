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
5. [Integracje: SignalR, RabbitMQ, MongoDB, gRPC](#integracje-signalr-rabbitmq-mongodb-grpc)
6. [Dane startowe](#dane-startowe)
7. [Walidacja](#walidacja)
8. [Testy](#testy)
9. [Technologie](#technologie)
10. [Mapowanie na laboratoria](#mapowanie-na-laboratoria)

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
│   Commons/              IGenericRepositoryAsync, PagedResult, Specification
│   Models/Identity/      ISystemUser — kontrakt konta widziany przez rdzeń
│   Validators/           reguły FluentValidation
│   Exceptions/           wyjątki domenowe
│   Auth/                 nazwy ról i polityk autoryzacji
│   Module/               rejestracja walidatorów w DI

Infrastructure/           implementacje zależności zewnętrznych
│   EF/                   DbContext, repozytoria EF Core, Unit of Work, seeder, migracje
│   Memory/               repozytoria in-memory (alternatywna implementacja tych samych interfejsów)
│   Messaging/            publikacja zdarzeń do RabbitMQ
│   Mongo/                archiwum ocen w MongoDB
│   Identity/             AppUser, AppRole, RefreshToken
│   Security/             AuthService, JwtSettings
│   UniversityInfrastructureModule.cs — AddUniversityEfModule / AddJwt / ...

Web/                      warstwa prezentacji (ASP.NET Core)
│   Controllers/          Students, Auth, Lecturers, Courses, AcademicYears, DegreePrograms
│   Exceptions/           ProblemDetailsExceptionHandler
│   Mapper/               profil AutoMapper
│   Hubs/                 GradesHub — powiadomienia SignalR
│   Grpc/                 implementacja usługi gRPC
│   Pages/                RazorPages — quiz z Laboratorium 1 (zachowany osobno od dziekanatu)

Grpc.Contracts/           wspolny kontrakt .proto (serwer + klient)
GrpcClientDemo/           konsolowy klient gRPC do demonstracji
StatisticsWorker/         konsument kolejki RabbitMQ liczacy statystyki ocen
UnitTest/                 testy jednostkowe i integracyjne
```

### Repository + Unit of Work

Kontraktem repozytoriów dziekanatu jest `IGenericRepositoryAsync<T>` — jeden
parametr typu, bo wszystkie encje dziedziczą po `EntityBase` i mają klucz `Guid`.
Starsze `IGenericRepository<T, K>` obsługuje quiz z Laboratorium 1, gdzie klucze
są liczbami całkowitymi.

Repozytoria **wyłącznie śledzą** zmiany — nie zapisują ich. Jedynym miejscem
zatwierdzającym jest `IUniversityUnitOfWork.SaveChangesAsync()`. Dzięki temu
operacja dotykająca kilku repozytoriów trafia do bazy jako jeden zapis,
a `BeginTransactionAsync` / `CommitTransactionAsync` / `RollbackTransactionAsync`
mają realne znaczenie.

Metody `AddAsync` / `UpdateAsync` / `RemoveByIdAsync` są asynchroniczne, bo
implementacja może potrzebować odczytu (usuwanie musi najpierw odnaleźć encję),
ale **same nie zapisują** — commit należy do Unit of Work.

### Moduły DI

Aplikację składa się z modułów, zamiast wyliczać kilkadziesiąt rejestracji
w `Program.cs`:

| Metoda | Co rejestruje |
|---|---|
| `AddUniversityEfModule` | EF Core, Identity, repozytoria, Unit of Work, serwisy, seeder |
| `AddUniversityMemoryModule` | te same interfejsy w wariancie in-memory |
| `AddUniversityJwt` | uwierzytelnianie JWT i polityki autoryzacji |
| `AddUniversityMessaging` | RabbitMQ i MongoDB (jeśli włączone) |
| `AddStudentsModule` | walidatory FluentValidation |

### Konto użytkownika

Rdzeń widzi konto przez `ISystemUser` i nie zna ASP.NET Identity. Implementacja
`AppUser` leży w `Infrastructure` i dziedziczy po `IdentityUser`.

Metody `Activate()` i `Deactivate()` pilnują poprawności przejścia stanu —
nie da się aktywować konta zablokowanego ani dezaktywować już nieaktywnego.
Konto w stanie innym niż `Active` nie dostaje tokenu przy logowaniu, mimo
poprawnego hasła.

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

## Integracje: SignalR, RabbitMQ, MongoDB, gRPC

Wystawienie oceny publikuje zdarzenie domenowe `GradeIssuedEvent`. Zdarzenie trafia
do wszystkich **włączonych** kanałów; każdy kanał obsługuje własne błędy, więc awaria
brokera nie cofa zapisanej oceny ani nie psuje odpowiedzi HTTP.

```
POST /api/students/{id}/grades
        │
        ├─ zapis do SQLite  ← źródło prawdy, transakcyjne
        │
        └─ GradeIssuedEvent
                ├─ SignalR   → powiadomienie na żywo (zawsze włączone)
                ├─ RabbitMQ  → kolejka statystyk (opcjonalne)
                └─ MongoDB   → archiwum ocen dla /api/v2 (opcjonalne)
```

**RabbitMQ i MongoDB są domyślnie wyłączone**, żeby projekt uruchamiał się bez Dockera.
Włącza się je w `Web/appsettings.json` (`"Enabled": true`) po `docker compose up -d`.

### SignalR — powiadomienia na żywo

Hub pod `/hubs/grades`. Klient odbiera zdarzenie `GradeIssued` przy każdej wystawionej
ocenie, a metodą `SubscribeToStudent(studentId)` może zawęzić się do jednego studenta.
Nie wymaga Dockera — działa od razu.

### RabbitMQ — kolejka statystyk

API publikuje wiadomość do kolejki `grade-statistics`. Konsumentem jest osobna aplikacja
konsolowa `StatisticsWorker`, która liczy średnią i rozkład ocen per przedmiot.
Wiadomości są trwałe (`DeliveryMode = 2`) i potwierdzane ręcznie.

### MongoDB — archiwum i raporty

Zdenormalizowany model odczytowy pod `/api/v2/grades`. Statystyki liczy agregacja
po stronie Mongo, nie w pamięci aplikacji. Przy wyłączonym Mongo endpointy zwracają
**503** z instrukcją, zamiast wywracać się wyjątkiem połączenia.

### gRPC — kontrakt binarny

Usługa `StudentsService` (`GetStudent`, `ListStudents`, `GetGrades`) opisana w
`Grpc.Contracts/Protos/dziekanat.proto` i hostowana przez Web obok REST.
Kontrakt leży w osobnym projekcie, więc serwer, klient demo i testy korzystają
z jednego wygenerowanego zestawu typów. Usługa woła ten sam `IStudentService`
co kontrolery REST — to druga forma dostępu, nie druga implementacja.

### Jak to przetestować

#### Bez Dockera — całość automatycznie

```bash
dotnet test UnitTest/UnitTest.csproj
```

55 testów, w tym SignalR i gRPC. Nie wymaga uruchomionej aplikacji ani Dockera.

#### gRPC — na żywo

W jednym terminalu API, w drugim klienta:

```bash
dotnet run --project Web
```

```bash
dotnet run --project GrpcClientDemo
```

Klient wypisze listę studentów, szczegóły pierwszego z nich, jego oceny ze średnią
oraz sprawdzi, że nieistniejące id zwraca `NotFound`.

#### SignalR — na żywo w przeglądarce

Przy działającym API otwórz konsolę przeglądarki na `https://localhost:7077` i wklej:

```js
const s = document.createElement('script');
s.src = 'https://cdnjs.cloudflare.com/ajax/libs/microsoft-signalr/8.0.7/signalr.min.js';
s.onload = async () => {
  const c = new signalR.HubConnectionBuilder().withUrl('/hubs/grades').build();
  c.on('GradeIssued', g => console.log('NOWA OCENA:', g.studentName, g.courseName, g.value));
  await c.start();
  console.log('Podlaczony do huba. Wystaw ocene przez Swaggera.');
};
document.head.appendChild(s);
```

Następnie wystaw ocenę przez Swagger — powiadomienie pojawi się w konsoli natychmiast.

#### RabbitMQ — kolejka statystyk

```bash
docker compose up -d rabbitmq
```

Ustaw `"RabbitMq": { "Enabled": true }` w `Web/appsettings.json`, uruchom API,
a w osobnym terminalu konsumenta:

```bash
dotnet run --project StatisticsWorker
```

Każda wystawiona ocena wypisze się u konsumenta razem z przeliczoną średnią
i rozkładem per przedmiot. Panel brokera: `http://localhost:15672` (guest/guest) —
w zakładce Queues widać kolejkę `grade-statistics` i przepływ wiadomości.

#### MongoDB — archiwum i raporty

```bash
docker compose up -d mongo mongo-express
```

Ustaw `"MongoDb": { "Enabled": true }`, uruchom API i wystaw kilka ocen. Potem:

```bash
curl -k https://localhost:7077/api/v2/grades
curl -k https://localhost:7077/api/v2/grades/statistics
```

Zawartość bazy można też podejrzeć w przeglądarce na `http://localhost:8081`.

Przy `"Enabled": false` te endpointy zwracają **503** z instrukcją — to zachowanie
jest pokryte testem, żeby projekt nie wywracał się u kogoś bez Dockera.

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

**102 testy, wszystkie przechodzą.**

### Jednostkowe (54)

| Klasa | Liczba | Zakres |
|---|---|---|
| `GradeExtensionsTest` | 17 | skala ocen, `Parse`, `PolishName`, odrzucanie 3.75 i 7 |
| `StudentServiceTest` | 12 | logika serwisu na repozytoriach in-memory, bez bazy |
| `AppUserTest` | 9 | przejścia stanu konta: `Activate` / `Deactivate` |
| `MemoryGenericRepositoryTest` | 9 | kontrakt `IGenericRepositoryAsync` (Lab 2, zad. 5) |
| `GenericRepositoryTest` | 4 | repozytorium generyczne quizu (Lab 1) |
| `MemoryQuizServiceTest` | 3 | serwis quizu (Lab 1) |

### Integracyjne (48)

| Klasa | Liczba | Zakres |
|---|---|---|
| `GradesIntegrationTests` | 11 | pełny cykl oceny, uprawnienia, kody błędów |
| `DictionaryEndpointsTests` | 11 | endpointy słownikowe i egzekwowanie polityk |
| `StudentsIntegrationTests` | 7 | CRUD studenta, autoryzacja, paginacja |
| `AuthIntegrationTests` | 7 | rejestracja, logowanie, refresh, revoke |
| `GrpcStudentsServiceTests` | 6 | usługa gRPC, kody `NotFound` / `InvalidArgument` |
| `GradeArchiveTests` | 4 | zachowanie przy wyłączonym MongoDB i RabbitMQ |
| `SignalRGradesHubTests` | 2 | powiadomienia na żywo, subskrypcja studenta |

Testy integracyjne uruchamiają prawdziwą aplikację przez `WebApplicationFactory`
na bazie SQLite w pamięci. Testy SignalR i gRPC podpinają się pod ten sam serwer
testowy, więc **cały zestaw przechodzi bez Dockera i bez uruchamiania aplikacji**.

Testy jednostkowe nie dotykają bazy ani HTTP — działają na repozytoriach
in-memory, co jest możliwe dzięki temu, że obie implementacje spełniają
ten sam kontrakt.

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
| Lab 2 — encje, DTO, repozytoria | model domenowy, `IGenericRepositoryAsync`, `PagedResult`, repozytoria in-memory, testy jednostkowe |
| Lab 3 — mapowanie, UoW, serwisy | `IUniversityUnitOfWork` z transakcjami, `StudentService`, `StudentsController` |
| Lab 4 — walidacja, AutoMapper | walidatory FluentValidation, profil AutoMapper, endpointy GET/POST/PUT |
| Lab 5 — oceny | wystawianie, odczyt i edycja ocen, wyjątki domenowe, `ProblemDetailsExceptionHandler` |
| Lab 6 — EF Core + Identity | `UniversityDbContext`, repozytoria EF, migracje, `ISystemUser` + `AppUser`/`AppRole`, moduły DI |
| Lab 7 — JWT | `AuthService`, refresh token, `revoke`, polityki `AppPolicies`, `IDataSeeder` |
| Lab 8 — testy integracyjne | `CustomWebApplicationFactory`, 48 testów integracyjnych |
| Lab 8 — MongoDB | archiwum ocen i raporty pod `/api/v2/grades` |
| Docker + RabbitMQ | kolejka `grade-statistics`, konsument `StatisticsWorker`, `docker-compose.yml` |
| SignalR | hub `/hubs/grades` z powiadomieniami o wystawionych ocenach |
| Lab 10 — gRPC | `StudentsService` w `Grpc.Contracts`, klient `GrpcClientDemo` |

Laboratoria gRPC i SignalR w materiałach dotyczą generowania PDF-ów i czatu.
Tutaj te same technologie zostały użyte w domenie dziekanatu — usługa studentów
po gRPC i powiadomienia o ocenach po SignalR.
