# Izvještaj – Projektni zadatak II (Verifikacija i validacija softvera)

- **Ime i prezime studenta:** Amna Hrustić
- **Broj indeksa:** 19866
- **Tim / Grupa:** Grupa5-Tim3
- **Analizirana metoda:** `SmartPlannerController.CalculateHospitalitySlots(SmartPlannerInputViewModel)`

## 0. Proširenje metode

Izvorna metoda na osnovu odnosa ocjena za hranu i noćni život prema ukupnom zbiru pet korisničkih ocjena određivala je broj ugostiteljskih lokacija (1–3) u dnevnom planu. Budući da joj je ciklomatska kompleksnost bila manja od 7, proširena je provjerom dozvoljenog raspona ocjena (1–5) u petlji i zasebnim prolazom za računanje ugostiteljskog zbira. Za ispravne ocjene rezultat je ostao isti, dok neispravne ocjene uzrokuju `ArgumentOutOfRangeException`.

## 1. McCabe metrika i kontrolni graf

**Početni Git commit hash (baseline):** `b18d20e57df52591e2c52d3a6d4cdbc038a50170`

### 1.1. Poređenje ručnog proračuna i IDE alata

| Metrika | Ručni proračun | Code Metrics (Visual Studio) | Napomena / razlika |
| :--- | :---: | :---: | :--- |
| Ciklomatska kompleksnost, V(G) | **8** | **8** | Rezultati se podudaraju. |
| Broj linija izvornog koda (LOC) | — | **35** | Vrijednost za analiziranu metodu. |
| Indeks održavanja (MI) | — | **56** | Početno stanje. |
| Class Coupling | — | **8** | Vrijednost za analiziranu metodu. |
| Dubina nasljeđivanja | — | — | Nije prikazana u redu metode. |
| Broj izvršivih linija koda | — | **12** | Dodatna metrika iz IDE alata. |

Na kontrolnom grafu označeno je **18 čvorova (N)** i **24 grane (E)**. Za jedan povezani graf vrijedi:

**V(G) = E − N + 2 = 24 − 18 + 2 = 8.**

### 1.2. Kontrolni graf i IDE Code Metrics

**Rukom nacrtan kontrolni graf (CFG):**

![Kontrolni graf metode CalculateHospitalitySlots](dodatak_izvjestaju/amna/kontrolni_graf.png)

**Screenshot IDE Code Metrics alata:**

![Početni Code Metrics](dodatak_izvjestaju/amna/code_metrics_pocetak.png)

**Izvodljive putanje kroz nacrtani kontrolni graf:**

Radi preglednosti, neka je `V = B → C → D → E` jedna uspješna iteracija validacije, a `V^k` njeno ponavljanje `k` puta. U nastavku je `k ∈ {0, 1, 2, 3, 4}`.

- **P1(k) – ocjena manja od 1 na poziciji k + 1:** `A → V^k → B → C → X → Z` (pet mogućih pozicija prekida).
- **P2(k) – ocjena veća od 5 na poziciji k + 1:** `A → V^k → B → C → D → X → Z` (pet mogućih pozicija prekida).
- **P3 – sve ocjene ispravne, bez aktiviranja gornjeg ograničenja:** `A → V^5 → B → F → (G → H → J → L)^3 → G → H → I → L → G → H → J → K → L → G → M → N → P → Z`. Primjer: `(3,3,3,3,3)` daje rezultat **2**.
- **P4 – sve ocjene ispravne, aktivirano ograničenje na 3:** ista putanja kao P3 do čvora `N`, zatim `N → O → Z`. Primjer: `(1,1,1,5,5)` daje rezultat **3**.

Oznake `V^k` i `(...)^3` skraćuju ponavljanje istih čvorova u petljama. Budući da prva petlja obrađuje najviše pet ocjena, a druga pet tačno, P1(k), P2(k), P3 i P4 opisuju mogućnosti prolaska kroz nacrtani graf. Za ulaz `null` metoda baca `ArgumentNullException` pri početnoj provjeri argumenta, prije ulaska u petlje; taj slučaj nije prikazan kao zasebna grana nacrtanog CFG-a.

### 1.3. Diskusija kvaliteta koda

Ciklomatska kompleksnost 8 pokazuje da metoda sadrži više mogućih tokova izvršavanja koje treba testirati. Indeks održavanja 56 ukazuje na prostor za pojednostavljenje koda. Dva prolaska kroz ocjene i privremena lista pogodni su za poređenje prije i nakon optimizacije.

## 2. White-box testiranje

**Git commit hash sa implementiranim testovima:** `b18d20e57df52591e2c52d3a6d4cdbc038a50170`

### 2.1. Primijenjene tehnike i pokrivenost (Code Coverage)

| Tehnika testiranja | Primjenjiva? | Obrazloženje / obuhvat | Primjer unit test metode u kodu (sufiks iza `CalculateHospitalitySlots_`) |
| :--- | :---: | :--- | :--- |
| Statement coverage | Da | Testirane su redovne naredbe i izuzeci. | `SveOcjeneTri_VracaDvaMjesta`, `OcjenaNula_BacaArgumentOutOfRange` |
| Branch (Decision) coverage | Da | Testirani su prolaz i prekid validacije te oba ishoda ograničenja rezultata. | `HranaINocniZivotPet_VracaMaksimalnoTri`, `HranaINocniZivotJedan_VracaMinimalnoJedan` |
| Condition coverage | Da | Testirana su oba uslova `score < 1` i `score > 5` te grananja po indeksima 3 i 4. | `OcjenaNula_BacaArgumentOutOfRange`, `OcjenaSest_BacaArgumentOutOfRange`, `SveOcjeneTri_VracaDvaMjesta` |
| MC/DC coverage | Da | Parovi testova pokazuju nezavisan uticaj svakog od uslova `score < 1` i `score > 5` na odluku o neispravnoj ocjeni. | `OcjeneUNormalnomRasponu_NeBacaIzuzetak` uz testove za ocjene 0 i 6 |
| Loop coverage | Da | Provjeren je redovan završetak petlji i prekid validacije na prvoj i petoj ocjeni. | `PrvaOcjenaNevalidna_ValidacijaOdmahPrestaje`, `PetaOcjenaNevalidna_ValidacijaStizeDoKrajaPetlje` |
| Data flow coverage | Da | Provjereni su odabrani tokovi vrijednosti od ocjena preko zbira i omjera do rezultata. | `SveOcjeneTri_VracaDvaMjesta`, `HranaINocniZivotJedan_VracaMinimalnoJedan` |
| Path coverage | Da | Pokrivene su reprezentativne putanje; testovi ne dokazuju iscrpnu pokrivenost svih putanja. | `Kombinacije_OcekivaniRezultat`, testovi neispravnih ocjena |

### 2.2. Dizajnirani testni slučajevi (pregled)

Ulazi su prikazani redom: **historija, priroda, kultura, hrana, noćni život**. U testovima se ista ocjena dodjeljuje obama pitanjima odgovarajuće kategorije.

| ID | Naziv unit testa (sufiks iza `CalculateHospitalitySlots_`) | Ulazi | Očekivani rezultat | Putanja / grana CFG-a |
| :--- | :--- | :--- | :--- | :--- |
| TC-01 | `SveOcjeneTri_VracaDvaMjesta` | `3,3,3,3,3` | `2` | P3 |
| TC-02 | `HranaINocniZivotPet_VracaMaksimalnoTri` | `1,1,1,5,5` | `3` | P4 |
| TC-03 | `HranaINocniZivotJedan_VracaMinimalnoJedan` | `5,5,5,1,1` | `1` | P3 |
| TC-04 | `OcjenaNula_BacaArgumentOutOfRange` | `0,3,3,3,3` | `ArgumentOutOfRangeException` | P1(0) |
| TC-05 | `OcjenaSest_BacaArgumentOutOfRange` | `3,3,3,6,3` | `ArgumentOutOfRangeException` | P2(3) |
| TC-06 | `OcjeneUNormalnomRasponu_NeBacaIzuzetak` | `3,3,3,3,3` | `2`, bez izuzetka | P3 |
| TC-07 | `PetaOcjenaNevalidna_ValidacijaStizeDoKrajaPetlje` | `3,3,3,3,0` | `ArgumentOutOfRangeException` | P1(4) |
| TC-08 | `PrvaOcjenaNevalidna_ValidacijaOdmahPrestaje` | `6,3,3,3,3` | `ArgumentOutOfRangeException` | P2(0) |
| TC-09 | `NullUlaz_BacaArgumentNullException` | `null` | `ArgumentNullException` | Početna provjera, prije petlji |
| TC-10 | `Kombinacije_OcekivaniRezultat` | Pet kombinacija putem `[DataRow]` | `1`, `2` ili `3` | P3 i P4 |

**Rezultat:** 14 uspješnih testnih izvršavanja, 0 neuspješnih i 0 preskočenih (devet pojedinačnih testova i pet `DataRow` izvršavanja).

### 2.3. Dokaz izvršavanja i pokrivenosti

**Screenshot rezultata testiranja:**

![Rezultati white-box testova u Test Exploreru](dodatak_izvjestaju/amna/white_box_testovi.png)

**Rezultat Code Coverage alata:** Metoda `CalculateHospitalitySlots()` ostvarila je 100% pokrivenosti linija i 100% pokrivenosti blokova. Svih 14 white-box testnih izvršavanja uspješno je prošlo.

![Rezultati Code Coverage alata](dodatak_izvjestaju/amna/code_coverage.png)

## 3. Code Tuning (Optimizacija performansi)

**Alat korišten za mjerenje:** `Stopwatch` i `GC.GetAllocatedBytesForCurrentThread`. Nakon 10.000 poziva za zagrijavanje izvršena su tri mjerenja po 250.000 poziva u konfiguraciji Release. Kao rezultat vremena i alokacija korišten je medijan tri mjerenja.

### 3.1. Pregled primijenjenih tehnika i rezultata mjerenja

| Faza / tehnika tuninga | Git commit hash | Opis izmjene | Vrijeme izvršavanja | Alocirana memorija | McCabe V(G) | MI |
| :--- | :--- | :--- | :---: | :---: | :---: | :---: |
| **0. Baseline (prije tuninga)** | `b18d20e` | Početna proširena metoda. | **42,527 ms / 250.000 poziva** | **32.000.040 B ukupno (128 B/pozivu)** | **8** | **56** |
| **1. Jedan prolaz** | `8981821` | Spajanje validacije i sabiranja u jedan prolaz. | 27,715 ms / 250.000 poziva | 32.000.040 B (128 B/pozivu) | 7 | 56 |
| **2. Niz umjesto liste** | `0f446f3` | Zamjena `List<int>` nizom `int[]`. | 16,068 ms / 250.000 poziva | 12.000.040 B (48 B/pozivu) | 7 | 56 |
| **3. stackalloc / Span<int>** | `83d80f8` | Zamjena heap niza memorijom na stogu korištenjem Span<int>. | 6,969 ms / 250.000 poziva | 40 B ukupno (≈0 B/pozivu) | 7 | 56 |

Početni commit označava verziju metode čije su performanse izmjerene; benchmark test dodan je nakon tog commita.

### 3.2. Diskusija (performanse vs. kvalitet koda)

**Git commit hash sa implementiranim promjenama:** `83d80f8`

**Kratka analiza (maksimalno 4 rečenice):** Primjenom tri tehnike tuninga vrijeme izvršavanja smanjeno je sa 42,527 ms na 6,969 ms za 250.000 poziva, odnosno za 83,6%. Spajanjem prolaza smanjena je ciklomatska kompleksnost sa 8 na 7, dok su zamjena liste nizom i korištenje `stackalloc` dodatno poboljšali performanse. Alocirana memorija smanjena je sa 128 B po pozivu na praktično 0 B po pozivu. Indeks održavanja ostao je 56, što pokazuje da optimizacije nisu poboljšale ovu metriku.

## 4. Refaktoring

**Finalni Git commit hash (nakon refaktoringa):** `[nakon refaktoringa]`

### 4.1. Pregled refaktoring koraka po checklisti

| Redni br. | Naziv refaktoring tehnike | Stavka iz checkliste (Predavanje 8-1) | Kratki opis promjene u kodu |
| :---: | :--- | :--- | :--- |
| 1 | Extract Method | Routine Level Refactorings – Extract a routine (slajd 24) | Validacija i sabiranje ocjena izdvojeni su u pomoćnu metodu `SumAndValidateScores()`. |
| 2 | Replace Magic Numbers | Data Level Refactorings – Replace a magic number with a named constant (slajd 18) | Uvedene su imenovane konstante `MinScore`, `MaxScore`, `MinSlots`, `MaxSlots` i `FirstHospitalityIndex`. |
| 3 | Simplify Algorithm | Routine Level Refactorings – Substitute a simple algorithm for a complex algorithm (slajd 24) | Grananje za ograničavanje rezultata zamijenjeno je pozivom `Math.Clamp()`, a provjera indeksa pojednostavljena. |

### 4.2. Poređenje metrika (poslije tuninga vs. poslije refaktoringa)

| Metrika (Code Metrics) | Poslije Code Tuninga (faza 3) | Poslije Refaktoringa (faza 4) | Promjena (Δ) |
| :--- | :---: | :---: | :---: |
| Ciklomatska kompleksnost V(G) | 7 | 1 | -6 |
| Broj linija koda (LOC) | 41 | 27 | -14 |
| Indeks održavanja (MI) | 56 | 65 | +9 |

Pomoćna metoda `SumAndValidateScores()` ima McCabe 5, MI 60 i LOC 29. Dio logike je izdvojen iz glavne metode, pa se poređenje u tabeli odnosi na glavnu metodu.

![Završni Code Metrics](dodatak_izvjestaju/amna/refaktoring_code_metrics.png)

### 4.3. Zaključak o refaktoringu

**Kratka analiza (maksimalno 3 rečenice):** Refaktoringom je ciklomatska kompleksnost glavne metode smanjena sa 7 na 1, a indeks održavanja povećan sa 56 na 65. Izdvajanjem validacije i sabiranja u pomoćnu metodu kod je organizovan u jasnije cjeline, dok je korištenjem konstanti i `Math.Clamp()` poboljšana čitljivost. Iako je glavna metoda kraća, dio logike premješten je u pomoćnu metodu koja ima McCabe kompleksnost 5.
