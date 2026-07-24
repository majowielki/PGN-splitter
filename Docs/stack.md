# Analiza stacku technologicznego — CyberLosowanie

Dokument opisuje pełny stos technologiczny projektu, strukturę repozytorium
oraz przepływ danych. Stanowi punkt wejścia dla nowych osób i bazę dla
[`best-practices.md`](./best-practices.md) oraz [`code-review.md`](./code-review.md).

## 1. Ogólny obraz

CyberLosowanie to aplikacja typu **losowanie prezentów (Secret Santa)**:
uczestnicy ("cyberki") są przypisywani użytkownikom, a algorytm dobiera parę
obdarowujący → obdarowany z uwzględnieniem list wykluczeń (`BannedCyberki`).

Repozytorium jest **monorepo** z dwoma częściami:

```
/
├── API/                          # Backend ASP.NET Core (.NET 10) + testy
│   ├── CyberLosowanie.sln
│   ├── src/CyberLosowanie/       # Główny projekt Web API
│   └── tests/CyberLosowanie.Test/# Testy jednostkowe (xUnit)
└── UI/CyberLosowanie.UI/         # Frontend React + Vite + TypeScript
```

Frontend jest budowany do statycznych plików i **serwowany przez backend**
z `wwwroot/` (`app.UseStaticFiles()` + `MapFallbackToFile("index.html")`),
czyli produkcyjnie działa jako jedna aplikacja (SPA + API).

## 2. Backend — ASP.NET Core 8 Web API

### 2.1. Runtime i język

| Element | Wartość | Uwaga |
|---------|---------|-------|
| Target framework | `net10.0` | Projekt główny i testy (ujednolicone) |
| `Nullable` | `disable` (API) / `enable` (testy) | ⚠️ niespójność — włączane w API plik po pliku |
| `ImplicitUsings` | `enable` | |
| Serializacja | System.Text.Json | Jedyny serializer (Newtonsoft usunięty w Fazie 3) |

### 2.2. Kluczowe pakiety NuGet

- **Microsoft.EntityFrameworkCore.SqlServer** 10.0.x — ORM + SQL Server.
- **Microsoft.AspNetCore.Identity.EntityFrameworkCore** — użytkownicy, role, hasła.
- **Microsoft.AspNetCore.Authentication.JwtBearer** — tokeny JWT.
- **Swashbuckle.AspNetCore** — Swagger (tylko w Development).
- **Azure.Identity** + **Azure.Extensions.AspNetCore.Configuration.Secrets** — Key Vault jako
  źródło sekretów w produkcji; aktywowane warunkowo przez `KeyVault:Uri` w `Program.cs`.
  (`Azure.Storage.Blobs` usunięty w Fazie 3 — wróci wraz z implementacją zdjęć w Blob Storage, E6.)

### 2.3. Architektura warstwowa

Klasyczny podział z odwróceniem zależności przez interfejsy:

```
Controller  →  Service (logika biznesowa)  →  Repository  →  DbContext (EF Core)
   │               │
   │               └─ IGiftingService, IAuditService
   └─ zwraca ApiResponse<T>
```

- **Controllers/** — `CyberLosowanieController`, `AuthController`. Cienkie: delegacja
  do serwisu i mapowanie na `ApiResponse<T>`; kształt wejścia egzekwuje automatyczne 400
  z `[ApiController]` (sformatowane fabryką na `ApiResponse`), a tożsamość użytkownika
  pochodzi z claimu JWT (`fullName`), nigdy z query stringa.
- **Services/** — `CyberekService` (orkiestracja + walidacja domenowa), `GiftingService`
  (logika losowania oparta na skojarzeniach dwudzielnych — algorytm Kuhna; użytkownik
  wybiera box, serwer dopuszcza wyłącznie wybory zachowujące możliwość dokończenia
  losowania przez wszystkich), `AuthService` (JWT + Identity), `AuditService` (log do
  tabeli `AuditLogs`).
- **Repositories/** — `CyberekRepository`, `ApplicationUserRepository`
  (dostęp do EF Core, transakcje; `AcquireDrawLockAsync` — `sp_getapplock` serializujący
  sekcję walidacja+zapis losowania na SQL Server).
- **Interfaces/** — kontrakty dla serwisów i repozytoriów (`Interfaces/Services`,
  `Interfaces/Repositories`). Wszystko rejestrowane jako **Scoped** w `Program.cs`.
- **Models/** — encje (`Cyberek`, `ApplicationUser`, `AuditLog`) + `Models/Dto/`.
- **Exceptions/** — wyjątki domenowe (`CyberekNotFoundException`,
  `InvalidGiftAssignmentException`, `GiftTargetUnavailableException` → 409,
  `BusinessValidationException`, `UserNotFoundException`).
- **Middleware/** — `GlobalExceptionHandlingMiddleware` mapuje wyjątki na kody HTTP
  i loguje do audytu.
- **Constants/** — stałe (role, komunikaty błędów).

### 2.4. Przekrojowe mechanizmy (cross-cutting)

- **Jednolity kontrakt odpowiedzi** — `ApiResponse<T>` z `IsSuccess`, `Data`,
  `Message`, `Errors`, `StatusCode`. Fabryki `Success` / `Error` / `ValidationError`.
- **Globalna obsługa wyjątków** — jedno miejsce mapuje typy wyjątków na HTTP
  (404 / 400 / 401 / 500) i dokleja `CorrelationId` (`TraceIdentifier`) oraz `Timestamp`.
- **Audyt** — `IAuditService` loguje info/warning/error do tabeli `AuditLogs`
  (indeksy po `CorrelationId`, `Timestamp`, `LogLevel`, `UserId`).
- **Cache** — `IMemoryCache` na liście cyberków (klucz `all_cyberki`, 30 min),
  inwalidowany po zapisach.
- **Transakcje** — operacje zapisu (`AssignCyberekToUserAsync`, `AssignGiftAsync`)
  używają `BeginTransactionAsync` + retry (do 3 prób) na konflikt unikalnego indeksu.
- **Współbieżność** — filtrowany unikalny indeks na `GiftedCyberekId` gwarantuje,
  że jeden cyberek zostanie obdarowany tylko raz (obsługa `DbUpdateException`).

### 2.5. Baza danych

- **SQL Server**, dostęp przez EF Core, connection string `DefaultConnection`.
- Migracje w `Migrations/`; **auto-migracja na starcie** aplikacji
  (`context.Database.Migrate()` w `Program.cs`).
- Seed danych (8 cyberków) w `OnModelCreating` przez `HasData`.
- `IdentityDbContext<ApplicationUser>` — tabele Identity + `Cyberki` + `AuditLogs`.
- `Cyberek.BannedCyberki` to `List<int>` (primitive collection EF Core 8).

### 2.6. Bezpieczeństwo / Auth

- **JWT Bearer**, klucz z konfiguracji `ApiSettings:Secret`, token ważny 7 dni,
  claimy: `fullName`, `id`, `cyberekId`, `giftedCyberekId`.
- ASP.NET **Identity** — hasła, lockout (5 prób / 15 min).
  ⚠️ Wymagania hasła są obecnie **wyłączone** (długość 1, brak cyfr/wielkich liter).
- **CORS** — w Development `AllowAnyOrigin`, w Production placeholder
  `https://yourdomain.com` (do uzupełnienia).
- Endpoints chronione `[Authorize]` (kontroler `CyberLosowanie`).

## 3. Frontend — React + Vite + TypeScript

### 3.1. Runtime i build

| Element | Wartość |
|---------|---------|
| Framework | React 18.3 |
| Język | TypeScript 5.6, `strict: true`, `noUnusedLocals/Parameters` |
| Bundler | Vite 5 (`@vitejs/plugin-react`) |
| Alias | `@/*` → `./src/*` |
| Lint | ESLint 9 (flat config) + typescript-eslint + react-hooks + react-refresh |

### 3.2. Biblioteki

- **State management**: Redux Toolkit + **RTK Query** (`createApi`) do wołań API
  + **redux-persist** (whitelist: `userAuthStore`, `cyberekItemStore`).
- **Routing**: react-router-dom 7 (`createBrowserRouter`, flagi `future` v7).
- **UI**: Tailwind CSS 3 + **shadcn/ui** (styl *new-york*, baza *zinc*) +
  Radix UI (label, slot, toast) + `lucide-react` + `embla-carousel-react`.
- **HTTP/Auth**: RTK Query `fetchBaseQuery` (token z `localStorage`), `axios`,
  `jwt-decode`.
- **Klasy CSS**: `clsx` + `tailwind-merge` + `class-variance-authority`.

### 3.3. Struktura `src/` (feature-based, od Fazy 4)

```
src/
├── app/               # App (router + ProtectedRoute), store, HomeLayout, Landing, Error
├── features/
│   ├── auth/          # authApi, userSlice, useAuthPersistence, tokenUtils,
│   │                  # Login, Register, LoginOrRegister
│   └── cyberki/       # cyberLosowanieApi, SelectYourCyberek,
│                      # ChooseToBeGiftedCyberek, FinalPage, ProceedButton
├── shared/
│   ├── ui/            # shadcn (button, card, carousel, ...)
│   ├── components/    # Navbar, Logo, Loading, ErrorBoundary, ErrorElement
│   ├── hooks/         # use-toast
│   ├── lib/           # utils (cn), inputHelper
│   └── config/        # env (VITE_*), debugLog, ENDPOINTS (jedyne źródło ścieżek)
├── types/             # userModel, tokenClaims, cyberekModel, apiResponse
└── main.tsx           # Provider + PersistGate + App
```

### 3.4. Przepływ danych (frontend)

1. Użytkownik loguje się → `authApi` → token zapisany w `localStorage`
   + dane usera w Redux (`userSlice`, persystowane).
2. `fetchBaseQuery.prepareHeaders` dokleja `Authorization: Bearer <token>`.
3. Zapytania biznesowe przez `cyberLosowanieApi` (tag `Cyberki` — inwalidacja
   po mutacjach `assignCyberek` / `assignGift`).
4. `ProtectedRoute` + `useAuthPersistence` odtwarzają sesję po odświeżeniu.

## 4. Testy

- **xUnit v3** + **Moq** (mockowanie zależności) + **FluentAssertions** (asercje).
- **coverlet** — pokrycie kodu.
- Zakres: `GiftingServiceTests` (w tym testy własności — symulacje pełnych losowań na
  losowych konfiguracjach oraz test wykonalności realnego seedu), `CyberekServiceTests`,
  `AuthServiceTests`, `GlobalExceptionHandlingMiddlewareTests`, `RepositoryTests`
  (SQLite in-memory), `CyberLosowanieControllerTests`. Frontend: Vitest + RTL.

## 5. Infrastruktura / deployment

- **Azure App Service** (aplikacja pod `*.azurewebsites.net`).
- **Azure Blob Storage** — planowany magazyn zdjęć cyberków (E6, jeszcze nie wdrożony;
  seed używa placeholderów).
- **Azure Key Vault** — sekrety w produkcji; `Program.cs` podpina go warunkowo, gdy
  ustawiono `KeyVault:Uri` (lokalnie: User Secrets).
- Frontend budowany i kopiowany do `wwwroot/` backendu → jeden artefakt.
- **Migracje bazy**: auto-migracja działa tylko w Development (J2). W produkcji
  migracje są osobnym krokiem deploymentu — `dotnet ef database update` albo
  idempotentny skrypt: `dotnet ef migrations script --idempotent -o migrate.sql`
  (uruchamiany na bazie przed podmianą aplikacji).

## 6. Przepływ end-to-end (skrót)

```
[React SPA] --JWT--> [ASP.NET API] --> [Service] --> [Repository/EF] --> [SQL Server]
     |                    |                                 
     |                    └─ GlobalExceptionMiddleware → AuditLogs
     └─ Redux/RTK Query (cache + persist)               → IMemoryCache
```

Szczegóły reguł i rekomendacji: [`best-practices.md`](./best-practices.md).
