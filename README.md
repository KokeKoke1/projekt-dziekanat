# Projekt Dziekanat – Backend

Repozytorium: https://github.com/KokeKoke1/projekt-dziekanat

Projekt zaliczeniowy z przedmiotu Programowanie Aplikacji Backend. Aplikacja REST API do zarządzania uczelnią (studenci, wykładowcy, oceny, przedmioty) zrealizowana w ASP.NET Core 9 z wykorzystaniem wzorca Clean Architecture.

---

## Jak uruchomić

Wymagania: .NET 9 SDK

```
dotnet run --project Web/Web.csproj
```

Aplikacja startuje pod adresem `https://localhost:7077` (lub `http://localhost:5058`).

Swagger UI dostępny pod: `https://localhost:7077/swagger`

---

## Dane testowe

Po uruchomieniu aplikacja automatycznie ładuje przykładowe dane:

**Studenci:**
| Imię i nazwisko | Kierunek | Rok | Status |
|---|---|---|---|
| Marek Wiśniewski | INF | 3 | Aktywny |
| Karolina Zając | INF | 2 | Aktywny |
| Piotr Lewandowski | ZIF | 1 | Aktywny |
| Natalia Kowalczyk | INF | 2 | Aktywny |
| Bartosz Maj | EIT | 1 | Aktywny |
| Aleksandra Dąbrowska | ZIF | 3 | Absolwent |

**Wykładowcy:** Jan Kowalski (dr hab.), Anna Nowak (prof. dr hab.), Tomasz Witkowski (mgr)

**Przedmioty:** Programowanie obiektowe, Bazy danych, Matematyka dyskretna, Sieci komputerowe, Technologie webowe, Algorytmy i struktury danych

**Lata akademickie:** 2023/2024, 2024/2025

Żeby zobaczyć ID wszystkich danych pomocniczych (potrzebne do wystawiania ocen):

```
GET /api/debug
```

---

## Endpointy

### Studenci

| Metoda | Ścieżka | Opis |
|---|---|---|
| GET | `/api/students?page=1&size=10` | Lista studentów z paginacją |
| GET | `/api/students/{id}` | Szczegóły studenta + oceny |
| POST | `/api/students` | Dodaj studenta |
| PUT | `/api/students/{id}` | Aktualizuj studenta |
| DELETE | `/api/students/{id}` | Usuń studenta |
| GET | `/api/students/{id}/grades` | Oceny studenta |
| POST | `/api/students/{id}/grades` | Wystaw ocenę |
| PUT | `/api/students/{id}/grades/{gradeId}` | Edytuj ocenę |

### Przykład – dodanie studenta

```json
POST /api/students
{
  "firstName": "Jakub",
  "lastName": "Nowicki",
  "email": "j.nowicki@student.wsei.edu.pl",
  "pesel": "05110912345",
  "programCode": "INF",
  "yearOfStudy": 1,
  "status": 0
}
```

### Przykład – wystawienie oceny

```json
POST /api/students/{studentId}/grades
{
  "courseId": "...",
  "lecturerId": "...",
  "academicYearId": "...",
  "value": 45,
  "type": 0,
  "issueDate": "2025-06-01"
}
```

Wartości ocen (`value`): 20, 30, 35, 40, 45, 50

Typy ocen (`type`): 0 = Egzamin, 1 = Zaliczenie, 2 = Zaliczenie z oceną

Statusy studenta (`status`): 0 = Aktywny, 1 = Zawieszony, 2 = Absolwent, 3 = Skreślony

---

## Struktura projektu

```
ApplicationCore/     – encje, interfejsy, DTOs, walidatory, serwisy
Infrastructure/      – repozytoria in-memory, Unit of Work
Web/                 – kontrolery REST API, konfiguracja, seed data
UnitTest/            – testy jednostkowe
```

---

## Technologie

- ASP.NET Core 9
- FluentValidation – walidacja danych wejściowych
- AutoMapper – mapowanie encji na DTO
- Swagger (Swashbuckle) – dokumentacja API
- xUnit – testy jednostkowe
- Architektura: Clean Architecture + wzorzec Repository + Unit of Work
