# Izvještaj – Projektni zadatak II (Verifikacija i validacija softvera)

- **Ime i prezime studenta:** Amna Hrustić
- **Broj indeksa:** 19866
- **Tim / Grupa:** Grupa5-Tim3
- **Analizirana metoda:** `SmartPlannerController.CalculateHospitalitySlots(SmartPlannerInputViewModel)`

## 0. Proširenje metode

Izvorna metoda na osnovu odnosa ocjena za hranu i noćni život prema ukupnom zbiru pet korisničkih ocjena određivala je broj ugostiteljskih lokacija (1–3) u dnevnom planu. Budući da joj je ciklomatska kompleksnost bila manja od 7, proširena je provjerom dozvoljenog raspona ocjena (1–5) u petlji i zasebnim prolazom za računanje ugostiteljskog zbira. Za ispravne ocjene rezultat je ostao isti, dok neispravne ocjene uzrokuju `ArgumentOutOfRangeException`.

## 1. McCabe metrika i kontrolni graf

**Početni Git commit hash (baseline):** `b18d20e`

### 1.1. Poređenje ručnog proračuna i IDE alata

| Metrika | Ručni proračun | Rezultat IDE alata (Code Metrics) | Napomena / Razlika |
| :--- | :---: | :---: | :--- |
| **Ciklomatska kompleksnost ($V(G)$)** | `8` | `8` | `Identično; V(G) = 24 − 18 + 2 = 8.` |
| **Broj linija koda (LOC)** | - | `35` | - |
| **Indeks održavanja (MI)** | - | `56` | - |
| **Dubina nasljeđivanja / Coupling** | - | `8 (Class Coupling; dubina nasljeđivanja nije prikazana za metodu)` | - |

### 1.2. Kontrolni graf i IDE Code Metrics

- **Rukom nacrtan kontrolni graf (CFG):**

![Kontrolni graf metode CalculateHospitalitySlots](dodatak_izvjestaju/amna/kontrolni_graf.png)

- **Screenshot IDE Code Metrics alata:**

![Početni Code Metrics](dodatak_izvjestaju/amna/code_metrics_pocetak.png)

- **Raspisane putanje u kontrolom grafu:**

Radi preglednosti, neka je `V = B → C → D → E` jedna uspješna iteracija validacije, a `V^k` njeno ponavljanje `k` puta. U nastavku je `k ∈ {0, 1, 2, 3, 4}`.

- **P1(k) – ocjena manja od 1 na poziciji k + 1:** `A → V^k → B → C → X → Z` (pet mogućih pozicija prekida).
- **P2(k) – ocjena veća od 5 na poziciji k + 1:** `A → V^k → B → C → D → X → Z` (pet mogućih pozicija prekida).
- **P3 – sve ocjene ispravne, bez aktiviranja gornjeg ograničenja:** `A → V^5 → B → F → (G → H → J → L)^3 → G → H → I → L → G → H → J → K → L → G → M → N → P → Z`. Primjer: `(3,3,3,3,3)` daje rezultat **2**.
- **P4 – sve ocjene ispravne, aktivirano ograničenje na 3:** ista putanja kao P3 do čvora `N`, zatim `N → O → Z`. Primjer: `(1,1,1,5,5)` daje rezultat **3**.

Oznake `V^k` i `(...)^3` skraćuju ponavljanje istih čvorova u petljama. Budući da prva petlja obrađuje najviše pet ocjena, a druga pet tačno, P1(k), P2(k), P3 i P4 opisuju mogućnosti prolaska kroz nacrtani graf. Za ulaz `null` metoda baca `ArgumentNullException` pri početnoj provjeri argumenta, prije ulaska u petlje; taj slučaj nije prikazan kao zasebna grana nacrtanog CFG-a.

### 1.3. Diskusija kvaliteta koda

**Kratka analiza (maksimalno 3 rečenice):** McCabe 8 znači da metoda ima više tokova koje treba pokriti testovima. MI 56 ukazuje na prostor za pojednostavljenje, naročito zbog ponavljanja prolazaka kroz ocjene. Poklapanje ručne i IDE metrike potvrđuje proračun složenosti prikazanog CFG-a.

---

## 2. White-box testiranje

**Git commit hash sa implementiranim testovima:** `b18d20e57df52591e2c52d3a6d4cdbc038a50170`

### 2.1. Primijenjene tehnike i pokrivenost (Code Coverage)

| Tehnika testiranja | Primjenjiva? (Da/Ne) | Obrazloženje (ako nije primjenjiva) |Naziv unit test metoda u kodu |
| :--- | :---: | :--- | :---: |
| **Statement coverage** | `Da` | `/` | `CalculateHospitalitySlots_SveOcjeneTri_VracaDvaMjesta`, `CalculateHospitalitySlots_OcjenaNula_BacaArgumentOutOfRange` |
| **Branch (Decision) coverage** | `Da` | `/` | `CalculateHospitalitySlots_HranaINocniZivotPet_VracaMaksimalnoTri`, `CalculateHospitalitySlots_HranaINocniZivotJedan_VracaMinimalnoJedan`, `CalculateHospitalitySlots_OcjenaNula_BacaArgumentOutOfRange`, `CalculateHospitalitySlots_OcjenaSest_BacaArgumentOutOfRange` |
| **Condition coverage** | `Da` | `/` | `CalculateHospitalitySlots_OcjenaNula_BacaArgumentOutOfRange`, `CalculateHospitalitySlots_OcjenaSest_BacaArgumentOutOfRange` |
| **MCDC coverage** | `Da` | `/` | `CalculateHospitalitySlots_OcjeneUNormalnomRasponu_NeBacaIzuzetak`, `CalculateHospitalitySlots_OcjenaNula_BacaArgumentOutOfRange`, `CalculateHospitalitySlots_OcjenaSest_BacaArgumentOutOfRange` |
| **Loop coverage** | `Da` | `Prva petlja prekida se pri neispravnoj ocjeni ili završava nakon pet provjera. Druga petlja za ispravne ulaze uvijek izvršava pet iteracija.` | `CalculateHospitalitySlots_PrvaOcjenaNevalidna_ValidacijaOdmahPrestaje`, `CalculateHospitalitySlots_PetaOcjenaNevalidna_ValidacijaStizeDoKrajaPetlje`, `CalculateHospitalitySlots_SveOcjeneTri_VracaDvaMjesta` |
| **Data flow coverage** | `Da` | `Provjereni su tokovi definicije i upotrebe (DU): totalScore → izračun slots; hospitalityScore → izračun slots; slots → provjera ograničenja rezultata.` | `CalculateHospitalitySlots_SveOcjeneTri_VracaDvaMjesta`, `CalculateHospitalitySlots_HranaINocniZivotJedan_VracaMinimalnoJedan`, `CalculateHospitalitySlots_HranaINocniZivotPet_VracaMaksimalnoTri` |
| **Path coverage** | `Da` | `/` | `CalculateHospitalitySlots_Kombinacije_OcekivaniRezultat`, `CalculateHospitalitySlots_OcjenaSest_BacaArgumentOutOfRange`, `Refactoring_NeispravneOcjene_IstiTipIzuzetka` |

### 2.2. Dizajnirani testni slučajevi (Pregled)

| ID testa | Naziv unit test metode u kodu | Ulazni parametri | Očekivani izlaz / ponašanje | Koju granu / putanju pokriva (čvorovi sa CFG-a) |
| :--- | :--- | :--- | :--- | :--- |
| **TC-01** | `CalculateHospitalitySlots_SveOcjeneTri_VracaDvaMjesta` | `3,3,3,3,3` | `2` | `P3` |
| **TC-02** | `CalculateHospitalitySlots_HranaINocniZivotPet_VracaMaksimalnoTri` | `1,1,1,5,5` | `3` | `P4` |
| **TC-03** | `CalculateHospitalitySlots_HranaINocniZivotJedan_VracaMinimalnoJedan` | `5,5,5,1,1` | `1` | `P3` |
| **TC-04** | `CalculateHospitalitySlots_OcjenaNula_BacaArgumentOutOfRange` | `0,3,3,3,3` | `ArgumentOutOfRangeException` | `P1(0)` |
| **TC-05** | `CalculateHospitalitySlots_OcjenaSest_BacaArgumentOutOfRange` | `3,3,3,6,3` | `ArgumentOutOfRangeException` | `P2(3)` |
| **TC-06** | `CalculateHospitalitySlots_OcjeneUNormalnomRasponu_NeBacaIzuzetak` | `3,3,3,3,3` | `2` | `P3` |
| **TC-07** | `CalculateHospitalitySlots_PetaOcjenaNevalidna_ValidacijaStizeDoKrajaPetlje` | `3,3,3,3,0` | `ArgumentOutOfRangeException` | `P1(4)` |
| **TC-08** | `CalculateHospitalitySlots_PrvaOcjenaNevalidna_ValidacijaOdmahPrestaje` | `6,3,3,3,3` | `ArgumentOutOfRangeException` | `P2(0)` |
| **TC-09** | `CalculateHospitalitySlots_NullUlaz_BacaArgumentNullException` | `null` | `ArgumentNullException` | početna provjera prije petlje |
| **TC-10** | `CalculateHospitalitySlots_Kombinacije_OcekivaniRezultat` | pet `DataRow` kombinacija | `1`, `2` ili `3` | `P3/P4` |

### 2.3. Dokaz izvršavanja i pokrivenosti
 **Screenshot Test Runner-a i Code Coverage alata:**

  ![Test Explorer – 14 uspješnih izvršavanja](dodatak_izvjestaju/amna/white_box_testovi.png)

  ![Code Coverage – 100% linija i 100% blokova za analiziranu metodu](dodatak_izvjestaju/amna/code_coverage.png)

---

## 3. Code Tuning (Optimizacija performansi)

**Alat korišten za mjerenje:** `Stopwatch` i `GC.GetAllocatedBytesForCurrentThread`. Nakon 10.000 poziva za zagrijavanje izvršena su tri mjerenja po 250.000 poziva u konfiguraciji Release. Kao rezultat vremena i alokacija korišten je medijan tri mjerenja.

### 3.1. Pregled primijenjenih tehnika i rezultata mjerenja

| Faza / Tehnika tuninga | Git Commit Hash | Opis izmjene (1 rečenica) | Vrijeme izvršavanja ($\mu s$ / $ms$) | Alocirana memorija (B / KB) | McCabe ($V(G)$) | Indeks održavanja (MI) |
| :--- | :---: | :--- | :---: | :---: | :---: | :---: |
| **0. Baseline (prije tuninga)** | `b18d20e` | Početno stanje metode | `48,197 ms / 250.000 poziva` | `32.000.040 B (128 B/pozivu)` | `8` | `56` |
| **1. Tuning petlji (spajanje prolaza)** | `8981821` | Validacija i sabiranje su spojeni u jedan prolaz kroz ocjene. | `44,004 ms / 250.000 poziva` | `32.000.040 B (128 B/pozivu)` | `7` | `56` |
| **2. Tuning strukture podataka (niz umjesto liste)** | `0f446f3` | `List<int>` zamijenjen je nizom `int[]`. | `22,188 ms / 250.000 poziva` | `12.000.040 B (48 B/pozivu)` | `7` | `56` |
| **3. Code tuning specifičan za .NET (stackalloc i Span)** | `83d80f8` | `int[]` zamijenjen je memorijom na stogu preko `stackalloc` i `Span<int>`. | `7,598 ms / 250.000 poziva` | `40 B ukupno (≈0 B/pozivu)` | `7` | `56` |

**Dokazi mjerenja performansi (Release konfiguracija, 17.12.2026):**

![Baseline – mjerenje performansi](dodatak_izvjestaju/amna/baseline_performanse.png)

![Tuning 1 – mjerenje performansi](dodatak_izvjestaju/amna/tuning1_performanse.png)

![Tuning 2 – mjerenje performansi](dodatak_izvjestaju/amna/tuning2_performanse.png)

![Tuning 3 – mjerenje performansi](dodatak_izvjestaju/amna/tuning3_performanse.png)

### 3.2. Diskusija (Performanse vs. Kvalitet koda)

**Git commit hash sa implementiranim promjenama:** `83d80f8`

**Kratka analiza (maksimalno 4 rečenice):** Primjenom tri tehnike tuninga vrijeme izvršavanja smanjeno je sa 48,197 ms na 7,598 ms za 250.000 poziva, odnosno za 84,2%. Spajanjem prolaza smanjena je ciklomatska kompleksnost sa 8 na 7, dok su zamjena liste nizom i korištenje `stackalloc` dodatno poboljšali performanse. Alocirana memorija smanjena je sa 128 B po pozivu na praktično 0 B po pozivu. Indeks održavanja ostao je 56, što pokazuje da optimizacije nisu poboljšale ovu metriku.

---

## 4. Refaktoring

**Finalni Git commit hash (nakon refaktoringa):** `1ee71e6`

### 4.1. Pregled refaktoring koraka po checklisti

| Redni br. | Naziv refaktoring tehnike | Stavka iz checkliste (Predavanje 8-1) | Kratki opis promjene u kodu |
| :---: | :--- | :--- | :--- |
| **1.** | `Extract Method` | `Routine Level Refactorings – Extract a routine (slajd 24)` | `Validacija i sabiranje ocjena izdvojeni su u SumAndValidateScores().` |
| **2.** | `Replace Magic Number` | `Data Level Refactorings – Replace a magic number with a named constant (slajd 18)` | `Uvedene su konstante MinScore, MaxScore, MinSlots, MaxSlots i FirstHospitalityIndex.` |
| **3.** | `Simplify Algorithm` | `Routine Level Refactorings – Substitute a simple algorithm for a complex algorithm (slajd 24)` | `Grananje zamijenjeno sa Math.Clamp(), a indeksna provjera pojednostavljena.` |

### 4.2. Poređenje metrika (Poslije tuninga vs. Poslije refaktoringa)

| Metrika (Code Metrics) | Poslije Code Tuninga (Faza 3) | Poslije Refaktoringa (Faza 4) | Promjena ($\Delta$) |
| :--- | :---: | :---: | :---: |
| **Ciklomatska kompleksnost ($V(G)$)** | `7` | `1` | `-6` |
| **Broj linija koda (LOC)** | `41` | `27` | `-14` |
| **Indeks održavanja (MI)** | `56` | `65` | `+9` |

 **Screenshot finalnog stanja Code Metrics alata:**

  ![Završni Code Metrics – refaktorisana metoda i pomoćna metoda](dodatak_izvjestaju/amna/refaktoring_code_metrics.png)

### 4.3. Zaključak o refaktoringu

**Kratka analiza (maksimalno 3 rečenice):** Refaktoringom je ciklomatska kompleksnost glavne metode smanjena sa 7 na 1, a indeks održavanja povećan sa 56 na 65. Izdvajanjem validacije i sabiranja u pomoćnu metodu kod je organizovan u jasnije cjeline, dok je korištenjem konstanti i `Math.Clamp()` poboljšana čitljivost. Iako je glavna metoda kraća, dio logike premješten je u pomoćnu metodu koja ima McCabe kompleksnost 5.
