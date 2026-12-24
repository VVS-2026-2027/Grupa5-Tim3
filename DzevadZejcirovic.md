# Izvještaj – Projektni zadatak II (Verifikacija i validacija softvera)

* **Ime i prezime studenta:** Dzevad Zejcirovic
* **Broj indeksa:** 20070
* **Tim / Grupa:** Grupa5-Tim3
* **Analizirana metoda:** `SmartPlannerController.HaversineRuta(IReadOnlyList<(double Lat, double Lon)>, double)` 



---

## 0. Proširenje metode

Originalni Haversine ima ciklomatsku kompleksnost 1 i nema ni if ni petlju. Prije analize proširen je u HaversineRuta: ista formula, ali za niz tačaka, uz provjeru širine i dužine, zbir duž rute i ograničenje predugog segmenta. Metoda sadrži `if` iskaze, `for` petlju, složene uslove sa `||` i `&&` i preračunavanje udaljenosti Haversine formulom.

```csharp
internal static double HaversineRuta(
    IReadOnlyList<(double Lat, double Lon)> tacke,
    double maxSegmentMetara)
{                                                                              // A
    if (tacke == null || tacke.Count < 2)                                      // B, C
        return 0;                                                              // Z

    const double R = 6371000.0;
    double ukupno = 0;

    for (int i = 1; i < tacke.Count; i++)                                      // D
    {
        double lat1 = tacke[i - 1].Lat;
        double lon1 = tacke[i - 1].Lon;
        double lat2 = tacke[i].Lat;
        double lon2 = tacke[i].Lon;

        if (Math.Abs(lat1) > 90 || Math.Abs(lat2) > 90)                        // E, F
            continue;

        if (Math.Abs(lon1) > 180 || Math.Abs(lon2) > 180)                      // G, H
            continue;

        double dLat = (lat2 - lat1) * Math.PI / 180.0;                         // I
        double dLon = (lon2 - lon1) * Math.PI / 180.0;
        double a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2)
                   + Math.Cos(lat1 * Math.PI / 180.0)
                   * Math.Cos(lat2 * Math.PI / 180.0)
                   * Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
        double d = R * 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));

        if (maxSegmentMetara > 0 && d > maxSegmentMetara)                      // J, K
            ukupno += maxSegmentMetara;                                        // L
        else if (d > 0)                                                        // M
            ukupno += d;                                                       // N
    }

    return ukupno;                                                             // Y
}
``` 

## 1. McCabe metrika i kontrolni graf 

**Početni Git commit hash (baseline):** `b624253`

### 1.1. Poređenje ručnog proračuna i IDE alata

| Metrika | Ručni proračun | Rezultat IDE alata (Code Metrics) | Napomena / Razlika |
| :--- | :---: | :---: | :--- |
| **Ciklomatska kompleksnost ($V(G)$)** | 11 | 11 | Identično |
| **Broj linija koda (LOC)** | - | 39 | Izvornih linija. Izvršnih je 17. |
| **Indeks održavanja (MI)** | - | 51 | - |
| **Dubina nasljeđivanja / Coupling** | - | 3 / 3 | Dubina je za klasu `SmartPlannerController`, coupling za metodu. |

### 1.2. Kontrolni graf i IDE Code Metrics
* **Rukom nacrtan kontrolni graf (CFG):** 
  ![Control Graph](dodatak_izvjestaju/dzevad/kontrolni_graf.jpg)
* **Screenshot IDE Code Metrics alata:**

  ![Code Metrics](dodatak_izvjestaju/dzevad/code_metrics.png)
* **Raspisane putanje u kontrolom grafu:** 

Graf ima 17 čvorova. A je ulaz. B pita da li je lista null, C da li ima manje od dvije tačke. Ako je bilo koji odgovor da, ide se na Z i metoda vrati 0. Inače D je uslov i < Count. Kad petlja završi, Y vrati zbir. U tijelu petlje E i F provjeravaju širine, G i H dužine. Neispravna koordinata vraća tok na D bez računanja. I računa udaljenost segmenta. J pita da li je limit uključen, K da li je segment duži od limita. Ako jeste, L u zbir doda samo limit. Ako nije, M pita da li je udaljenost veća od nule i N je dodaje. Poslije L ili N tok se vraća na D. Kraj označava završetak metode.

Pošto broj tačaka nije ograničen, ispod su samo putevi koji prvi put otvaraju novu granu.

P1. Lista je null: A → B → Z → KRAJ, rezultat 0.

P2. U listi je jedna tačka, npr. (43.85, 18.42): A → B → C → Z → KRAJ, rezultat 0.

P3. Dva ispravna mjesta, limit 0. Tačke (43.8568075, 18.4207024) i (43.8668075, 18.4207024): A → B → C → D → E → F → G → H → I → J → M → N → D → Y → KRAJ. Rezultat je ista dužina koju vraća stari Haversine.

P4. Prva širina je 91: A → B → C → D → E → D → Y → KRAJ, rezultat 0.

P5. Druga širina je −91, prva je u opsegu: A → B → C → D → E → F → D → Y → KRAJ, rezultat 0.

P6. Prva dužina je 181: A → B → C → D → E → F → G → D → Y → KRAJ, rezultat 0.

P7. Druga dužina je −181: A → B → C → D → E → F → G → H → D → Y → KRAJ, rezultat 0.

P8. Iste tačke kao u P3, limit 100, segment je duži: A → B → C → D → E → F → G → H → I → J → K → L → D → Y → KRAJ, rezultat 100.

P9. Iste tačke, limit 5000, segment staje u limit: A → B → C → D → E → F → G → H → I → J → K → M → N → D → Y → KRAJ, rezultat je puna dužina.

P10. Ista tačka upisana dva puta, limit 0, udaljenost je 0: A → B → C → D → E → F → G → H → I → J → M → D → Y → KRAJ, zbir ostaje 0.

P11. Tri tačke, prva širina 91, druge dvije ispravne: A → B → C → D → E → D → E → F → G → H → I → J → M → N → D → Y → KRAJ. Prvi segment se preskoči, u zbir uđe samo drugi.


### 1.3. Diskusija kvaliteta koda
 **Kratka analiza (maksimalno 3 rečenice):** `Deset odluka znači da se u jednoj petlji miješaju odbacivanje loših koordinata, Haversine formula i odluka da li se segment skraćuje na limit. Indeks održavanja 51, uz 39 linija, pokazuje da se metoda teže mijenja nego originalni Haversine, čiji je indeks 65 i kompleksnost 1. Alat i ručni zbir daju istih 11, tako da nacrtani graf nema ni jednu odluku viška ni jednu manje.`

---

## 2. White-box testiranje

 **Git commit hash sa implementiranim testovima:** `b624253`

### 2.1. Primijenjene tehnike i pokrivenost (Code Coverage)

| Tehnika testiranja | Primjenjiva? (Da/Ne) | Obrazloženje (ako nije primjenjiva) | Naziv unit test metoda u kodu |
| :--- | :---: | :--- | :---: |
| **Statement coverage** | Da | / | `HaversineRuta_NullLista_Vraca0`, `HaversineRuta_JedanIspravanSegmentBezLimita_JednakJeHaversine`, `HaversineRuta_PrvaSirinaVanOpsega_PreskaceSegment`, `HaversineRuta_PrvaDuzinaVanOpsega_PreskaceSegment`, `HaversineRuta_SegmentDuziOdLimita_UZbirIdeSamoLimit` |
| **Branch (Decision) coverage** | Da | / | `HaversineRuta_NullLista_Vraca0`, `HaversineRuta_JednaTacka_Vraca0`, `HaversineRuta_JedanIspravanSegmentBezLimita_JednakJeHaversine`, `HaversineRuta_PrvaSirinaVanOpsega_PreskaceSegment`, `HaversineRuta_PrvaDuzinaVanOpsega_PreskaceSegment`, `HaversineRuta_SegmentDuziOdLimita_UZbirIdeSamoLimit`, `HaversineRuta_IsteKoordinate_NeDodajeNista` |
| **Condition coverage** | Da | / | `HaversineRuta_NullLista_Vraca0`, `HaversineRuta_JednaTacka_Vraca0`, `HaversineRuta_PrvaSirinaVanOpsega_PreskaceSegment`, `HaversineRuta_DrugaSirinaVanOpsega_PreskaceSegment`, `HaversineRuta_PrvaDuzinaVanOpsega_PreskaceSegment`, `HaversineRuta_DrugaDuzinaVanOpsega_PreskaceSegment`, `HaversineRuta_JedanIspravanSegmentBezLimita_JednakJeHaversine`, `HaversineRuta_SegmentDuziOdLimita_UZbirIdeSamoLimit`, `HaversineRuta_SegmentKraciOdLimita_DodajePunuDuzinu`, `HaversineRuta_IsteKoordinate_NeDodajeNista` |
| **MCDC coverage** | Da | / | `HaversineRuta_NullLista_Vraca0`, `HaversineRuta_JednaTacka_Vraca0`, `HaversineRuta_JedanIspravanSegmentBezLimita_JednakJeHaversine`, `HaversineRuta_PrvaSirinaVanOpsega_PreskaceSegment`, `HaversineRuta_DrugaSirinaVanOpsega_PreskaceSegment`, `HaversineRuta_PrvaDuzinaVanOpsega_PreskaceSegment`, `HaversineRuta_DrugaDuzinaVanOpsega_PreskaceSegment`, `HaversineRuta_SegmentDuziOdLimita_UZbirIdeSamoLimit`, `HaversineRuta_SegmentKraciOdLimita_DodajePunuDuzinu` |
| **Loop coverage** | Da | / | `HaversineRuta_JedanIspravanSegmentBezLimita_JednakJeHaversine`, `HaversineRuta_PrviSegmentNevazeciDrugiUlaziUZbir`, `HaversineRuta_PetTacaka_ZbirJeCetiriSegmenta` |
| **Data flow coverage** | Da | / | `HaversineRuta_JedanIspravanSegmentBezLimita_JednakJeHaversine`, `HaversineRuta_SegmentDuziOdLimita_UZbirIdeSamoLimit`, `HaversineRuta_IsteKoordinate_NeDodajeNista` |
| **Path coverage** | Ne | Potpuna pokrivenost nije moguća jer petlja nema gornju granicu. Pokriven je bazni skup od P1 do P11. | `HaversineRuta_NullLista_Vraca0` (P1), `HaversineRuta_JednaTacka_Vraca0` (P2), `HaversineRuta_JedanIspravanSegmentBezLimita_JednakJeHaversine` (P3), `HaversineRuta_PrvaSirinaVanOpsega_PreskaceSegment` (P4), `HaversineRuta_DrugaSirinaVanOpsega_PreskaceSegment` (P5), `HaversineRuta_PrvaDuzinaVanOpsega_PreskaceSegment` (P6), `HaversineRuta_DrugaDuzinaVanOpsega_PreskaceSegment` (P7), `HaversineRuta_SegmentDuziOdLimita_UZbirIdeSamoLimit` (P8), `HaversineRuta_SegmentKraciOdLimita_DodajePunuDuzinu` (P9), `HaversineRuta_IsteKoordinate_NeDodajeNista` (P10), `HaversineRuta_PrviSegmentNevazeciDrugiUlaziUZbir` (P11) |

### 2.2. Dizajnirani testni slučajevi (Pregled)

| ID testa | Naziv unit test metode u kodu | Ulazni parametri | Očekivani izlaz / ponašanje | Koju granu / putanju pokriva (čvorovi sa CFG-a) |
| :--- | :--- | :--- | :--- | :--- |
| **TC-01** | `HaversineRuta_NullLista_Vraca0` | `null`, limit 0 | 0 | P1: `A → B → Z → KRAJ` |
| **TC-02** | `HaversineRuta_JednaTacka_Vraca0` | `(43.85, 18.42)` | 0 | P2: `A → B → C → Z → KRAJ` |
| **TC-03** | `HaversineRuta_JedanIspravanSegmentBezLimita_JednakJeHaversine` | `(43.8568075, 18.4207024)`, `(43.8668075, 18.4207024)`, limit 0 | ista dužina kao `Haversine` | P3: `A → B → C → D → E → F → G → H → I → J → M → N → D → Y → KRAJ` |
| **TC-04** | `HaversineRuta_PrvaSirinaVanOpsega_PreskaceSegment` | širina 91, pa `(43, 18)` | 0 | P4: `A → B → C → D → E → D → Y → KRAJ` |
| **TC-05** | `HaversineRuta_DrugaSirinaVanOpsega_PreskaceSegment` | `(43, 18)`, pa širina −91 | 0 | P5: `A → B → C → D → E → F → D → Y → KRAJ` |
| **TC-06** | `HaversineRuta_PrvaDuzinaVanOpsega_PreskaceSegment` | dužina 181, pa `(43.01, 18)` | 0 | P6: `A → B → C → D → E → F → G → D → Y → KRAJ` |
| **TC-07** | `HaversineRuta_DrugaDuzinaVanOpsega_PreskaceSegment` | `(43, 18)`, pa dužina −181 | 0 | P7: `A → B → C → D → E → F → G → H → D → Y → KRAJ` |
| **TC-08** | `HaversineRuta_SegmentDuziOdLimita_UZbirIdeSamoLimit` | tačke iz TC-03, limit 100 | 100 | P8: `A → B → C → D → E → F → G → H → I → J → K → L → D → Y → KRAJ` |
| **TC-09** | `HaversineRuta_SegmentKraciOdLimita_DodajePunuDuzinu` | tačke iz TC-03, limit 5000 | puna dužina | P9: `A → B → C → D → E → F → G → H → I → J → K → M → N → D → Y → KRAJ` |
| **TC-10** | `HaversineRuta_IsteKoordinate_NeDodajeNista` | `(43.85, 18.42)` dva puta, limit 0 | 0 | P10: `A → B → C → D → E → F → G → H → I → J → M → D → Y → KRAJ` |
| **TC-11** | `HaversineRuta_PrviSegmentNevazeciDrugiUlaziUZbir` | širina 91, pa dvije ispravne tačke iz TC-03 | samo drugi segment | P11: `A → B → C → D → E → D → E → F → G → H → I → J → M → N → D → Y → KRAJ` |
| **TC-12** | `HaversineRuta_PetTacaka_ZbirJeCetiriSegmenta` | 5 tačaka, širina raste po 0.01 od 43.85 | četiri jednaka koraka | petlja 4 puta, isti prolaz kao P3 |

### 2.3. Dokaz izvršavanja i pokrivenosti
 **Screenshot Test Runner-a i Code Coverage alata:**

 ![Test Explorer](dodatak_izvjestaju/dzevad/whiteboxtest.png)

 ![Code Coverage](dodatak_izvjestaju/dzevad/codecoveragewhitebox.png)


---

## 3. Code Tuning (Optimizacija performansi)

 **Alat korišten za mjerenje:** `Stopwatch` i `GC.GetAllocatedBytesForCurrentThread`. Ruta od 1500 tačaka, 3000 poziva zagrijavanja, zatim tri mjerenja po 5000 poziva. U tabelu ide medijan. Konfiguracija Release.


### 3.1. Pregled primijenjenih tehnika i rezultata mjerenja

| Faza / Tehnika tuninga | Git Commit Hash | Opis izmjene (1 rečenica) | Vrijeme izvršavanja ($\mu s$ / $ms$) | Alocirana memorija (B / KB) | McCabe ($V(G)$) | Indeks održavanja (MI) |
| :--- | :---: | :--- | :---: | :---: | :---: | :---: |
| **0. Baseline (prije tuninga)** | `b624253` | Početno stanje metode `HaversineRuta`. | `438,153 ms / 5000 poziva` | `40 B ukupno (0,008 B/pozivu)` | `11` | `51` |
| **1. Minimiziranje posla u petlji** | `b94b2ba` | `HaversineRuta2`: radijani i `Cos(širine)` računaju se jednom po tački, prije petlje segmenata, u tri niza. | `395,171 ms / 5000 poziva` | `180.360.040 B ukupno (36.072 B/pozivu)` | `12` | `45` |
| **2. Niz umjesto liste** | `c9419f8` | `HaversineRuta3`: lista tupleova zamijenjena je sa dva niza `double[]`. Radijani i `Cos` ostaju kao u tuning 1. | `351,176 ms / 5000 poziva` | `180.360.040 B ukupno (36.072 B/pozivu)` | `14` | `45` |
| **3. stackalloc / Span i Math.SinCos** | `98f30c7` | `HaversineRuta4`: tri pomoćna niza prelaze na stog preko `stackalloc` i `Span<double>`, a sinus i kosinus računaju se pozivom `Math.SinCos`. | `716,213 ms / 5000 poziva` | `40 B ukupno (0,008 B/pozivu)` | `17` | `44` |

Dokazi o izvrsavanju testova (Release konfiguracija):

 ![Baseline benchmark](dodatak_izvjestaju/dzevad/BaselineViA.png)

 ![Tuning 1 benchmark](dodatak_izvjestaju/dzevad/Tuning1ViA.png)

 ![Tuning 2 benchmark](dodatak_izvjestaju/dzevad/Tuning2ViA.png)

 ![Tuning 3 benchmark](dodatak_izvjestaju/dzevad/Tuning3ViA.png)

 ![Code Metrics za HaversineRuta, HaversineRuta2, HaversineRuta3 i HaversineRuta4](dodatak_izvjestaju/dzevad/codemetrics1234.png)

### 3.2. Diskusija (Performanse vs. Kvalitet koda)
 **Git commit hash sa implementiranim promjenama:** `98f30c7`
 **Kratka analiza (maksimalno 4 rečenice):** Prve dvije tehnike spustile su vrijeme sa 438,153 ms na 351,176 ms za 5000 poziva, ali su alokacije porasle na 180.360.040 B ukupno jer se radijani i kosinusi spremaju u tri nova niza. Treća tehnika vratila je alokacije na 40 B ukupno, isto kao baseline, jer ti nizovi više ne idu na heap. Vrijeme treće tehnike je 716,213 ms, sporije i od baselinea i od tuninga 2, jer `Math.SinCos` u petlji segmenata računa i kosinus koji se odbacuje, a dodatne provjere ulaza rade prije petlje. Ciklomatska kompleksnost porasla je sa 11 na 17 zbog nove petlje i dodatnih provjera ulaza, a indeks održavanja pao je sa 51 na 44 jer je metoda duža i ima više grananja.

---

## 4. Refaktoring

 **Finalni Git commit hash (nakon refaktoringa):** `ae00d0d`

 Refaktorisana je tunirana metoda `HaversineRuta4`. Rezultat je `HaversineRutaRefactored`. `HaversineRuta4` ostaje nepromijenjena, da se metrike poslije tuninga mogu porediti.

### 4.1. Pregled refaktoring koraka po checklisti

| Redni br. | Naziv refaktoring tehnike | Stavka iz checkliste (Predavanje 8-1) | Kratki opis promjene u kodu |
| :---: | :--- | :--- | :--- |
| **1.** | `Replace a magic number with a named constant` | `Data Level Refactorings – Replace a magic number with a named constant` | `Uvedene su konstante ZemljinPoluprecnikMetara, StepenURadijan, NajvecaSirina, NajvecaDuzina i NajviseTacakaNaStogu umjesto 6371000, Math.PI / 180, 90, 180 i 2048.` |
| **2.** | `Extract Method` | `Routine Level Refactorings – Extract a routine; razlog: A routine is too long` | `Priprema radijana izdvojena je u PopuniRadijane, formula jednog segmenta u DuzinaSegmentaMetara, a odluka o zbiru u DodajSegment.` |
| **3.** | `Move a complex boolean expression into a well-named boolean function` | `Statement Level Refactorings – Move a complex boolean expression into a well-named boolean function` | `Provjera ulaza prebačena je u UlazNijeIspravan, a provjera širine i dužine segmenta u SegmentJeIspravan.` |
| **4.** | `Rename a variable with a clearer name` | `Data Level Refactorings – Rename a variable with a clearer or more informative name` | `n je preimenovan u brojTacaka, a d u duzinaMetara.` |

### 4.2. Poređenje metrika (Poslije tuninga vs. Poslije refaktoringa)

| Metrika (Code Metrics) | Poslije Code Tuninga (Faza 3) | Poslije Refaktoringa (Faza 4) | Promjena ($\Delta$) |
| :--- | :---: | :---: | :---: |
| **Ciklomatska kompleksnost ($V(G)$)** | `17` | `7` | `-10` |
| **Broj linija koda (LOC)** | `58` | `30` | `-28` |
| **Indeks održavanja (MI)** | `44` | `56` | `+12` |

Izdvojene pomoćne metode:

| Metoda | V(G) | MI | LOC |
| :--- | :---: | :---: | :---: |
| `UlazNijeIspravan` | 4 | 86 | 3 |
| `PopuniRadijane` | 2 | 71 | 15 |
| `SegmentJeIspravan` | 5 | 75 | 11 |
| `DuzinaSegmentaMetara` | 1 | 66 | 16 |
| `DodajSegment` | 4 | 76 | 11 |

 **Screenshot finalnog stanja Code Metrics alata:**

  ![Code Metrics nakon refaktoringa](dodatak_izvjestaju/dzevad/CodeMetricsRefactor.png)

### 4.3. Zaključak o refaktoringu
 **Kratka analiza (maksimalno 3 rečenice):** Refaktoring je ciklomatsku kompleksnost `HaversineRutaRefactored` spustio sa 17 na 7, broj izvornih linija sa 58 na 30, a indeks održavanja podigao sa 44 na 56. Grananja su prešla u pomoćne metode, od kojih nijedna nema V(G) veći od 5, pa se provjera ulaza, formula segmenta i odluka o zbiru čitaju odvojeno. Tri regresijska testa potvrđuju da refaktorisana metoda daje isti rezultat kao `HaversineRuta4`.
