# PGN Splitter

Lokalne narzędzie, które przyjmuje **jeden lub więcej** plików PGN z repertuarem
szachowym (z zagnieżdżonymi wariantami), każdy oznaczony jako repertuar **białych**
albo **czarnych**, rozbija je na **unikalne, pojedyncze linie** i zwraca jeden plik
PGN, w którym linie są ułożone **losowo — i co do kolejności, i co do koloru**.

Powstało pod import do **Chessable**, które przy tworzeniu linii z pełnego pliku PGN
układa je liniowo, wariant po wariancie. Po przepuszczeniu repertuaru przez to narzędzie
trening jest wymieszany, a nie przewidywalny blok po bloku.

Pełny opis decyzji projektowych i przebiegu prac: [`Docs/implementation-plan.md`](Docs/implementation-plan.md).

## Stack

- **Backend**: ASP.NET Core Web API (.NET 10), bez bazy danych (aplikacja jest
  bezstanową transformacją PGN → PGN). Własny parser PGN (tokenizer + parser
  drzewa wariantów), iteracyjny — odporny na głębokie zagnieżdżenia.
- **Frontend**: React 19 + Vite 7 + TypeScript (strict), Redux Toolkit + RTK Query,
  Tailwind CSS 4 + komponenty w konwencji shadcn/ui.
- **Testy**: xUnit v3 + Moq + AwesomeAssertions (backend), Vitest + React Testing
  Library (frontend).

## Wymagania

- [.NET SDK 10](https://dotnet.microsoft.com/) (sprawdź: `dotnet --version`).
- [Node.js](https://nodejs.org/) — zalecane **22.12+** lub 20.19+ (Vite ostrzega
  na starszych; na 22.11 działa, ale z ostrzeżeniem).

## Uruchomienie lokalne

Narzędzie działa jako dwa procesy: backend (API) i frontend (dev server Vite,
który proxuje żądania `/api` na backend).

### 1. Backend

```bash
cd API/src/PgnSplitter
dotnet run
```

API wstaje na **`http://localhost:5080`** (port ustawiony w `Properties/launchSettings.json`).
W trybie Development dostępny jest Swagger UI pod `http://localhost:5080/swagger`.

> **Ważne — port musi się zgadzać z proxy.** Frontend (Vite) proxuje `/api` na
> `http://localhost:5080` ([`vite.config.ts`](UI/pgn-splitter-ui/vite.config.ts)).
> Jeśli uruchamiasz backend z **Visual Studio** (F5), używa on profilu z
> `launchSettings.json` — jest on ustawiony na 5080 (profil `http`) oraz
> `https://localhost:7253` + `http://localhost:5080` (profil `https`), więc proxy
> trafia poprawnie niezależnie od wybranego profilu. Gdybyś zmienił port backendu,
> zmień też `target` w `vite.config.ts`. Objaw niezgodności portów: klik „Rozbij
> i wylosuj" → błąd 500 (proxy nie może się połączyć — `ECONNREFUSED`).

### 2. Frontend (w drugim terminalu)

```bash
cd UI/pgn-splitter-ui
npm install      # tylko za pierwszym razem
npm run dev
```

Aplikacja: `http://localhost:5173`. Dev server proxuje `/api/*` na backend
(`localhost:5080`), więc oba muszą działać jednocześnie.

## Jak używać

1. **Dodaj pliki** — przeciągnij pliki `.pgn` albo kliknij, żeby wybrać (można
   wiele). Alternatywnie rozwiń „…albo wklej PGN ręcznie" i wklej treść.
2. **Oznacz kolor** każdego źródła: **Białe** albo **Czarne** (przełącznik przy
   każdym pliku; domyślnie Białe).
3. **Ustaw opcje** (opcjonalnie) — patrz niżej.
4. Kliknij **Rozbij i wylosuj**.
5. Sprawdź **statystyki** i kliknij **Pobierz .pgn**. Zaimportuj wynik do Chessable.

### Opcje

| Opcja | Domyślnie | Znaczenie |
|---|---|---|
| Usuń linie-prefiksy | włączone | Odrzuca linię, która jest ścisłym początkiem dłuższej linii tego samego koloru (Chessable pokryje ją dłuższą). Wyjątek: linia kończąca się komentarzem zostaje. |
| Usuń komentarze | wyłączone | Domyślnie komentarze są zachowane — Chessable importuje je jako notatki. |
| Usuń NAG-i | wyłączone | Usuwa glify adnotacji (`$1`, `$2`, …). |
| Podziel na pliki po N partii | włączone, N=100 | Chessable i Chessbook przyjmują maks. **100 partii na import**. Wynik jest dzielony na paczki po N partii. **Losowanie jest globalne** (cała pula mieszana po kolejności i kolorze) i dopiero potem następuje podział — więc każdy plik jest wewnątrz też wymieszany. Przy wielu plikach do pobrania jest **ZIP** (albo każdy plik osobno). |
| Seed | losowy | Podanie tego samego seedu odtwarza identyczny układ. Użyty seed zawsze widać w statystykach. |

> Przykład: 1820 linii + „po 100 partii" → **19 plików** (`repertuar-01.pgn` …
> `repertuar-19.pgn`, ostatni 20 partii) spakowanych w jeden ZIP. Każdy plik
> importujesz do Chessable/Chessbook osobno.

## Testy

```bash
# Backend
dotnet test API/PgnSplitter.slnx

# Frontend
cd UI/pgn-splitter-ui
npm run lint
npm run build
npm run test
```

## Ograniczenia (v1)

- Nie waliduje legalności ruchów szachowych — rozbija **strukturę** PGN, nie gra
  partii. Nielegalny, ale strukturalnie poprawny PGN też zostanie rozbity.
- Nie wykrywa transpozycji: dwie różne sekwencje ruchów prowadzące do tej samej
  pozycji to dwie różne linie (tak samo traktuje je Chessable).
- Kolor deklaruje użytkownik przy każdym pliku — nie jest wykrywany z treści PGN.
- Łączny limit rozmiaru wejścia: 20 MB.
- Sposób oznaczenia koloru w wyniku (`[Event]` + tag `[Color]`) warto zweryfikować
  realnym importem do Chessable — jeśli okaże się, że wymaga innego oznaczenia,
  korekta dotyczy tylko serializera (`Domain/Serialization/PgnWriter.cs`).

## Struktura

```
PGN-splitter/
├── Docs/                     # plan implementacji + stack/best-practices/code-review z CyberLosowania
├── API/                      # backend .NET 10
│   ├── PgnSplitter.slnx
│   ├── Directory.Build.props # wspólne ustawienia (Nullable, TreatWarningsAsErrors, net10.0)
│   ├── src/PgnSplitter/
│   │   ├── Domain/           # ★ parser, model, splitting, randomization, serialization
│   │   ├── Services/         # PgnSplitService (orkiestracja)
│   │   ├── Controllers/      # PgnController, HealthController
│   │   ├── Models/Dto/       # DTO + ApiResponse<T>
│   │   ├── Middleware/       # globalna obsługa wyjątków
│   │   └── Exceptions/
│   └── tests/PgnSplitter.Tests/
└── UI/pgn-splitter-ui/       # frontend React/Vite
    └── src/
        ├── app/              # App (router), store
        ├── features/split/   # splitApi (RTK Query), SplitPage, komponenty
        ├── shared/           # ui (shadcn), lib, config
        └── types/            # typy lustrzane do DTO backendu
```
