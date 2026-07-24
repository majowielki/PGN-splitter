# Code review — proces, skala i praktyki

Dokument definiuje, jak prowadzimy review w CyberLosowanie. Cel jest dwuetapowy:
**(1)** doprowadzić istniejącą solucję do dobrego stanu, **(2)** utrzymać spójność
w miarę rozbudowy. Skala i checklisty są wspólnym językiem — dzięki nim uwaga
„to jest Major” znaczy dla wszystkich to samo.

---

## 1. Skala wagi uwag (severity)

Każda uwaga w review dostaje jedną z pięciu wag. Waga determinuje, **czy PR może
zostać zmergowany**.

### 🔴 Bloker (Blocker)
> PR **nie może** zostać zmergowany, dopóki to nie zostanie naprawione.

Coś, co powoduje realną szkodę: utrata/uszkodzenie danych, luka bezpieczeństwa,
złamanie działającej funkcji, wyciek sekretu, awaria buildu lub kluczowego przepływu.

- **Musi**: autor naprawia przed mergem. Brak wyjątków.
- Przykłady u nas:
  - Wyłączona polityka haseł (`Program.cs`) — realne osłabienie bezpieczeństwa.
  - Sekret/connection string commitowany do repo.
  - Zapis do bazy bez transakcji tam, gdzie łamie to niezmiennik „jeden cyberek
    obdarowany raz”.
  - Build/testy nie przechodzą.

### 🟠 Major
> PR **nie powinien** wejść bez naprawy; merge tylko za świadomą zgodą i z ticketem.

Poważny błąd logiczny, istotny problem wydajnościowy, złamanie kontraktu API,
brak obsługi realnego przypadku brzegowego, poważny dług architektoniczny.

- **Powinno**: naprawić w tym PR. Jeśli świadomie odkładamy — zakładamy ticket
  i linkujemy w PR.
- Przykłady u nas:
  - CORS produkcyjny na placeholderze `https://yourdomain.com`.
  - Niespójność podpisu JWT (`ASCII` vs `UTF8`).
  - Fire-and-forget audyt na Scoped `DbContext` (ryzyko `ObjectDisposedException`).
  - Brak `[Authorize]` na endpoincie operującym na danych.

### 🟡 Mid
> Naprawić w tym PR, jeśli koszt rozsądny; inaczej ticket. Nie blokuje sam w sobie.

Wyraźne odejście od dobrych praktyk lub kruchy kod, który zadziała dziś, ale
będzie źródłem problemów: sterowanie przepływem po treści komunikatu, wykrywanie
błędów po stringach, drobne rozjazdy konfiguracji, luki w testach istotnej logiki.

- Przykłady u nas:
  - `catch (... ex) when (ex.Message.Contains("already"))` jako sterowanie przepływem.
  - Wykrywanie konfliktu unikalności po tekście zamiast `SqlException.Number`.
  - Rozjazd targetów .NET między API a testami.

### 🟢 Minor
> Warto poprawić, ale nie blokuje. Można w tym PR albo w follow-upie.

Czytelność, drobne duplikacje, nazewnictwo, brakujące typy, martwe „zaczątki”
funkcji (np. versioning bez tras), lokalne uproszczenia.

- Przykłady u nas:
  - Brak typowania odpowiedzi RTK Query (`unknown`), `as any` w routerze.
  - Zduplikowana walidacja `userName` w kontrolerze i serwisie.
  - `AddApiVersioning()` bez faktycznego wersjonowania tras.

### 🔵 Suggestion
> Opcjonalne. Propozycja, przemyślenie, alternatywa — autor decyduje.

Pomysły na przyszłość, preferencje stylistyczne, „nice to have”. Oznaczaj wprost
jako niewiążące (patrz konwencja `nit:` niżej), żeby autor nie czuł się blokowany.

- Przykłady u nas:
  - Dodanie Vitest + RTL dla helperów frontendu.
  - Wstrzykiwana abstrakcja losowości w `GiftingService` dla powtarzalnych testów.

### Tabela zbiorcza

| Waga | Blokuje merge? | Termin naprawy | Typ problemu |
|------|:---:|---|---|
| 🔴 Bloker | **Tak** | Natychmiast, w tym PR | Szkoda danych / bezpieczeństwo / zepsuta funkcja / build |
| 🟠 Major | Tak (bez zgody+ticketu) | Ten PR lub ticket | Poważny błąd / kontrakt / wydajność / dług |
| 🟡 Mid | Nie | Ten PR lub ticket | Kruchy kod / odejście od praktyk / luka w testach |
| 🟢 Minor | Nie | Ten PR lub follow-up | Czytelność / drobna duplikacja / typy |
| 🔵 Suggestion | Nie | Opcjonalnie | Pomysł / preferencja |

---

## 2. Zasada priorytetu

Gdy uwaga pasuje do kilku wag, **wygrywa wyższa**. Zawsze pytaj o skutek, nie
o formę: „co się stanie, jeśli to zostanie?”. Jeśli odpowiedź to „utrata danych”
lub „luka” → Bloker, niezależnie od tego, jak mała jest zmiana w kodzie.

---

## 3. Proces review

### 3.1. Self-review (autor, przed otwarciem PR)
Zanim poprosisz o review, sam przejdź listę:

- [ ] `dotnet build` + testy backendu przechodzą.
- [ ] `npm run lint` i `npm run build` (z `tsc -b`) przechodzą — bez nowych ostrzeżeń.
- [ ] Diff nie zawiera sekretów, `console.log`, zakomentowanego kodu, plików buildu.
- [ ] Nowe endpointy zwracają `ApiResponse<T>` i mają `[ProducesResponseType]`.
- [ ] Zmiany w danych są w transakcji, a cache jest inwalidowany.
- [ ] Opis PR mówi *co* i *dlaczego*; jest lista ręcznych kroków weryfikacji.

### 3.2. Zakres jednego PR
- Jeden PR = jedna logiczna zmiana. Duże PR-y (setki linii mieszanych zmian)
  odsyłamy do podziału — review traci skuteczność powyżej ~400 linii diffu.
- Refaktor i zmianę funkcjonalną rozdzielaj na osobne PR-y/commity.

### 3.3. Rola recenzenta
- Review to rozmowa o kodzie, nie o autorze. Oceniamy zmianę, nie człowieka.
- Recenzent odpowiada za **wyłapanie Blokerów i Majorów** — to jego główne zadanie.
  Minorów i Suggestionów nie musi być komplet.
- SLA: pierwsza odpowiedź w rozsądnym czasie (np. do następnego dnia roboczego),
  by nie blokować autora.

### 3.4. Warunek merge’a
- ✅ Zero otwartych Blokerów. Zero Majorów bez zgody + ticketu.
- ✅ CI zielone (build + testy + lint).
- ✅ Co najmniej jedna akceptacja recenzenta.

---

## 4. Konwencja komentarzy w review

Oznaczaj wagę wprost, żeby autor wiedział, co jest wiążące:

```
blocker: rozjazd podpisu JWT sprawi, że tokeny z sekretem UTF-8 nie zwalidują się.
major:   ten zapis nie jest w transakcji — przy błędzie zostawi niespójny stan.
mid:     łapanie po treści komunikatu jest kruche — dodajmy typ wyjątku.
minor:   ten typ można zawęzić z `unknown` do `ApiResponse<Cyberek[]>`.
nit:     drobna literówka w nazwie zmiennej (niewiążące).
q:       czy ten przypadek (brak wolnych celów) jest gdzieś obsłużony?
```

- `nit:` / `suggestion:` = niewiążące, autor decyduje.
- `q:` (question) = pytanie, nie żądanie zmiany.
- **Uzasadniaj**: pisz *dlaczego* i, jeśli się da, *jak* poprawić. Podpieraj się
  regułą z [`best-practices.md`](./best-practices.md) — to depersonalizuje uwagę.
- Chwal dobre rozwiązania — review to też przekazywanie wiedzy.

---

## 5. Checklisty tematyczne

Nie trzeba przechodzić wszystkiego przy każdym PR — wybieraj wg obszaru zmiany.

### 5.1. Backend — ogólne
- [ ] Warstwy rozdzielone (brak EF/logiki w kontrolerze, brak reguł w repozytorium).
- [ ] Zależności przez interfejsy; poprawny lifetime DI (Scoped przy `DbContext`).
- [ ] Endpoint zwraca `ApiResponse<T>` z poprawnym kodem HTTP i `[ProducesResponseType]`.
- [ ] Błędy przez wyjątki domenowe → globalny middleware (bez `catch(Exception)` w kontrolerze).
- [ ] Async do końca łańcucha; brak `.Result`/`.Wait()`/`async void`.
- [ ] Brak sterowania przepływem po treści komunikatu wyjątku.

### 5.2. Backend — dane i współbieżność
- [ ] Zapis wielu encji w transakcji; cache inwalidowany po zapisie.
- [ ] Niezmienniki egzekwowane w bazie (indeksy/constrainty), nie tylko w kodzie.
- [ ] Konflikty współbieżności obsłużone (retry / kod błędu SQL, nie tekst).
- [ ] Zapytania read-only rozważnie `AsNoTracking()`; brak N+1.
- [ ] Migracje spójne z modelem; zmiana schematu przemyślana pod kątem produkcji.

### 5.3. Backend — bezpieczeństwo
- [ ] `[Authorize]` na endpointach z danymi; publiczne tylko login/register.
- [ ] Brak sekretów w kodzie/konfiguracji commitowanej.
- [ ] Walidacja i limity na wejściu (długości, zakresy).
- [ ] Brak logowania sekretów/PII; błędy produkcyjne bez szczegółów wyjątku.
- [ ] Zmiany w auth (JWT/Identity/hasła) świadome i spójne po obu stronach (gen + walidacja).

### 5.4. Frontend
- [ ] Dane serwera przez RTK Query z tagami; brak ręcznej duplikacji stanu serwera.
- [ ] Typy zamiast `any`/`unknown` na styku z API; odpowiedzi typowane.
- [ ] Obsłużone stany: loading / error / empty.
- [ ] Reguły hooków spełnione; poprawne zależności efektów.
- [ ] Logout czyści token (localStorage) **i** persystowany stan.
- [ ] Brak sekretów w kodzie; `debugLog` za flagą; klasy przez `cn()`/CVA.

### 5.5. Testy
- [ ] Nowa logika biznesowa ma testy (szczególnie `GiftingService` i ścieżki błędów).
- [ ] Testy pokrywają przypadki brzegowe, nie tylko happy path.
- [ ] Testy niezależne od sieci/DB (mocki); deterministyczne (uwaga na losowość).

---

## 6. Praktyki warte zapamiętania (review hygiene)

- **Najpierw architektura, potem detale.** Nie ma sensu polerować nazw zmiennych
  w podejściu, które i tak trzeba przeprojektować. Zacznij od pytania „czy to
  właściwe rozwiązanie?”.
- **Krytykuj kod, nie autora.** „Ta metoda robi dwie rzeczy” zamiast „mieszasz odpowiedzialności”.
- **Rozróżniaj opinię od faktu.** Jeśli to preferencja — oznacz `nit:`. Nie blokuj
  PR-a subiektywnym stylem, od którego jest linter.
- **Automatyzuj, co się da.** Formatowanie, lint, build, testy → CI. Review jest od
  rzeczy, których maszyna nie złapie: poprawności, bezpieczeństwa, architektury.
- **Uwaga bez rozwiązania to połowa uwagi.** Gdy zgłaszasz problem, zaproponuj kierunek naprawy.
- **Powtarzająca się uwaga = brakująca reguła.** Jeśli ten sam Minor pojawia się
  trzeci raz, dopisz regułę do `best-practices.md` albo do lintera.
- **Szanuj kontekst.** Hotfix bezpieczeństwa i eksperyment mają inny próg — ale
  Bloker pozostaje Blokerem zawsze.
- **Zamykaj pętlę.** Autor odpowiada na każdą uwagę (naprawione / ticket / dyskusja),
  nie zostawia wątków w próżni. Merge dopiero, gdy wątki są rozstrzygnięte.

---

## 7. Etap „naprawa solucji” vs „utrzymanie spójności”

- **Teraz (naprawa):** przejdź [backlog jakości](./best-practices.md#znane-problemy-do-naprawienia-backlog-jakości).
  Blokery i Majory (polityka haseł, rotacja sekretów, CORS, JWT, fire-and-forget)
  bierzemy jako pierwsze — każdy jako osobny, mały PR z tą skalą w opisie.
- **Potem (spójność):** każdy nowy PR przechodzi self-review + checklisty. Gdy
  wychwycimy nowy powtarzalny wzorzec — ląduje w `best-practices.md`. Dokumenty
  rosną razem z projektem.
