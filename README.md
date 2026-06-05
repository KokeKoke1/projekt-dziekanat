# System Dziekanatu – Backend API

**Autor:** KokeKoke1

**Repozytorium:** https://github.com/KokeKoke1/projekt-dziekanat

Projekt zaliczeniowy z przedmiotu *Programowanie Aplikacji Backend*. Aplikacja REST API symulująca system dziekanatu uczelni wyższej — zarządzanie studentami, wystawianie ocen, obsługa kont użytkowników z rolami i autoryzacją JWT.

---

## Spis treści

1. [Zrealizowane funkcje](#zrealizowane-funkcje)
2. [Architektura projektu](#architektura-projektu)
3. [Uruchomienie projektu](#uruchomienie-projektu)
4. [Domyślne konta i dane testowe](#domyślne-konta-i-dane-testowe)
5. [Autoryzacja JWT](#autoryzacja-jwt)
6. [Endpointy API](#endpointy-api)
7. [Walidacja danych](#walidacja-danych)
8. [Testy](#testy)
9. [Technologie](#technologie)

---

## Zrealizowane funkcje

### Zarządzanie studentami
- Pobieranie listy wszystkich studentów z **paginacją** (parametry `page` i `size`)
- Pobieranie szczegółów studenta wraz z jego ocenami
- Dodawanie nowego studenta z walidacją wszystkich pól
- Edycja danych studenta (możliwa tylko przez twórcę wpisu lub administratora)
- Usuwanie studenta (możliwe tylko przez twórcę wpisu lub administratora)
- Każdy student powiązany jest z kontem użytkownika, który go dodał (`CreatedByUserId`)

### Zarządzanie ocenami
- Wystawianie oceny studentowi — powiązanej z konkretnym przedmiotem, wykładowcą i rokiem akademickim
- Pobieranie pełnej listy ocen studenta z nazwami przedmiotów i wykładowców
- Edycja oceny — dozwolona zmiana tylko wartości oceny, daty wystawienia i typu; nie można zmieniać powiązań z przedmiotem ani wykładowcą
- Walidacja poprawności wartości oceny (dopuszczalne: 2.0, 3.0, 3.5, 4.0, 4.5, 5.0)
- Walidacja dat — data wystawienia nie może być w przyszłości

### Rejestracja i logowanie
- Rejestracja nowego konta użytkownika z imieniem, nazwiskiem i adresem e-mail
- Logowanie za pomocą e-mail i hasła
- Wydawanie krótkożyciowego tokenu dostępu JWT (ważny 15 minut)
- Wydawanie długożyciowego refresh tokenu (ważny 7 dni) umożliwiającego odświeżenie sesji bez ponownego logowania
- Refresh token jest jednorazowy — po użyciu zostaje unieważniony i wydawany jest nowy

### Role i uprawnienia
- System trzech ról: **Admin**, **Pracownik**, **User**
- Nowo zarejestrowany użytkownik otrzymuje rolę **User**
- Edycja i usuwanie rekordów możliwe tylko dla twórcy wpisu lub użytkownika z rolą Admin
- Próba modyfikacji cudzego wpisu zwraca HTTP **403 Forbidden**
- Odczyt danych (lista studentów, oceny) jest publiczny — nie wymaga logowania

### Inicjowanie danych (Seeder)
- Przy każdym uruchomieniu aplikacja sprawdza stan bazy i uzupełnia brakujące dane
- Tworzone są role, konta administratorskie, przykładowi wykładowcy, studenci, przedmioty, lata akademickie i oceny

### Obsługa błędów
- Globalny handler wyjątków implementujący `IExceptionHandler`
- Odpowiedzi błędów w formacie **RFC 7807 Problem Details**
- Własne wyjątki domenowe: `StudentNotFoundException`, `LecturerNotFoundException`, `CourseNotFoundException`, `AcademicYearNotFoundException`

### Dokumentacja API
- Swagger UI dostępny w trybie deweloperskim
- Obsługa autoryzacji JWT bezpośrednio w interfejsie Swagger (przycisk "Authorize")

---

## Architektura projektu

Projekt zbudowany według wzorca **Clean Architecture** z podziałem na cztery warstwy:

```
ApplicationCore/          – rdzeń aplikacji (niezależny od frameworków)
│   Models/University/    – encje domenowe: Student, Lecturer, Grade, Course...
│   DTOs/                 – obiekty transferu danych (request/response)
│   Interfaces/           – interfejsy repozytoriów i serwisów
│   Validators/           – walidatory FluentValidation
│   Exceptions/           – własne wyjątki domenowe

Infrastructure/           – implementacje zależności zewnętrznych
│   EF/                   – DbContext, repozytoria EF Core, seeder, migracje
│   Identity/             – ApplicationUser, RefreshToken
│   Memory/               – repozytoria in-memory (używane w testach)
│   Security/             – AuthService, JwtSettings

Web/                      – warstwa prezentacji (ASP.NET Core)
│   Controllers/          – StudentsController, AuthController
│   Exceptions/           – ProblemDetailsExceptionHandler
│   Mapper/               – profil AutoMapper
│   Pages/                – strony RazorPages (quiz z Lab 1)

UnitTest/                 – testy
    Integration/          – testy integracyjne i end-to-end
```

Wzorce zastosowane w projekcie:
- **Repository Pattern** — każda encja ma własny interfejs repozytorium
- **Unit of Work** — `IUniversityUnitOfWork` grupuje wszystkie repozytoria i zarządza transakcjami
- **DTO Pattern** — separacja modelu domenowego od danych zwracanych przez API
- **Dependency Injection** — wszystkie zależności wstrzykiwane przez konstruktor

---

## Uruchomienie projektu

### Wymagania

- .NET 9 SDK — https://dotnet.microsoft.com/download/dotnet/9.0

### Kroki

```bash
# 1. Klonowanie repozytorium
git clone https://github.com/KokeKoke1/projekt-dziekanat
cd projekt-dziekanat

# 2. Uruchomienie aplikacji
dotnet run --project Web/Web.csproj
```

Aplikacja uruchamia się pod adresami:
- **http://localhost:5058**
- **https://localhost:7077**

Baza danych SQLite (`university.db`) tworzy się automatycznie przy pierwszym uruchomieniu — nie wymaga żadnej dodatkowej konfiguracji.

### Swagger UI

Po uruchomieniu dokumentacja API dostępna jest pod:

```
http://localhost:5058/swagger
```

Aby korzystać z chronionych endpointów w Swaggerze:
1. Wywołaj `POST /api/auth/login` z danymi logowania
2. Skopiuj wartość `accessToken` z odpowiedzi
3. Kliknij przycisk **Authorize** (🔒) w prawym górnym rogu Swaggera
4. Wpisz `Bearer {skopiowany_token}` i potwierdź

### Uruchomienie testów

```bash
dotnet test UnitTest/UnitTest.csproj
```

---

## Domyślne konta i dane testowe

Seeder automatycznie tworzy poniższe dane przy pierwszym uruchomieniu:

### Konta użytkowników

| Email | Hasło | Rola |
|---|---|---|
| `admin@wsei.edu.pl` | `Admin@123!` | Admin |
| `dziekanat@wsei.edu.pl` | `Dziekanat@123!` | Pracownik |

### Studenci

| Imię i nazwisko | Kierunek | Rok | Status |
|---|---|---|---|
| Marek Wiśniewski | INF | 3 | Aktywny |
| Karolina Zając | INF | 2 | Aktywny |
| Piotr Lewandowski | ZIF | 1 | Aktywny |
| Natalia Kowalczyk | INF | 2 | Aktywny |
| Bartosz Maj | EIT | 1 | Aktywny |
| Aleksandra Dąbrowska | ZIF | 3 | Absolwent |

### Wykładowcy

| Imię i nazwisko | Tytuł | Wydział |
|---|---|---|
| Jan Kowalski | dr hab. | Informatyki |
| Anna Nowak | prof. dr hab. | Informatyki |
| Tomasz Witkowski | mgr | Matematyki |

### Przedmioty

| Nazwa | Kod | ECTS |
|---|---|---|
| Programowanie obiektowe | INF101 | 6 |
| Bazy danych | INF201 | 5 |
| Matematyka dyskretna | MAT101 | 4 |
| Sieci komputerowe | INF301 | 5 |
| Technologie webowe | INF401 | 4 |
| Algorytmy i struktury danych | INF102 | 6 |

### Lata akademickie

- 2023/2024
- 2024/2025

Aby uzyskać identyfikatory (ID) potrzebne do wystawiania ocen, wywołaj:

```
GET /api/debug
```

---

## Autoryzacja JWT

### Proces logowania

```
POST /api/auth/login
→ accessToken  (ważny 15 minut)
→ refreshToken (ważny 7 dni)
```

Token dostępu należy dołączać do żądań w nagłówku:

```
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...
```

### Odświeżanie tokenu

Gdy token wygaśnie, można uzyskać nowy bez ponownego logowania:

```
POST /api/auth/refresh
{ "refreshToken": "..." }
→ nowy accessToken + nowy refreshToken
```

Każdy refresh token jest jednorazowy. Po użyciu stary token jest unieważniany.

### Poziomy dostępu

| Operacja | Wymagany poziom |
|---|---|
| Odczyt studentów i ocen | Publiczny (brak tokenu) |
| Dodawanie studentów i ocen | Zalogowany użytkownik |
| Edycja i usuwanie | Twórca wpisu **lub** Admin |

---

## Endpointy API

### Autoryzacja

| Metoda | Ścieżka | Opis |
|---|---|---|
| `POST` | `/api/auth/register` | Rejestracja nowego konta |
| `POST` | `/api/auth/login` | Logowanie, zwraca tokeny |
| `POST` | `/api/auth/refresh` | Odświeżenie tokenu dostępu |

### Studenci

| Metoda | Ścieżka | Dostęp | Opis |
|---|---|---|---|
| `GET` | `/api/students?page=1&size=10` | Publiczny | Lista studentów z paginacją |
| `GET` | `/api/students/{id}` | Publiczny | Szczegóły studenta + oceny |
| `POST` | `/api/students` | Zalogowany | Dodaj studenta |
| `PUT` | `/api/students/{id}` | Twórca lub Admin | Aktualizuj dane studenta |
| `DELETE` | `/api/students/{id}` | Twórca lub Admin | Usuń studenta |

### Oceny studenta

| Metoda | Ścieżka | Dostęp | Opis |
|---|---|---|---|
| `GET` | `/api/students/{id}/grades` | Publiczny | Lista ocen studenta |
| `POST` | `/api/students/{id}/grades` | Zalogowany | Wystaw ocenę |
| `PUT` | `/api/students/{id}/grades/{gradeId}` | Twórca lub Admin | Edytuj ocenę |

### Pozostałe

| Metoda | Ścieżka | Opis |
|---|---|---|
| `GET` | `/api/debug` | Lista kursów, wykładowców, lat akademickich z ID |

---

### Przykładowe żądania

#### Rejestracja
```json
POST /api/auth/register
{
  "email": "nowy@student.pl",
  "password": "Haslo@123!",
  "firstName": "Jan",
  "lastName": "Testowy"
}
```

#### Logowanie
```json
POST /api/auth/login
{
  "email": "admin@wsei.edu.pl",
  "password": "Admin@123!"
}
```

#### Dodanie studenta
```json
POST /api/students
Authorization: Bearer {token}
{
  "firstName": "Jakub",
  "lastName": "Nowicki",
  "email": "j.nowicki@student.wsei.edu.pl",
  "pesel": "05110912345",
  "programCode": "INF",
  "yearOfStudy": 2,
  "status": 0
}
```

#### Wystawienie oceny
```json
POST /api/students/{studentId}/grades
Authorization: Bearer {token}
{
  "courseId": "...",
  "lecturerId": "...",
  "academicYearId": "...",
  "value": 45,
  "type": 0,
  "issueDate": "2025-06-01"
}
```

#### Odświeżenie tokenu
```json
POST /api/auth/refresh
{
  "refreshToken": "nQ13JfrqAwW5xp..."
}
```

---

### Słowniki wartości

**Status studenta (`status`):**
| Wartość | Znaczenie |
|---|---|
| `0` | Aktywny |
| `1` | Zawieszony |
| `2` | Absolwent |
| `3` | Skreślony |

**Wartość oceny (`value`):** `20`, `30`, `35`, `40`, `45`, `50`
(inne wartości, np. 37 lub 1.5, zostaną odrzucone z błędem 400)

**Typ oceny (`type`):**
| Wartość | Znaczenie |
|---|---|
| `0` | Egzamin |
| `1` | Zaliczenie |
| `2` | Zaliczenie z oceną |

---

## Walidacja danych

Walidacja realizowana przez **FluentValidation** z polskimi komunikatami błędów.

### Student – reguły walidacji
- `firstName`, `lastName` — wymagane, max 100 znaków
- `email` — wymagany, poprawny format adresu e-mail
- `pesel` — wymagany, dokładnie 11 cyfr
- `programCode` — wymagany
- `yearOfStudy` — wartość od 1 do 5

### Ocena – reguły walidacji
- `courseId`, `lecturerId`, `academicYearId` — wymagane, muszą istnieć w bazie
- `value` — musi być jedną z dozwolonych wartości: 20, 30, 35, 40, 45, 50
- `issueDate` — wymagana, nie może być datą przyszłą

Błędy walidacji zwracane są jako HTTP **400 Bad Request** z listą komunikatów dla każdego pola.

---

## Testy

Projekt zawiera **18 testów integracyjnych** uruchamianych za pomocą `WebApplicationFactory` — testują prawdziwą aplikację z bazą SQLite in-memory.

### Testy autoryzacji (AuthIntegrationTests)
- Rejestracja z poprawnymi danymi zwraca tokeny
- Logowanie z poprawnymi danymi zwraca tokeny
- Logowanie z błędnymi danymi zwraca błąd
- Odświeżenie tokenu zwraca nowy zestaw tokenów

### Testy studentów (StudentsIntegrationTests)
- Odczyt listy studentów bez tokenu zwraca 200 OK
- Dodanie studenta z tokenem zwraca 201 Created
- Dodanie studenta bez tokenu zwraca 401 Unauthorized
- Dodanie studenta z błędnymi danymi zwraca 400 Bad Request
- Pobranie nieistniejącego studenta zwraca 404 Not Found
- Edycja studenta przez innego użytkownika zwraca 403 Forbidden
- Usunięcie studenta przez twórcę zwraca 204 No Content

Wynik: ✅ **18/18 testów przechodzi**

---

## Technologie

| Technologia | Wersja | Zastosowanie |
|---|---|---|
| ASP.NET Core | 9.0 | Framework webowy |
| Entity Framework Core | 9.0 | ORM, migracje bazy danych |
| SQLite | — | Baza danych |
| ASP.NET Core Identity | 9.0 | Zarządzanie użytkownikami i rolami |
| JWT Bearer | 9.0 | Autoryzacja tokenowa |
| FluentValidation | 11.3 | Walidacja danych wejściowych |
| AutoMapper | 12.0 | Mapowanie encji na DTO |
| Swashbuckle (Swagger) | 6.9 | Dokumentacja i testowanie API |
| xUnit | 2.4 | Framework testowy |
| WebApplicationFactory | 9.0 | Testy integracyjne |
