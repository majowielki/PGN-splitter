# Plan implementacji — PGN Splitter

Dokument opisuje pełny plan budowy aplikacji **PGN Splitter**: narzędzia, które
przyjmuje **jeden lub więcej** plików PGN z repertuarem szachowym (z zagnieżdżonymi
wariantami), każdy oznaczony jako repertuar **białych** albo **czarnych**, rozbija
je na **unikalne, pojedyncze linie** i zwraca jeden plik PGN, w którym linie są
ułożone **losowo — zarówno co do kolejności, jak i co do koloru figur** — pod import
do Chessable, żeby ćwiczenie nie szło liniowo wariant po wariancie ani blokami
jednego koloru.

Stack i konwencje są analogiczne do projektu CyberLosowanie — patrz
[`stack.md`](./stack.md), [`best-practices.md`](./best-practices.md),
[`code-review.md`](./code-review.md) — ale w wersji **odchudzonej o wszystko,
czego ten projekt nie potrzebuje** (sekcja 3).

---

## 1. Cel i wymagania

### 1.1. Wymagania funkcjonalne

1. Użytkownik dodaje **jeden lub wiele** plików PGN (repertuary z wariantami,
   potencjalnie spore — megabajty) i dla **każdego** zaznacza kolor: **białe**
   albo **czarne**.
2. Backend rozbija drzewo wariantów każdego pliku na pojedyncze linie (każda
   linia = ścieżka od pierwszego ruchu do liścia drzewa) i zbiera je do **jednej
   wspólnej puli**; każda linia zapamiętuje swój kolor.
3. Linie w wyniku są **unikalne** (bez duplikatów); deduplikacja bierze pod uwagę
   kolor — ta sama sekwencja ruchów dla białych i dla czarnych to dwie różne
   linie (inna strona ćwiczy).
4. Linie w pliku wyjściowym są ułożone **losowo — i co do kolejności, i co do
   koloru** (białe i czarne wymieszane): to główny cel aplikacji.
5. Wynik można pobrać jako **jeden** plik `.pgn`; frontend pokazuje statystyki
   (liczba plików i gier wejściowych, liczba wyodrębnionych linii z podziałem na
   kolory, liczba usuniętych duplikatów i prefiksów).

### 1.2. Wymagania niefunkcjonalne

- Aplikacja bezstanowa — niczego nie zapamiętuje między żądaniami.
- Obsługa plików do **20 MB** (limit walidowany na froncie i backendzie).
- Poprawna obsługa pełnej składni PGN: tagi `[...]`, komentarze `{...}`,
  warianty `(...)` zagnieżdżone dowolnie głęboko, NAG-i `$n`, numeracja ruchów,
  wynik partii, wiele gier w jednym pliku.
- Deterministyczność na życzenie: opcjonalny seed losowania (przydatny w testach
  i do odtworzenia tego samego wyniku).

### 1.3. Świadomie poza zakresem (v1)

- Konta użytkowników, logowanie, historia konwersji.
- Walidacja legalności ruchów (nie jest potrzebna do rozbicia struktury).
- Edycja/podgląd linii na szachownicy.
- Wykrywanie transpozycji (dwie różne sekwencje ruchów prowadzące do tej samej
  pozycji to **różne linie** — tak samo traktuje je Chessable).
- Automatyczne wykrywanie koloru z treści PGN — kolor deklaruje użytkownik przy
  każdym pliku (tag `[White]`/`[Black]` w repertuarach bywa pusty lub mylący).

---

## 2. Kluczowe decyzje projektowe

### 2.1. Czy potrzebujemy bazy danych? — **Nie**

Aplikacja jest czystą funkcją: `PGN wejściowy → PGN wyjściowy`. Nie ma stanu do
utrwalenia, nie ma użytkowników, nie ma współbieżnych zapisów. Wnioski:

- ⛔ Brak SQL Server, EF Core, migracji, repozytoriów.
- ⛔ Brak Identity / JWT / Key Vault — nie ma czego chronić ani jakich sekretów
  przechowywać (aplikacja nie ma żadnego sekretu).
- ✅ Cała „warstwa danych" znika; zostaje `Controller → Service` z logiką
  domenową w serwisach.

Gdyby w przyszłości pojawiła się potrzeba (np. zapisywanie repertuarów), bazę
dodamy wtedy — nie projektujemy jej „na zapas".

### 2.2. Parser PGN — własny, bez zewnętrznej biblioteki

Rozważane opcje:

| Opcja | Ocena |
|---|---|
| Gotowa biblioteka .NET (ChessDotNet, Gera.Chess, pgn-parsery z NuGet) | ⛔ Ekosystem .NET nie ma dojrzałego, utrzymywanego parsera PGN z pełną obsługą zagnieżdżonych wariantów (RAV), komentarzy i NAG-ów. Istniejące paczki są porzucone lub obsługują tylko główną linię. Ryzyko zależności > zysk. |
| Silnik szachowy + walidacja ruchów | ⛔ Niepotrzebne — do rozbicia linii wystarczy **struktura** tekstu PGN, nie semantyka szachowa. |
| **Własny tokenizer + parser** | ✅ Gramatyka PGN jest mała i dobrze udokumentowana (standard PGN, sekcja movetext). To ~2 niewielkie klasy, w pełni pod naszą kontrolą i łatwe do wyczerpującego przetestowania. **Wybieramy to.** |

Konsekwencja: **serce projektu to parser i jego testy** — tam idzie największy
nakład jakościowy (testy przypadków brzegowych, property-based „parse → serialize
→ parse" round-trip).

### 2.3. Algorytm rozbicia i losowania

Dla **każdego źródła** (plik + zadeklarowany kolor):

1. **Parsowanie** → drzewo ruchów: każdy węzeł ma ruch, opcjonalne komentarze
   i NAG-i oraz listę kontynuacji (pierwsza = główna linia, kolejne = warianty).
2. **Enumeracja linii** — przejście drzewa i zebranie każdej ścieżki
   korzeń → liść; każda wyodrębniona linia dostaje **kolor źródła**.
   ⚠️ **Iteracyjnie (jawny stos), nie rekurencyjnie** — wrogi lub bardzo głęboko
   zagnieżdżony plik nie może wywalić aplikacji przez `StackOverflowException`
   (którego w .NET nie da się złapać).

Następnie na **wspólnej puli linii ze wszystkich źródeł**:

3. **Deduplikacja** — klucz unikalności to `(kolor, znormalizowana sekwencja
   ruchów SAN)` — bez komentarzy/NAG-ów, żeby ta sama linia z różnymi
   komentarzami nie liczyła się podwójnie, ale z kolorem, bo ta sama sekwencja
   dla białych i czarnych to dwie różne rzeczy do ćwiczenia. Wygrywa pierwsze
   wystąpienie (zachowuje swoje komentarze).
4. **Filtr prefiksów (opcja, domyślnie włączony)** — linia będąca ścisłym
   prefiksem innej linii **tego samego koloru** jest odrzucana (Chessable i tak
   pokryje ją dłuższą linią). Wyjątek: jeśli krótsza linia kończy się
   komentarzem, zostaje — komentarz może nieść treść szkoleniową.
5. **Losowanie** — Fisher–Yates na całej puli **naraz** (białe i czarne
   wymieszane, brak grupowania po kolorze); `Random.Shared` domyślnie,
   `new Random(seed)` gdy podano seed. ⚠️ Zgodnie z best practices: żadnego
   pola `Random` w serwisie — losowość za wstrzykiwaną abstrakcją
   (`IShuffleProvider`), żeby testy były deterministyczne.
6. **Serializacja** — każda linia jako osobna „gra" PGN. Kolor linii jest
   **wprost oznaczony** w nagłówku, żeby przy imporcie było jasne, którą stroną
   się gra: `[Event "<nazwa źródła> — White — line 17/240"]`, plus tag
   `[Color "White"]`/`[Color "Black"]`, `[Result "*"]` + przeniesione istotne
   tagi wejściowe (`FEN`/`SetUp`), ruchy z zachowanymi komentarzami i NAG-ami.
   *(dokładny sposób oznaczenia koloru weryfikujemy przy imporcie do Chessable
   w Fazie 6 — patrz sekcja 6, ryzyko #10.)*

Wiele gier w jednym pliku: każda gra jest rozbijana niezależnie; wszystkie linie
ze wszystkich plików i gier trafiają do jednej puli, na której działają
deduplikacja, filtr prefiksów i losowanie.

### 2.4. Kształt API

Jeden endpoint biznesowy (wersjonowany od początku — w CyberLosowaniu versioning
był włączony, ale nieużywany; tu robimy to konsekwentnie albo wcale — wybieramy
konsekwentnie, bo koszt jest zerowy przy jednym endpoincie):

```
POST /api/v1/pgn/split
Content-Type: application/json
{
  "sources": [                 // ≥1 źródło; każde = jeden plik + jego kolor
    { "name": "e4.pgn",     "pgn": "...", "color": "White" },
    { "name": "caro.pgn",   "pgn": "...", "color": "Black" }
  ],
  "options": {
    "removePrefixLines": true,
    "stripComments": false,    // Chessable importuje komentarze jako notatki
    "stripNags": false,
    "seed": null               // int? — null = losowo
  }
}

→ 200 ApiResponse<SplitResultDTO>
{
  "isSuccess": true,
  "data": {
    "pgn": "...",              // jeden gotowy plik wyjściowy jako tekst
    "stats": {
      "inputFiles": 2,
      "inputGames": 3,
      "extractedLines": 412,
      "duplicatesRemoved": 9,
      "prefixesRemoved": 31,
      "outputLines": 372,
      "whiteLines": 180,
      "blackLines": 192,
      "seedUsed": 1834729                     // do odtworzenia wyniku
    }
  }
}
```

- `color` przyjmuje `"White"` / `"Black"` (walidowane; inne wartości → 400).
- Frontend sam generuje plik do pobrania z pola `data.pgn` (Blob + link) —
  nie potrzebujemy streamowania plików z backendu przy limicie 20 MB.
- Błędy parsowania → `400` z listą błędów w `Errors` (numer linii/pozycja +
  opis), przez wyjątek domenowy `PgnParseException` i globalny middleware.
- Pusty wynik (PGN poprawny, ale zero linii) → `400 BusinessValidationException`.
- Limit rozmiaru: `[RequestSizeLimit]` + walidacja długości w DTO → `413`/`400`.

Kontrakt `ApiResponse<T>` (`IsSuccess`, `Data`, `Message`, `Errors`,
`StatusCode` + `CorrelationId`, `Timestamp` w błędach) — przenosimy 1:1
z CyberLosowania.

### 2.5. Frontend — celowo minimalny

Jedna strona (bez routingu wielostronicowego, bez auth):

1. **Wejście**: drag-and-drop / wybór **wielu** plików `.pgn`. Każdy dodany plik
   pojawia się na liście jako wiersz z: nazwą, rozmiarem, **przełącznikiem koloru
   Białe/Czarne** (domyślnie Białe, wymagany wybór) i przyciskiem usunięcia.
   Alternatywnie textarea do wklejenia pojedynczego repertuaru (też z wyborem
   koloru). Walidacja: łączny rozmiar ≤ 20 MB, min. 1 plik, każdy z kolorem.
2. **Opcje**: checkboxy (usuń linie-prefiksy, usuń komentarze, usuń NAG-i),
   opcjonalny seed.
3. **Akcja**: przycisk „Rozbij i wylosuj" → frontend czyta treść każdego pliku
   i wysyła tablicę `sources` → RTK Query mutation → stany loading / error /
   success obsłużone jawnie.
4. **Wynik**: karta ze statystykami (w tym rozbicie białe/czarne) + przycisk
   „Pobierz .pgn" + podgląd pierwszych N linii (z oznaczeniem koloru).

Redux Toolkit + RTK Query zostają (spójność ze stackiem i gotowe stany
loading/error), ale **bez redux-persist** — nie ma sesji do utrwalania.

---

## 3. Stack technologiczny

Zasada: **ten sam stack co CyberLosowanie, najnowsze stabilne wersje, minus
warstwy zbędne w projekcie bezstanowym**. Dokładne numery wersji przypinamy
w fazie 1 (sprawdzamy `latest` na NuGet/npm w dniu scaffoldu).

### 3.1. Backend

| Element | Wybór | Uwagi |
|---|---|---|
| Framework | **ASP.NET Core Web API, .NET 10** (najnowsze LTS) | `Nullable enable` **od pierwszego pliku** (w CL to dług — tu nie popełniamy go wcale), `ImplicitUsings enable`, `TreatWarningsAsErrors` |
| Serializacja | System.Text.Json | wbudowany, wystarczy |
| Dokumentacja API | Swagger/OpenAPI (tylko Development) | jak w CL |
| Wersjonowanie | dosłowna trasa `/api/v1/...` (bez biblioteki) | Dla jednego endpointu biblioteka `Asp.Versioning` byłaby „martwą maszynerią" (lekcja CL #11). Prefiks `v1` daje miejsce na `v2` w przyszłości |
| Baza danych | **brak** | patrz 2.1 |
| Auth | **brak** | brak danych użytkownika |

### 3.2. Frontend

| Element | Wybór | Uwagi |
|---|---|---|
| Framework | React (najnowszy stabilny — 19.x) | komponenty funkcyjne + hooki |
| Język | TypeScript, `strict: true`, `noUnusedLocals/Parameters` | zero `any` na styku z API — odpowiedzi typowane `ApiResponse<SplitResultDTO>` od pierwszego dnia (w CL to był Minor #12 — tu nie powstaje) |
| Bundler | Vite (najnowszy — 7.x) + `@vitejs/plugin-react` | alias `@/*` → `./src/*` |
| State | Redux Toolkit + RTK Query | bez redux-persist |
| Routing | react-router-dom (najnowszy) | jedna trasa + ErrorElement; zostaje dla spójności struktury i łatwej rozbudowy |
| UI | Tailwind CSS (najnowszy — 4.x) + shadcn/ui + lucide-react | ⚠️ shadcn init w wariancie dla Tailwind 4 (inna konfiguracja niż w CL, które było na Tailwind 3) |
| Klasy CSS | `clsx` + `tailwind-merge` + CVA przez `cn()` | jak w CL |
| Lint | ESLint (flat config) + typescript-eslint + react-hooks + react-refresh | jak w CL |

### 3.3. Testy

| Warstwa | Narzędzia |
|---|---|
| Backend | **xUnit v3** + Moq + asercje: **AwesomeAssertions** (⚠️ FluentAssertions od v8 zmieniło licencję na płatną komercyjnie; AwesomeAssertions to społecznościowy fork z tym samym API — składnia `Should()` identyczna jak w CL) |
| Frontend | Vitest + React Testing Library |
| Pokrycie | coverlet (backend) |

### 3.4. Struktura repozytorium (monorepo, jak CL)

```
PGN-splitter/
├── Docs/                              # stack.md, best-practices.md, code-review.md, ten plan
├── API/
│   ├── PgnSplitter.sln
│   ├── src/PgnSplitter/
│   │   ├── Controllers/               # PgnController (cienki)
│   │   ├── Services/                  # PgnSplitService (orkiestracja)
│   │   ├── Domain/                    # ★ serce projektu
│   │   │   ├── Parsing/               #   PgnTokenizer, PgnParser
│   │   │   ├── Model/                 #   PgnGame, MoveNode, PgnTag, ParsedLine, PieceColor
│   │   │   ├── Splitting/             #   LineEnumerator (iteracyjny), LineDeduplicator
│   │   │   ├── Randomization/         #   IShuffleProvider, FisherYatesShuffleProvider
│   │   │   └── Serialization/         #   PgnWriter
│   │   ├── Interfaces/                # IPgnSplitService, IShuffleProvider
│   │   ├── Models/Dto/                # SplitRequestDTO, PgnSourceDTO, SplitOptionsDTO, SplitResultDTO, SplitStatsDTO, ApiResponse<T>
│   │   ├── Exceptions/                # PgnParseException, BusinessValidationException
│   │   ├── Middleware/                # GlobalExceptionHandlingMiddleware
│   │   └── Program.cs
│   └── tests/PgnSplitter.Tests/
├── UI/pgn-splitter-ui/
│   └── src/
│       ├── app/                       # App, store, ErrorElement
│       ├── features/split/            # splitApi (RTK Query), SplitPage, komponenty
│       ├── shared/                    # ui/ (shadcn), components/, lib/ (cn, download), config/ (env, ENDPOINTS)
│       └── types/                     # apiResponse.ts, splitResult.ts
└── .gitignore, README.md
```

Produkcyjnie (jeśli kiedyś deploy): frontend budowany do `wwwroot/` backendu —
jeden artefakt, jak w CL. Lokalnie: Vite dev server + proxy `/api` → backend.

---

## 4. Architektura backendu

```
PgnController ──▶ IPgnSplitService ──▶ PgnParser ──▶ LineEnumerator ──▶ LineDeduplicator ──▶ IShuffleProvider ──▶ PgnWriter
      │                                                                   
      └─ zwraca ApiResponse<SplitResultDTO>;  błędy → GlobalExceptionHandlingMiddleware
```

Zasady (z [`best-practices.md`](./best-practices.md), egzekwowane od 1. commita):

- Kontroler cienki: walidacja `ModelState` (DataAnnotations na DTO:
  `[Required]`, `[StringLength]` na PGN, `[Range]` na seed), wywołanie serwisu,
  `[ProducesResponseType]` na 200/400/413/500.
- Klasy domenowe (`Parsing/`, `Splitting/`, `Serialization/`) to **czysta
  logika bez I/O** — testowalne bez mocków. Serwis tylko orkiestruje.
- DI: serwis i shuffle provider jako **Singleton** (żadnych zależności
  per-request — nie ma DbContextu; bezstanowe klasy nie potrzebują Scoped).
  `IShuffleProvider` używa `Random.Shared` (thread-safe), a przy podanym seedzie
  tworzy lokalny `Random(seed)` w obrębie wywołania.
- Wyjątki domenowe → middleware mapuje: `PgnParseException` → 400,
  `BusinessValidationException` → 400, reszta → 500 bez szczegółów poza
  Development; `CorrelationId` + `Timestamp` w odpowiedzi błędu.
- Logowanie: `ILogger<T>` structured (rozmiar wejścia, liczba linii, czas
  przetwarzania). ⛔ **Nie logujemy treści PGN** (to prywatny repertuar
  użytkownika) — tylko metryki.
- Audyt do bazy: nie istnieje (nie ma bazy) — `ILogger` wystarczy.

---

## 5. Plan implementacji — fazy

Każda faza = osobny, mały PR (limit ~400 linii diffu z
[`code-review.md`](./code-review.md)), z zielonym buildem i testami.

### Faza 0 — decyzje otwarte *(przed startem, sekcja 8)*
Potwierdzenie polityki prefiksów, formatu nagłówków wyjściowych i zakresu opcji.

### Faza 1 — scaffold repozytorium
- `git init`, `.gitignore` (bin/obj/dist/node_modules), README ze skrótem projektu.
- Solucja .NET 10: projekt Web API + projekt testów (ten sam target framework —
  w CL rozjazd targetów był Midem #9), `Nullable enable`, `TreatWarningsAsErrors`.
- Vite + React + TS scaffold, ESLint flat config, Tailwind + shadcn init,
  alias `@/`, moduł `config/` (`VITE_API_URL`, ENDPOINTS), proxy dev `/api`.
- Szkielet `ApiResponse<T>` + `GlobalExceptionHandlingMiddleware` + health-check
  `GET /api/v1/health` przechodzący z frontu na backend (pionowy przekrój
  potwierdzający, że całość się spina).
- **Definition of done**: `dotnet build` + `dotnet test` + `npm run lint` +
  `npm run build` zielone; frontend woła backend przez proxy.

### Faza 2 — model domeny i parser PGN ★
- `Model/`: `PgnGame` (tagi + korzeń ruchów), `MoveNode` (SAN, numer, komentarze
  przed/po, NAG-i, lista kontynuacji), struktury niemutowalne gdzie się da.
- `PgnTokenizer`: strumień tokenów (tag, SAN, numer ruchu, `{komentarz}`,
  `(`, `)`, `$NAG`, wynik, koniec gry). Obsługa: escape w tagach, `;` komentarze
  do końca linii, `*`/`1-0`/`0-1`/`1/2-1/2`, BOM, CRLF/LF, null move `--`.
- `PgnParser`: tokeny → drzewo; **iteracyjny** (jawny stos) dla RAV; błędy
  z pozycją (linia, kolumna) w `PgnParseException`; wiele gier w pliku.
- **Testy — najcięższa część projektu**: przypadki brzegowe (puste warianty,
  wariant przed pierwszym ruchem, komentarz w komentarzu — niedozwolony,
  niedomknięty nawias/komentarz, głębokie zagnieżdżenie 1000+ poziomów, plik
  20 MB — test wydajności), plus round-trip parse→write→parse na realnych
  plikach repertuarowych (fixture'y w `tests/TestData/`).

### Faza 3 — rozbicie, deduplikacja, losowanie, serializacja
- `LineEnumerator` (iteracyjny), `LineDeduplicator` (klucz: znormalizowany SAN;
  polityka prefiksów wg decyzji z Fazy 0), `FisherYatesShuffleProvider`
  (+ deterministyczny fake do testów), `PgnWriter` (łamanie linii ~80 znaków wg
  standardu PGN, poprawna numeracja ruchów z `...` po komentarzach/dla czarnych).
- Testy: właściwościowe (każda linia wyjściowa jest ścieżką w drzewie
  wejściowym; suma linii = liczba liści − duplikaty − prefiksy; shuffle
  z seedem powtarzalny; shuffle jest permutacją — nic nie ginie).

### Faza 4 — API
- `SplitRequestDTO` (lista `PgnSourceDTO` z `name`/`pgn`/`color` +
  `[Required]`/`[MinLength(1)]`/walidacja enuma koloru), `SplitOptionsDTO`,
  `SplitResultDTO`/`SplitStatsDTO` + DataAnnotations, `PgnController`
  z `[ProducesResponseType]`, `IPgnSplitService` + `PgnSplitService`
  (orkiestracja wielu źródeł → wspólna pula → dedup → shuffle → write +
  `ILogger` metryki + stoper), rejestracja DI, `[RequestSizeLimit(25_000_000)]`
  na całym żądaniu, CORS tylko dla dev origin Vite.
- Testy kontrolera (mock serwisu) + testy integracyjne
  `WebApplicationFactory` (pełny request z wieloma źródłami → response na
  realnym pipeline; weryfikacja wymieszania kolorów przy ustalonym seedzie).

### Faza 5 — frontend
- `types/` (ApiResponse, SplitResult, PgnSource, PieceColor — ręcznie
  zsynchronizowane z DTO backendu), `splitApi` (RTK Query, typowane odpowiedzi),
  store.
- `SplitPage`: dropzone na **wiele** plików → lista wierszy z przełącznikiem
  koloru Białe/Czarne i usuwaniem → opcje → mutation (czyta pliki, buduje
  `sources`) → stany loading/error/empty → karta statystyk (rozbicie kolorów)
  → pobranie pliku (`Blob` + `URL.createObjectURL`, helper
  `shared/lib/download.ts`).
- Komponenty shadcn: `button`, `card`, `textarea`, `checkbox`, `input`,
  `label`, `alert`, `skeleton`, komponent przełącznika koloru (toggle/segmented),
  toast na błędy.
- Testy Vitest + RTL: helper pobierania, walidacja łącznego rozmiaru i koloru,
  budowanie `sources` z listy plików, render stanów.

### Faza 6 — wykończenie
- Self-review wg checklist z [`code-review.md`](./code-review.md).
- README: jak uruchomić (dev), jak używać, opis opcji, znane ograniczenia.
- Ręczny test end-to-end na realnym repertuarze użytkownika + import wyniku
  do Chessable (weryfikacja głównego celu!).
- Opcjonalnie: GitHub Actions CI (build + testy + lint obu części).

---

## 6. Ograniczenia i ryzyka (rozwiązane w projekcie)

| # | Ryzyko / ograniczenie | Rozwiązanie |
|---|---|---|
| 1 | `StackOverflowException` przy głęboko zagnieżdżonych wariantach (rekurencja) | Parser, enumerator i writer **iteracyjne** z jawnym stosem + test na 1000+ poziomów |
| 2 | Duży plik blokuje request / zjada pamięć | Limit 20 MB (front + `[RequestSizeLimit]`), test wydajności w Fazie 2; przetwarzanie to O(n) po tokenach |
| 3 | Niepoprawny/uszkodzony PGN | Błędy parsera z pozycją (linia/kolumna) → czytelny komunikat 400 na froncie |
| 4 | Ta sama linia z różnymi komentarzami liczona podwójnie | Klucz deduplikacji = same ruchy SAN, bez komentarzy/NAG-ów |
| 5 | Chessable a komentarze/NAG-i | Domyślnie **zachowujemy** (Chessable importuje komentarze jako notatki); opcjonalny strip w opcjach |
| 6 | Polskie znaki w komentarzach repertuaru | Wejście/wyjście konsekwentnie UTF-8 (+ obsługa BOM na wejściu) |
| 7 | Powtarzalność wyniku | Opcjonalny seed; użyty seed zawsze zwracany w statystykach |
| 8 | Repertuar „od pozycji" (tag `FEN`/`SetUp`) | Tagi `FEN`/`SetUp` przenoszone do każdej linii wyjściowej z tej gry |
| 9 | Prywatność repertuaru | Zero persystencji, zero logowania treści PGN — tylko metryki liczbowo-czasowe |
| 10 | Chessable może nie odczytać koloru z linii wymieszanego pliku | Kolor oznaczamy **redundantnie**: nazwa `[Event]` + tag `[Color]`; sposób weryfikujemy realnym importem w Fazie 6. Jeśli Chessable wymaga innego oznaczenia (np. osobnych plików per kolor mimo losowej kolejności) — korygujemy serializer, reszta pipeline'u bez zmian |
| 11 | Łączny rozmiar wielu plików przekracza limit | Walidacja **sumy** rozmiarów na froncie (≤ 20 MB) + `[RequestSizeLimit]` na całym żądaniu na backendzie |
| 12 | Limit importu platformy (Chessable/Chessbook: **100 partii/import**) | Opcja `maxGamesPerFile` (domyślnie 100): losujemy globalnie całą pulę, **dopiero potem** tniemy na paczki po N partii. Każdy plik jest fragmentem wymieszanej puli (wewnątrz też losowy co do kolejności i koloru). Przy wielu plikach backend zwraca też ZIP (base64) do pobrania jednym kliknięciem. Wykryte po pierwszym realnym imporcie — dodane po Fazie 6 |

---

## 7. Czego świadomie NIE bierzemy z CyberLosowania

| Element CL | Dlaczego pomijamy |
|---|---|
| EF Core + SQL Server + migracje | Brak stanu do utrwalenia (2.1) |
| Identity + JWT + AuthController | Brak użytkowników i danych wrażliwych |
| Azure Key Vault / User Secrets | Aplikacja nie ma żadnego sekretu |
| `IMemoryCache` | Nie ma czego cache'ować (każde wejście inne) |
| Transakcje / locki / retry na konflikt | Brak bazy → brak współbieżnych zapisów |
| redux-persist | Brak sesji do odtworzenia po odświeżeniu |
| Repozytoria (`Repositories/`) | Brak warstwy danych; zostaje Controller → Service → Domain |

Bierzemy natomiast: kontrakt `ApiResponse<T>`, globalny middleware wyjątków
z `CorrelationId`, wyjątki domenowe, warstwowość, strukturę feature-based na
froncie, RTK Query z typowanymi odpowiedziami, konwencje nazewnictwa, proces
review i skalę wag — oraz **lekcje z backlogu jakości CL** (nullable od startu,
spójne targety, versioning używany albo nieobecny, typowane odpowiedzi API,
brak duplikacji walidacji).

---

## 8. Decyzje (rozstrzygnięte)

1. **Linie-prefiksy**: ✅ **usuwać domyślnie** (opcja pozwala zachować).
   W plikach użytkownika takich linii i tak zwykle nie ma — filtr jest
   zabezpieczeniem, nie głównym mechanizmem.
2. **Nagłówki linii wyjściowych**: ✅ `[Event "<nazwa źródła> — <Kolor> — line
   N/M"]`, tag `[Color]`, `[Result "*"]`, przeniesione `FEN`/`SetUp`. Linie
   numerowane (ułatwia odnalezienie).
3. **Miejsce docelowe**: ✅ **narzędzie czysto lokalne, bez deploy.** Faza 6 nie
   obejmuje CI/deploy do Azure; README opisuje uruchomienie lokalne (backend
   `dotnet run` + frontend `npm run dev` z proxy). Produkcyjne serwowanie
   frontu z `wwwroot/` pozostaje opcją na przyszłość, nie robimy go teraz.
4. **Wiele plików + kolor**: ✅ **kluczowa zmiana** — wejście to lista źródeł,
   każde z własnym kolorem (Białe/Czarne). Wszystkie linie trafiają do jednej
   puli i są losowane razem, tak by wynik był wymieszany **i co do kolejności,
   i co do koloru**. Kolor niesiony przez całą linię aż do nagłówka wyjściowego.
   (Rozlano po sekcjach 1.1, 2.3, 2.4, 2.5, 4; ryzyka #10–#11.)
5. **Maksymalna długość linii**: ✅ **nie ucinać** — pełne linie do liścia drzewa.

---

## 9. Notatki wdrożeniowe (odchylenia od planu)

Rzeczy, które podczas implementacji wyszły inaczej, niż zakładał plan — wraz
z powodem. Zasada: **najnowsze wersje bibliotek, ale tylko działające stabilnie**
(zepsuty bundler czy runner testów to nie „wersja" do wyboru).

| Element | Plan | Faktycznie | Powód |
|---|---|---|---|
| Bundler | Vite 8.x | **Vite 7.3.6** | Vite 8 domyślnie używa bundlera `rolldown`, którego natywny binarny plik dla win32-x64 npm uparcie nie instaluje (znany bug z opcjonalnymi zależnościami platformowymi). Vite 7 (Rollup/esbuild) działa bez zarzutu. |
| Środowisko testów FE | jsdom | **happy-dom** | jsdom v27 ma transitywną zależność robiącą `require()` na module ESM, czego Node 22.11.0 nie wspiera (dopiero 22.12+). happy-dom nie ma tego łańcucha. |
| Linter FE | ESLint 9 | ESLint 9 (bez zmian) | Najnowszy szablon Vite domyślnie daje **oxlint** — świadomie zamienione na ESLint dla wierności CL i dokumentowi best-practices (reguły `react-hooks`). |
| TypeScript FE | 5.x | **6.0** | Najnowszy szablon Vite; `baseUrl` w tsconfig deprecowane w TS 6 → alias `@/*` przez samo `paths`. |
| Wersjonowanie API | biblioteka `Asp.Versioning` | dosłowna trasa `/api/v1/...` | Jeden endpoint → biblioteka byłaby martwą maszynerią (patrz 3.1). |
| Asercje testów BE | FluentAssertions | **AwesomeAssertions** | FluentAssertions v8 ma płatną licencję komercyjną; fork ma identyczne API. |
| Swagger | Swashbuckle | Swashbuckle + przypięty `Microsoft.OpenApi` 2.11.0 | Przypięcie usuwa podatny transitive 2.0.0 (NU1903) przy `TreatWarningsAsErrors`. |

**Środowisko lokalne**: zalecany Node 22.12+ (na 22.11 działa z ostrzeżeniem Vite).
Backend `dotnet run` na `:5080`, frontend `npm run dev` na `:5173` z proxy `/api`.

**Stan weryfikacji**: 46 testów backendu + 11 testów frontendu zielone; pełny
przepływ potwierdzony w przeglądarce (dwa źródła białe+czarne → wynik z liniami
wymieszanymi co do kolejności i koloru, statystyki, seed powtarzalny, pobranie
pliku). Pozostaje ręczny import wyniku do Chessable (weryfikacja oznaczenia koloru
— ryzyko #10).

---

*Plan aktualizujemy w miarę podejmowania decyzji — jak `best-practices.md` w CL,
dokument żyje razem z projektem.*
