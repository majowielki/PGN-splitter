# Najlepsze praktyki — stack CyberLosowanie

Dokument opisuje zasady, których trzymamy się przy rozwoju projektu. Reguły są
**konkretne dla naszego stacku** (ASP.NET Core 8 + EF Core + React/Vite/RTK)
i poparte przykładami z istniejącego kodu. Cel: najpierw poprawić solucję,
potem utrzymać spójność.

Legenda oznaczeń:
- ✅ **Rób tak** — reguła obowiązująca.
- ⛔ **Nie rób** — antywzorzec.
- ⚠️ **Uwaga** — pułapka specyficzna dla naszego kodu.

---

## Część I — Zasady ogólne (całość projektu)

### 1. Spójność ponad osobiste preferencje
✅ Nowy kod ma wyglądać jak kod obok niego: te same nazwy, ten sam układ warstw,
ten sam sposób zwracania błędów. Jeśli wprowadzasz nowy wzorzec, wprowadź go
świadomie i opisz w tym dokumencie — jednorazowy wyjątek to dług.

### 2. Konwencje nazewnictwa
- Backend (C#): `PascalCase` dla typów/metod/properties, `_camelCase` dla pól
  prywatnych, interfejsy z prefiksem `I`. DTO z sufiksem `DTO`.
- Frontend (TS): `camelCase` dla zmiennych/funkcji, `PascalCase` dla komponentów
  i typów, pliki komponentów `PascalCase.tsx`, hooki `useX`.
- Domenowe słownictwo (`Cyberek`, `GiftedCyberekId`, `BannedCyberki`) jest częścią
  API i bazy — **nie tłumaczymy go** ani nie zmieniamy pochopnie.

### 3. Sekrety i konfiguracja
- ⛔ Żadnych sekretów w repo (connection stringi, `ApiSettings:Secret`, klucze Azure).
  Używamy **User Secrets** (dev) i **Azure Key Vault** (prod) — integracja już jest.
- ⚠️ W historii gita wyciekły dane Azure SQL + JWT secret — **wymagają rotacji**.
  Nowe sekrety nigdy nie trafiają do `appsettings.json`.
- Frontend: konfiguracja tylko przez `VITE_*` i moduł `config/`. Nic wrażliwego
  w buildzie frontendu (wszystko trafia do przeglądarki).

### 4. Git / commity / PR
- Małe, tematyczne commity; wiadomości w trybie rozkazującym, opisujące *dlaczego*.
- Jeden PR = jedna logiczna zmiana. PR bez opisu i bez przejścia self-review
  (patrz [`code-review.md`](./code-review.md)) nie wchodzi.
- Nie commitujemy artefaktów buildu (`bin/`, `obj/`, `dist/`, `node_modules/`) —
  pilnuje tego `.gitignore`.

---

## Część II — Backend (ASP.NET Core 8 + EF Core)

### 5. Nullable reference types — włączać, nie wyłączać
- ⚠️ Projekt główny ma `<Nullable>disable</Nullable>`, testy `enable`. To ukrywa
  całą klasę błędów NRE i psuje spójność.
- ✅ Docelowo: włączyć `Nullable` w projekcie API i przechodzić plik po pliku
  (można lokalnie `#nullable enable` na starcie migracji). Nowe pliki piszemy
  nullable-aware od razu.
- ✅ Sygnalizuj intencję: `string?` gdy null jest dozwolony; nie „uciszaj”
  ostrzeżeń operatorem `!` bez powodu.

### 6. Warstwy — trzymaj odpowiedzialności rozdzielone
- **Controller**: walidacja `ModelState`, wywołanie serwisu, zwrot `ApiResponse<T>`.
  ⛔ Zero logiki biznesowej i zero EF Core w kontrolerze.
- **Service**: logika biznesowa, orkiestracja repozytoriów, walidacja domenowa,
  audyt, cache, transakcje.
- **Repository**: wyłącznie dostęp do danych (EF Core), transakcje. Bez reguł biznesowych.
- ✅ Zależności zawsze przez interfejs (`ICyberekService`, `ICyberekRepository`),
  wstrzykiwane w konstruktorze i chronione `?? throw new ArgumentNullException(...)`
  — tak jak w istniejących serwisach.

### 7. Dependency Injection — poprawny lifetime
- ✅ Serwisy i repozytoria: **Scoped** (jak teraz) — bo zależą od `DbContext`.
- ⚠️ `GiftingService` trzyma `Random` jako pole. Przy Scoped to działa, ale
  `Random` nie jest thread-safe — nie promuj tego serwisu do Singletona bez zamiany
  na `Random.Shared`. Dla powtarzalnych testów rozważ wstrzykiwaną abstrakcję losowości.
- ⛔ Nie wstrzykuj Scoped do Singletona (captive dependency).

### 8. Kontrakt odpowiedzi API — jeden format
- ✅ **Każdy** endpoint zwraca `ApiResponse<T>` (`Success` / `Error` / `ValidationError`).
  Utrzymuje to spójność z frontendem, który tego oczekuje.
- ✅ Dokumentuj kody odpowiedzi atrybutami `[ProducesResponseType(...)]` — wzorzec
  jest już stosowany w `CyberLosowanieController`. Nowe endpointy tak samo.
- ✅ Poprawne kody: `200` sukces, `400` walidacja, `401` auth, `404` brak zasobu,
  `409` konflikt stanu (np. „user already has cyberek”), `500` błąd nieoczekiwany.

### 9. Obsługa błędów — wyjątki domenowe + globalny middleware
- ✅ Rzucaj **wyjątki domenowe** (`CyberekNotFoundException`,
  `InvalidGiftAssignmentException`, `BusinessValidationException`) — globalny
  `GlobalExceptionHandlingMiddleware` zmapuje je na kody HTTP.
- ⛔ Nie łap `Exception` w kontrolerze, żeby zwrócić 500 — od tego jest middleware.
- ⚠️ Antywzorzec obecny w kodzie: `catch (InvalidOperationException ex) when
  (ex.Message.Contains("already"))` w kontrolerze. Sterowanie przepływem po
  **treści komunikatu** jest kruche (łamie się przy zmianie tekstu / i18n).
  ✅ Zamiast tego: dedykowany typ wyjątku lub jawny wynik z serwisu (np. enum/rezultat).
- ✅ Loguj z `CorrelationId` (`TraceIdentifier`) — middleware już to dokleja.

### 10. Async/await — do końca łańcucha
- ✅ Wszystkie operacje I/O (DB, HTTP) są `async` i `await`-owane. Metody kończą się na `Async`.
- ⛔ Nigdy `.Result` / `.Wait()` / `async void` (poza handlerami zdarzeń).
- ⚠️ **Fire-and-forget jest niebezpieczny z zależnościami Scoped.** W
  `GlobalExceptionHandlingMiddleware` audyt idzie przez `_ = Task.Run(async () => ...
  auditService.LogErrorAsync(...))`, gdzie `auditService` jest Scoped i po zakończeniu
  requestu jego `DbContext` może zostać zwolniony → wyjątek `ObjectDisposedException`.
  ✅ Jeśli logowanie ma być asynchroniczne poza cyklem żądania, użyj
  `IServiceScopeFactory` i utwórz własny scope wewnątrz `Task.Run`, albo loguj
  synchronicznie w obrębie żądania.

### 11. Walidacja — warstwowo, bez powtórzeń
- ✅ Wejście HTTP: atrybuty DataAnnotations na DTO/parametrach (`[Required]`,
  `[Range]`, `[StringLength]`, `[Url]`) + `ModelState`. Reguły biznesowe:
  `IValidationService` w warstwie serwisu.
- ⚠️ W `CyberLosowanieController` sprawdzenie `string.IsNullOrWhiteSpace(userName)`
  jest zduplikowane w kontrolerze i w serwisie. ✅ Ustal jedno źródło prawdy
  (preferencyjnie `[Required]` + walidacja serwisowa) i nie powielaj.

### 12. Entity Framework Core
- ✅ Zapisy zmieniające wiele encji → **transakcja** (`BeginTransactionAsync`),
  jak w `AssignGiftAsync`. Po sukcesie **inwaliduj cache** (`_cache.Remove(...)`).
- ✅ Współbieżność egzekwuj w bazie: filtrowany unikalny indeks na `GiftedCyberekId`
  + obsługa `DbUpdateException` z retry — wzorzec już zaimplementowany, trzymaj go.
- ⚠️ `IsUniqueGiftConflict` rozpoznaje konflikt po treści komunikatu
  (`message.Contains("UNIQUE")`). Kruche i zależne od dostawcy. ✅ Preferuj sprawdzenie
  `SqlException.Number` (2601/2627 dla SQL Server) zamiast tekstu.
- ✅ Zapytania odczytu, które nie są modyfikowane → rozważ `AsNoTracking()`.
- ⛔ Uważaj na N+1 — ładuj powiązania świadomie (`Include`), nie w pętli.
- ⚠️ **Auto-migracja na starcie** (`context.Database.Migrate()` w `Program.cs`) jest
  wygodna w dev, ale ryzykowna produkcyjnie (wiele instancji App Service może
  migrować równocześnie; brak kontroli nad rollbackiem). ✅ Docelowo: migracje jako
  osobny, kontrolowany krok deploymentu.

### 13. Bezpieczeństwo
- ⚠️ **Polityka haseł jest wyłączona** w `Program.cs` (komentarz mówi „Improve
  password security”, a kod ustawia `RequiredLength = 1`, bez cyfr/wielkości).
  ✅ Przywróć rozsądne minimum (długość ≥ 8, złożoność) — to bloker bezpieczeństwa.
- ⚠️ **CORS produkcyjny** wskazuje na placeholder `https://yourdomain.com`.
  ✅ Ustaw realne origimy z konfiguracji przed wdrożeniem.
- ⚠️ **Niespójność podpisu JWT**: `AuthService.GenerateJwtToken` używa
  `Encoding.ASCII.GetBytes(secretKey)`, a walidacja w `Program.cs` używa
  `Encoding.UTF8.GetBytes(key)`. Dla znaków ASCII działa, ale dla sekretu z
  narodowymi znakami tokeny przestaną się walidować. ✅ Ujednolić na `UTF8`.
- ✅ `[Authorize]` na wszystkich endpointach operujących na danych. Publiczne
  tylko `login` / `register`.
- ⛔ Nie zwracaj szczegółów wyjątku produkcyjnie — middleware już ukrywa je poza Development.
- ✅ Waliduj i ograniczaj dane wejściowe (długości, zakresy) na wejściu.

### 14. Logowanie i audyt
- ✅ `ILogger<T>` z **structured logging** (`_logger.LogError(ex, "... {Id}", id)`),
  nie interpolacja stringów w szablonie.
- ✅ Zdarzenia biznesowe (login, przypisanie, konflikt) → `IAuditService`.
- ⛔ Nie loguj sekretów, haseł, pełnych tokenów ani PII w treści logu.

### 15. API versioning i dokumentacja
- ⚠️ `AddApiVersioning()` jest włączone, ale trasy nie są wersjonowane.
  ✅ Albo faktycznie wersjonuj (`/api/v1/...`, atrybuty `[ApiVersion]`), albo usuń,
  żeby nie sugerować możliwości, której nie ma.
- ✅ Utrzymuj `[ProducesResponseType]` — zasilają Swaggera i kontrakt dla frontu.

### 16. Testy backendu (xUnit + Moq + FluentAssertions)
- ✅ Wzorzec **Arrange-Act-Assert**, asercje przez FluentAssertions
  (`result.Should().Be(...)`), zależności przez Moq.
- ✅ Priorytet pokrycia: logika losowania (`GiftingService` — backtracking, wykluczenia,
  brak wolnych celów), ścieżki błędów w serwisach, walidacja kontrolera.
- ✅ Testuj przypadki brzegowe: brak dostępnych celów, konflikt współbieżności,
  self-gift, pełne wykluczenie.
- ⚠️ Ujednolić target frameworka testów z projektem głównym (`net8.0` vs `net9.0`).
- ⛔ Testy nie dotykają realnej bazy ani sieci — mockuj repozytoria/serwisy.

---

## Część III — Frontend (React + TypeScript + Vite + RTK)

### 17. TypeScript — strict znaczy strict
- ✅ `strict` jest włączony — utrzymuj. Preferuj precyzyjne typy nad `any`.
- ⚠️ W kodzie są punkty do poprawy: `as any` na flagach routera w `App.tsx`
  oraz `transformResponse: (response: unknown) => response` bez typu w RTK Query.
  ✅ Typuj odpowiedzi API (`ApiResponse<Cyberek[]>` itd.) zamiast `unknown`/`any` —
  to eliminuje błędy na styku z backendem.
- ✅ Modele wejścia/wyjścia API trzymaj w `interfaces/` i reużywaj po froncie.

### 18. Zarządzanie stanem — RTK Query do serwera, slice do UI
- ✅ **Dane z serwera** → wyłącznie RTK Query (`createApi`), z tagami do inwalidacji
  (`providesTags` / `invalidatesTags` — wzorzec `Cyberki` już jest). Nie duplikuj
  danych serwerowych w slice’ach ręcznie.
- ✅ **Stan UI / sesja** → slice’y (`userSlice` itd.), persystowane wybiórczo
  (whitelist w `store.ts`).
- ⚠️ Token żyje w `localStorage`, a dane usera w redux-persist — dwa źródła prawdy.
  Pilnuj, by logout czyścił **oba** (token + persist), inaczej zostaje „duch sesji”.

### 19. Bezpieczeństwo frontendu
- ⚠️ Token JWT w `localStorage` jest podatny na kradzież przez XSS. Skoro API i SPA
  są serwowane z jednego origin, ✅ rozważ docelowo token w **httpOnly cookie**.
  Do tego czasu: rygorystycznie unikaj wstrzykiwania niezaufanego HTML
  (`dangerouslySetInnerHTML`) i trzymaj zależności zaktualizowane.
- ⛔ Nigdy nie umieszczaj sekretów w kodzie frontendu — wszystko w buildzie jest jawne.
- ✅ `debugLog` włączaj tylko flagą `VITE_ENABLE_DEBUG_LOGS`; produkcyjnie logi off.

### 20. Komponenty React
- ✅ Komponenty funkcyjne + hooki. Reguły hooków egzekwuje ESLint (`react-hooks`) —
  nie wyłączaj tej reguły.
- ✅ Poprawne tablice zależności w `useEffect`/`useMemo`/`useCallback`.
- ✅ Komponenty prezentacyjne w `components/`, prymitywy shadcn w `components/ui/`
  (nie modyfikuj generowanych plików shadcn ad-hoc — zmieniaj przez warianty CVA).
- ✅ Obsługuj stany: ładowanie (`Loading`/`Skeleton`), błąd (`ErrorBoundary`/
  `ErrorElement`), pusto. Nie zakładaj „happy path”.
- ⛔ Zero logiki fetchowania w komponencie ręcznie (fetch/axios) tam, gdzie jest hook
  RTK Query — używaj wygenerowanych hooków (`useGetCyberkiQuery` itd.).

### 21. Styling (Tailwind + shadcn)
- ✅ Klasy warunkowe składaj przez `cn()` (clsx + tailwind-merge) — unikasz konfliktów klas.
- ✅ Warianty komponentów przez `class-variance-authority`, nie stringowe sklejki.
- ✅ Trzymaj się skali z konfiguracji Tailwind (spacing/kolory), nie magicznych wartości.

### 22. Routing i konfiguracja
- ✅ Trasy w jednym miejscu (`App.tsx` / `pages`), chronione przez `ProtectedRoute`.
- ✅ Cała konfiguracja środowiskowa przez moduł `config/` i `VITE_*` — nie rozsiewaj
  `import.meta.env` po komponentach.
- ✅ Ścieżki importów przez alias `@/` (nie `../../../`).

### 23. Jakość i lint frontendu
- ✅ `npm run lint` i `npm run build` (który robi `tsc -b`) muszą przechodzić przed PR.
  Traktuj ostrzeżenia TS jak błędy.
- ⚠️ Brakuje testów frontendu. ✅ Rozważ dodanie Vitest + React Testing Library dla
  helperów (`inputHelper`, `userStateHelper`) i kluczowych komponentów przy rozbudowie.

---

## Znane problemy do naprawienia (backlog jakości)

Lista wychwycona podczas analizy — dobry punkt startu do „najpierw poprawić solucję”.
Priorytety wg skali z [`code-review.md`](./code-review.md).

| # | Problem | Plik | Waga |
|---|---------|------|------|
| 1 | Polityka haseł wyłączona mimo komentarza „Improve password security” | `API/.../Program.cs` | **Bloker** |
| 2 | Rotacja wyciekniętych sekretów (Azure SQL + JWT) z historii gita | infra / repo | **Bloker** |
| 3 | CORS produkcyjny na placeholderze `https://yourdomain.com` | `API/.../Program.cs` | **Major** |
| 4 | Niespójność podpisu JWT: `Encoding.ASCII` vs `UTF8` | `AuthService.cs` / `Program.cs` | **Major** |
| 5 | Fire-and-forget audyt ze Scoped `DbContext` (ryzyko `ObjectDisposedException`) | `GlobalExceptionHandlingMiddleware.cs` | **Major** |
| 6 | `Nullable disable` w projekcie API (niespójność z testami) | `CyberLosowanie.csproj` | **Major** |
| 7 | Sterowanie przepływem po treści komunikatu wyjątku (`Contains("already")`) | `CyberLosowanieController.cs`, `CyberekService.cs` | **Mid** |
| 8 | Wykrywanie konfliktu unikalności po tekście zamiast `SqlException.Number` | `CyberekService.cs` | **Mid** |
| 9 | Rozjazd targetów .NET (API `net8.0` vs testy `net9.0`) | `*.csproj` | **Mid** |
| 10 | Auto-migracja na starcie zamiast kroku deploymentu | `Program.cs` | **Mid** |
| 11 | API versioning włączony, ale nieużywany na trasach | `Program.cs` | **Minor** |
| 12 | Brak typowania odpowiedzi RTK Query (`unknown`), `as any` w routerze | `apis/*.ts`, `App.tsx` | **Minor** |
| 13 | Zduplikowana walidacja `userName` (kontroler + serwis) | `CyberLosowanieController.cs` | **Minor** |
| 14 | Brak testów frontendu (Vitest/RTL) | `UI/` | **Suggestion** |

> Aktualizuj tę tabelę w miarę zamykania pozycji — to wspólny „stan zdrowia” solucji.
