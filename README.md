# System Dziekanatu – Backend API

**Autor:** KokeKoke1

**Repozytorium:** https://github.com/KokeKoke1/projekt-dziekanat

---

## Zrealizowane funkcje

| Funkcja | Opis |
|---|---|
| **Zarządzanie studentami** | CRUD – lista z paginacją, szczegóły, dodawanie, edycja, usuwanie |
| **Zarządzanie ocenami** | Wystawianie ocen studentowi, pobieranie listy ocen, edycja oceny (tylko wartość/data/typ) |
| **Rejestracja i logowanie** | Rejestracja nowego konta, logowanie, wydawanie tokenu JWT |
| **Refresh Token** | Odświeżanie wygasłego tokenu dostępu bez ponownego logowania |
| **Role i uprawnienia** | Role: Admin, Pracownik, User. Edycja/usuwanie tylko przez twórcę rekordu lub admina |
| **Walidacja danych** | FluentValidation – walidacja DTO studentów i ocen z polskimi komunikatami błędów |
| **Obsługa wyjątków** | Globalny handler zwracający ustandaryzowane odpowiedzi błędów (RFC 7807) |
| **Dane przykładowe** | Seeder inicjuje bazę przy starcie: 2 konta, 3 role, 6 studentów, 3 wykładowców, 6 przedmiotów, 2 lata akademickie, 7 ocen |
| **Testy integracyjne** | 18 testów (auth + CRUD studentów, w tym autoryzacja i walidacja) |

---

## Uruchomienie projektu

Wymagania: .NET 9 SDK

```bash
git clone https://github.com/KokeKoke1/projekt-dziekanat
cd projekt-dziekanat
dotnet run --project Web/Web.csproj
```

Aplikacja startuje pod adresem **http://localhost:5058**

Swagger UI: **http://localhost:5058/swagger**

Baza SQLite tworzy się automatycznie przy pierwszym uruchomieniu (`university.db`).

---

## Domyślne konta

| Email | Hasło | Rola |
|---|---|---|
| `admin@wsei.edu.pl` | `Admin@123!` | Admin |
| `dziekanat@wsei.edu.pl` | `Dziekanat@123!` | Pracownik |

---

## Endpointy API

### Autoryzacja
| Metoda | Ścieżka | Opis |
|---|---|---|
| POST | `/api/auth/register` | Rejestracja nowego użytkownika |
| POST | `/api/auth/login` | Logowanie, zwraca JWT + refresh token |
| POST | `/api/auth/refresh` | Odświeżenie tokenu |

### Studenci
| Metoda | Ścieżka | Dostęp | Opis |
|---|---|---|---|
| GET | `/api/students?page=1&size=10` | Publiczny | Lista studentów z paginacją |
| GET | `/api/students/{id}` | Publiczny | Szczegóły studenta z ocenami |
| POST | `/api/students` | Zalogowany | Dodaj studenta |
| PUT | `/api/students/{id}` | Twórca lub Admin | Aktualizuj studenta |
| DELETE | `/api/students/{id}` | Twórca lub Admin | Usuń studenta |
| GET | `/api/students/{id}/grades` | Publiczny | Oceny studenta |
| POST | `/api/students/{id}/grades` | Zalogowany | Wystaw ocenę |
| PUT | `/api/students/{id}/grades/{gradeId}` | Twórca lub Admin | Edytuj ocenę |

### Debug
| Metoda | Ścieżka | Opis |
|---|---|---|
| GET | `/api/debug` | ID kursów, wykładowców, lat akademickich |

---

## Przykładowe żądania

### Logowanie
```json
POST /api/auth/login
{
  "email": "admin@wsei.edu.pl",
  "password": "Admin@123!"
}
```

### Dodanie studenta (wymaga Bearer token)
```json
POST /api/students
Authorization: Bearer {token}
{
  "firstName": "Jan",
  "lastName": "Kowalski",
  "email": "j.kowalski@student.wsei.edu.pl",
  "pesel": "03010134999",
  "programCode": "INF",
  "yearOfStudy": 2,
  "status": 0
}
```

**Wartości statusu:** 0=Aktywny, 1=Zawieszony, 2=Absolwent, 3=Skreślony

**Wartości oceny:** 20, 30, 35, 40, 45, 50

**Typy oceny:** 0=Egzamin, 1=Zaliczenie, 2=Zaliczenie z oceną

---

## Technologie

- ASP.NET Core 9
- Entity Framework Core 9 + SQLite
- ASP.NET Core Identity
- JWT Bearer + Refresh Token
- FluentValidation
- AutoMapper
- Swagger (Swashbuckle)
- xUnit + WebApplicationFactory (testy integracyjne)
- Clean Architecture (ApplicationCore / Infrastructure / Web / UnitTest)

---

## Uruchomienie testów

```bash
dotnet test UnitTest/UnitTest.csproj
```
