# HospitalApi — APBD Tutorial 8

Aplikacja WebApi (.NET 9 + EF Core, podejście **Database First**) rozwiązująca zadania z Tutorial 8.

## Wymagania
- .NET SDK 9.0
- SQL Server (LocalDB / Express / pełny)
- (do scaffoldu) `dotnet tool install --global dotnet-ef`

## Zad1 — baza + scaffold

1. Utwórz bazę uruchamiając dostarczony `create.sql` (np. w SSMS lub `sqlcmd`).
   W projekcie używana jest baza `HospitalDb` — connection string w `appsettings.json`.
   Dostosuj `Server=...` do swojej instancji, np.:
   - LocalDB: `Server=(localdb)\MSSQLLocalDB;Database=HospitalDb;Trusted_Connection=True;TrustServerCertificate=True;`
   - SQL Express: `Server=.\SQLEXPRESS;Database=HospitalDb;Trusted_Connection=True;TrustServerCertificate=True;`

2. Operacja scaffold (Database First) — wygeneruje kontekst i encje z istniejących tabel:

   ```bash
   dotnet ef dbcontext scaffold \
     "Server=(localdb)\MSSQLLocalDB;Database=HospitalDb;Trusted_Connection=True;TrustServerCertificate=True;" \
     Microsoft.EntityFrameworkCore.SqlServer \
     --output-dir Models \
     --context-dir Data \
     --context HospitalContext \
     --use-database-names \
     --no-onconfiguring \
     --force
   ```

   > UWAGA: ten projekt zawiera już ręcznie napisane, równoważne scaffoldowi modele
   > (`Models/*.cs`) oraz kontekst (`Data/HospitalContext.cs`), więc kompiluje się
   > i działa od razu, bez konieczności scaffoldu. Komenda powyżej jest wymagana
   > formalnie przez treść zadania — możesz ją odpalić, by wygenerować je z bazy.
   > Jeśli scaffoldujesz na świeżo, usuń ręczne pliki, żeby uniknąć duplikatów klas.

## Uruchomienie

```bash
dotnet restore
dotnet run
```

Swagger: `https://localhost:<port>/swagger`

## Zad2 — GET /api/patients

- `GET /api/patients` — wszyscy pacjenci w formacie z `GET.json`.
- `GET /api/patients?search=an` — filtrowanie po `FirstName` LUB `LastName`
  z użyciem `LIKE %search%` (`EF.Functions.Like`).

## Zad3 — POST /api/patients/{pesel}/bedassignments

Body (format z `POST.json`):

```json
{
  "from": "2026-05-20T14:00:00",
  "to": "2026-05-30T10:00:00",
  "bedType": "Standard",
  "ward": "Kardiologia"
}
```

Logika:
- szuka łóżka danego **typu**, w pokoju należącym do danego **oddziału**,
  które w podanym okresie **nie jest zajęte** (sprawdzenie nakładania się okresów,
  `To = null` traktowane jako "nadal zajęte / bezterminowo"),
- jeśli brak — zwraca **404** z czytelnym, konkretnym komunikatem
  (osobne komunikaty dla: braku pacjenta, braku typu łóżka, braku oddziału,
  braku wolnego łóżka),
- w razie sukcesu tworzy przypisanie i zwraca **201 Created**.
