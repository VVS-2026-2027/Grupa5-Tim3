# Izvještaj – Projektni zadatak II (Verifikacija i validacija softvera)

* **Ime i prezime studenta:** Amina Đuderija
* **Broj indeksa:** 20040
* **Tim / Grupa:** Grupa5-Tim3
* **Analizirana metoda:** `ReviewController.Leave(ReviewFormViewModel model)` – POST (`gosarajevovol3/Controllers/ReviewController.cs`)

---

## 0. Proširenje metode

Prije proširenja metoda je imala ručno izračunatu kompleksnost V(G) = 9, ali nije sadržavala petlju ni algoritam preračunavanja, koje zadatak traži. Zato je nakon spremanja recenzije dodano: učitavanje svih ocjena objekta, `foreach` petlja za sumu, računanje prosjeka zaokruženog na jednu decimalu i `if` koji za prosjek >= 4.5 dodaje oznaku `topRated`. Metoda se kompajlira i postojeći testovi prolaze.

**Prije proširenja** metoda je nakon `SaveChangesAsync()` samo preusmjeravala korisnika:

```csharp
return RedirectToAction("HospitalityDetails", "ThingsToDo",
    new { id = model.HospitalityId });
```

**Poslije proširenja:**

```csharp
var ratings = await _context.Reviews
    .Where(r => r.HospitalityId == model.HospitalityId)
    .Select(r => r.Rating)
    .ToListAsync();

int sum = 0;
foreach (int rating in ratings)
{
    sum += rating;
}
double average = (double)sum / ratings.Count;

var routeValues = new RouteValueDictionary
{
    ["id"] = model.HospitalityId,
    ["average"] = Math.Round(average, 1)
};
if (average >= 4.5)
{
    routeValues["topRated"] = true;
}

return RedirectToAction("HospitalityDetails", "ThingsToDo", routeValues);
```

**Cijela metoda sa brojevima čvorova iz kontrolnog grafa:**

```csharp
if (User.Identity?.IsAuthenticated != true)                          // 1
    return RedirectToAction("Login", "Account");                     // 2
var user = await _context.RegisteredUsers
    .FirstOrDefaultAsync(u => u.Email == User.Identity.Name);        // 3
if (user == null)                                                    // 3
    return RedirectToAction("Login", "Account");                     // 4
if (model.Rating < 1 || model.Rating > 5)                            // 5, 6
    ModelState.AddModelError(...);                                   // 7
if (string.IsNullOrWhiteSpace(model.Comment))                        // 8
    ModelState.AddModelError(...);                                   // 9
if (!ModelState.IsValid)                                             // 10
{
    ...
    return View(model);                                              // 11
}
if (model.ReviewId.HasValue)                                         // 12
{
    var review = await ...;                                          // 13
    if (review == null) return NotFound();                           // 13, 14
    ...                                                              // 15
}
else
{
    _context.Reviews.Add(...);                                       // 16
}
await _context.SaveChangesAsync();                                   // 17
var ratings = await ...;                                             // 17
int sum = 0;                                                         // 17
foreach (int rating in ratings)                                      // 18
{
    sum += rating;                                                   // 19
}
double average = (double)sum / ratings.Count;                        // 20
var routeValues = new RouteValueDictionary { ... };                  // 20
if (average >= 4.5)                                                  // 21
{
    routeValues["topRated"] = true;                                  // 22
}
return RedirectToAction("HospitalityDetails", "ThingsToDo", routeValues); // 23
                                                                          // 24
```

## 1. McCabe metrika i kontrolni graf

**Početni Git commit hash (baseline):** `6b37002`

### 1.1. Poređenje ručnog proračuna i IDE alata

| Metrika | Ručni proračun | Rezultat IDE alata (Code Metrics) | Napomena / Razlika |
| :--- | :---: | :---: | :--- |
| **Ciklomatska kompleksnost ($V(G)$)** | `11` | `15` | V(G) = E − N + 2 = 33 − 24 + 2 = 11; P + 1 = 10 + 1 = 11. Alat dodatno broji `?.` (2 puta), `??` i `&&`. |
| **Broj linija koda (LOC)** | - | `74` (izvršnih: `33`) | - |
| **Indeks održavanja (MI)** | - | `42` | - |
| **Dubina nasljeđivanja / Coupling** | - | `3` / `28` | Dubina nasljeđivanja odnosi se na klasu `ReviewController`, a coupling na metodu. |

### 1.2. Kontrolni graf i IDE Code Metrics
* **Rukom nacrtan kontrolni graf (CFG):**
  ![Kontrolni graf](dodatak_izvjestaju/amina/kontrolni_graf1.jpg)
* **Screenshot IDE Code Metrics alata:**
  ![Code Metrics - baseline](dodatak_izvjestaju/amina/code_metrics_baseline.jpg)
* **Raspisane putanje u kontrolom grafu:**
  Zbog petlje ukupan broj putanja zavisi od broja recenzija, pa je raspisan bazni skup od V(G) = 11 nezavisnih puteva.

| Put | Putanja (čvorovi) | Opis |
| :--- | :--- | :--- |
| P1 | 1-2-24 | korisnik nije prijavljen |
| P2 | 1-3-4-24 | korisnik ne postoji u bazi |
| P3 | 1-3-5-6-8-10-12-16-17-18-19-18-20-21-22-23-24 | nova recenzija, prosjek ≥ 4.5 |
| P4 | 1-3-5-7-8-10-11-24 | ocjena manja od 1 |
| P5 | 1-3-5-6-7-8-10-11-24 | ocjena veća od 5 |
| P6 | 1-3-5-6-8-9-10-11-24 | prazan komentar |
| P7 | 1-3-5-6-8-10-11-24 | `ModelState` neispravan i prije provjera u metodi |
| P8 | 1-3-5-6-8-10-12-13-14-24 | recenzija za izmjenu nije pronađena |
| P9 | 1-3-5-6-8-10-12-13-15-17-18-19-18-20-21-22-23-24 | izmjena recenzije, prosjek ≥ 4.5 |
| P10 | 1-3-5-6-8-10-12-16-17-18-19-18-20-21-23-24 | nova recenzija, prosjek < 4.5 |
| P11 | 1-3-5-6-8-10-12-13-15-17-18-20-21-23-24 | 0 prolaza kroz petlju (izmjena uz `HospitalityId` bez recenzija, prosjek je `NaN`) |

### 1.3. Diskusija kvaliteta koda
**Kratka analiza (maksimalno 3 rečenice):** Kompleksnost (ručno 11, alatom 15) prelazi preporučenu granicu 10, pa je za testiranje metode potreban veći broj testnih slučajeva. Indeks održavanja 42 i coupling 28 ukazuju na to da je metoda teška za održavanje i da zavisi od velikog broja tipova. Uzrok je što jedna metoda provjerava korisnika, validira unos, sprema recenziju, računa prosjek i priprema preusmjerenje, pa su to kandidati za izdvajanje tokom refaktoringa.

---

## 2. White-box testiranje

**Git commit hash sa implementiranim testovima:** `600b067`

Testovi: `gosarajevovol3.Tests/Projekat2/Amina/LeaveWhiteBoxTests.cs` (15 testnih metoda, 18 izvršavanja zbog `DataRow`). Koristi se EF Core InMemory baza, nova za svaki test, a prijavljeni korisnik se postavlja preko `TestHelper.SetUser`.


### 2.1. Primijenjene tehnike i pokrivenost (Code Coverage)

| Tehnika testiranja | Primjenjiva? (Da/Ne) | Obrazloženje (ako nije primjenjiva) | Naziv unit test metoda u kodu |
| :--- | :---: | :--- | :--- |
| **Statement coverage** | `Da` | Minimalni skup od 7 testova izvršava sve iskaze (čvorove). | `TC01_NijePrijavljen_PreusmjeravaNaLogin`, `TC02_KorisnikNePostoji_PreusmjeravaNaLogin`, `TC03_NovaRecenzija_VisokProsjek_TopRated`, `TC04_OcjenaManjaOdJedan_VracaFormu`, `TC06_PrazanKomentar_VracaFormu`, `TC08_RecenzijaZaIzmjenuNijeNadjena_NotFound`, `TC09_IzmjenaRecenzije_VisokProsjek_TopRated` |
| **Branch (Decision) coverage** | `Da` | Svaka odluka (čvorovi 1, 3, 5, 6, 8, 10, 12, 13, 18, 21) ima ishod T i F. | `TC01_NijePrijavljen_PreusmjeravaNaLogin`, `TC02_KorisnikNePostoji_PreusmjeravaNaLogin`, `TC03_NovaRecenzija_VisokProsjek_TopRated`, `TC04_OcjenaManjaOdJedan_VracaFormu`, `TC05_OcjenaVecaOdPet_VracaFormu`, `TC06_PrazanKomentar_VracaFormu`, `TC08_RecenzijaZaIzmjenuNijeNadjena_NotFound`, `TC09_IzmjenaRecenzije_VisokProsjek_TopRated`, `TC10_NovaRecenzija_NizakProsjek_NijeTopRated` |
| **Condition coverage** | `Da` | Složeni uslov `Rating < 1 \|\| Rating > 5` (c1, c2) i uslov u LINQ upitu `r.Id == ... && r.RegisteredUserId == ...`. Na nivou prevedenog koda dodatno `?.` i `??`. | `TC04_OcjenaManjaOdJedan_VracaFormu`, `TC05_OcjenaVecaOdPet_VracaFormu`, `TC10_NovaRecenzija_NizakProsjek_NijeTopRated`, `TC08_RecenzijaZaIzmjenuNijeNadjena_NotFound`, `TC09_IzmjenaRecenzije_VisokProsjek_TopRated`, `TC14_NeispravnaOcjenaNepostojeciObjekat_PrazanNaziv`, `TC15_KorisnikBezIdentiteta_PreusmjeravaNaLogin` |
| **MCDC coverage** | `Da` | N + 1 = 3 testa po uslovu. Za `\|\|`: (T,–)→T, (F,T)→T, (F,F)→F. Za `&&`: (F,–)→F, (T,F)→F, (T,T)→T. Zbog short-circuit evaluacije korišten je masking MCDC. | `TC04_OcjenaManjaOdJedan_VracaFormu`, `TC05_OcjenaVecaOdPet_VracaFormu`, `TC10_NovaRecenzija_NizakProsjek_NijeTopRated`, `TC08_RecenzijaZaIzmjenuNijeNadjena_NotFound`, `TC09_IzmjenaRecenzije_VisokProsjek_TopRated` |
| **Loop coverage** | `Da` | Jednostavna petlja: 0, 1, 2, m = 5 i 100 prolaza. n−1, n, n+1 nisu primjenjivi jer broj recenzija nema gornju granicu. | `TC11_IzmjenaUzObjekatBezRecenzija_ProsjekNaN`, `TC03_NovaRecenzija_VisokProsjek_TopRated`, `TC12_ViseProlazaKrozPetlju_RacunaProsjek` |
| **Data flow coverage** | `Da` | Primijenjeno na varijable `sum` i `average`, vidi tabelu ispod. | `TC03_NovaRecenzija_VisokProsjek_TopRated`, `TC09_IzmjenaRecenzije_VisokProsjek_TopRated`, `TC10_NovaRecenzija_NizakProsjek_NijeTopRated`, `TC11_IzmjenaUzObjekatBezRecenzija_ProsjekNaN`, `TC12_ViseProlazaKrozPetlju_RacunaProsjek` |
| **Path coverage** | `Ne` (potpuna) | Broj puteva zavisi od broja prolaza kroz petlju, pa je neograničen. Pokriven je bazni skup od V(G) = 11 nezavisnih puteva (P1–P11). | `TC01_NijePrijavljen_PreusmjeravaNaLogin`, `TC02_KorisnikNePostoji_PreusmjeravaNaLogin`, `TC03_NovaRecenzija_VisokProsjek_TopRated`, `TC04_OcjenaManjaOdJedan_VracaFormu`, `TC05_OcjenaVecaOdPet_VracaFormu`, `TC06_PrazanKomentar_VracaFormu`, `TC07_ModelStateVecNeispravan_VracaFormu`, `TC08_RecenzijaZaIzmjenuNijeNadjena_NotFound`, `TC09_IzmjenaRecenzije_VisokProsjek_TopRated`, `TC10_NovaRecenzija_NizakProsjek_NijeTopRated`, `TC11_IzmjenaUzObjekatBezRecenzija_ProsjekNaN` |

**Data flow (parovi definicija–upotreba, brojevi su čvorovi sa CFG-a):**

| Varijabla | Definicija | Upotreba | Test |
| :--- | :---: | :---: | :--- |
| `sum` | 17 | 19 | TC03 |
| `sum` | 17 | 20 | TC11 |
| `sum` | 19 | 19 | TC12 |
| `sum` | 19 | 20 | TC09 |
| `average` | 20 | 21 (T) | TC03 |
| `average` | 20 | 21 (F) | TC10 |


### 2.2. Dizajnirani testni slučajevi (Pregled)

| ID testa | Naziv unit test metode u kodu | Ulazni parametri | Očekivani izlaz / ponašanje | Koju granu / putanju pokriva (čvorovi sa CFG-a) |
| :--- | :--- | :--- | :--- | :--- |
| **TC-01** | `TC01_NijePrijavljen_PreusmjeravaNaLogin` | korisnik nije prijavljen | redirect na `Account/Login` | P1: 1-2-24 |
| **TC-02** | `TC02_KorisnikNePostoji_PreusmjeravaNaLogin` | e-mail `nepoznat@test.ba` | redirect na `Account/Login` | P2: 1-3-4-24 |
| **TC-03** | `TC03_NovaRecenzija_VisokProsjek_TopRated` | Rating = 5, nova recenzija | prosjek 5.0, `topRated`, 1 recenzija | P3: 1-3-5-6-8-10-12-16-17-18-19-18-20-21-22-23-24 |
| **TC-04** | `TC04_OcjenaManjaOdJedan_VracaFormu` | Rating = 0 | forma, greška za `Rating` | P4: 1-3-5-7-8-10-11-24 |
| **TC-05** | `TC05_OcjenaVecaOdPet_VracaFormu` | Rating = 6 | forma, greška za `Rating` | P5: 1-3-5-6-7-8-10-11-24 |
| **TC-06** | `TC06_PrazanKomentar_VracaFormu` | Rating = 4, Comment = tri razmaka | forma, greška za `Comment` | P6: 1-3-5-6-8-9-10-11-24 |
| **TC-07** | `TC07_ModelStateVecNeispravan_VracaFormu` | `ModelState` već ima grešku | forma, ništa se ne sprema | P7: 1-3-5-6-8-10-11-24 |
| **TC-08** | `TC08_RecenzijaZaIzmjenuNijeNadjena_NotFound` | ReviewId = 999; ReviewId = 50 (tuđa) | `NotFound`, ocjena nepromijenjena | P8: 1-3-5-6-8-10-12-13-14-24 |
| **TC-09** | `TC09_IzmjenaRecenzije_VisokProsjek_TopRated` | ReviewId = 50 (svoja), Rating = 5 | ocjena izmijenjena, prosjek 5.0, `topRated` | P9: 1-3-5-6-8-10-12-13-15-17-18-19-18-20-21-22-23-24 |
| **TC-10** | `TC10_NovaRecenzija_NizakProsjek_NijeTopRated` | Rating = 3, nova recenzija | prosjek 3.0, bez `topRated` | P10: 1-3-5-6-8-10-12-16-17-18-19-18-20-21-23-24 |
| **TC-11** | `TC11_IzmjenaUzObjekatBezRecenzija_ProsjekNaN` | ReviewId = 50, HospitalityId = 999 | prosjek `NaN`, bez `topRated` | P11: 1-3-5-6-8-10-12-13-15-17-18-20-21-23-24 |
| **TC-12** | `TC12_ViseProlazaKrozPetlju_RacunaProsjek` | Rating = 4; ukupno 2, 5, 100 recenzija | prosjek 4.0, bez `topRated` | kao P10, (18-19) se ponavlja 2, 5, 100 puta |
| **TC-13** | `TC13_ProsjekTacnoNaGranici_TopRated` | postojeća ocjena 4, nova 5 | prosjek 4.5 (granica), `topRated` | kao P3, 2 prolaza kroz petlju |
| **TC-14** | `TC14_NeispravnaOcjenaNepostojeciObjekat_PrazanNaziv` | Rating = 0, HospitalityId = 999 | forma, `HospitalityName` prazan | P4, uz `h == null` u čvoru 11 |
| **TC-15** | `TC15_KorisnikBezIdentiteta_PreusmjeravaNaLogin` | `ClaimsPrincipal` bez identiteta | redirect na `Account/Login` | P1, uz `User.Identity == null` |

-Uočeni nedostatak (TC-11): pri izmjeni recenzije `HospitalityId` iz forme se ne provjerava, pa za objekat bez recenzija prosjek postaje `NaN`.

### 2.3. Dokaz izvršavanja i pokrivenosti
**Screenshot Test Runner-a i Code Coverage alata:**

![Test Explorer - 18 testova](dodatak_izvjestaju/amina/testovi1.png)

![Code Coverage - ReviewController.Leave 100%](dodatak_izvjestaju/amina/pokrivenost2.png)

---

## 3. Code Tuning (Optimizacija performansi)

**Alat korišten za mjerenje:** `Stopwatch` + `GC.GetTotalAllocatedBytes(true)` u testu `LeaveBenchmarkTests.Mjerenje` (Release konfiguracija): 200 poziva zagrijavanja po verziji, zatim 15 krugova × 100 poziva po verziji; verzije se mjere naizmjenično u svakom krugu i uzima se medijana. Ulaz: izmjena postojeće recenzije (da baza ne raste između poziva) za objekat sa 500 recenzija, EF Core InMemory baza. Vrijednosti u tabeli su iz istog pokretanja ([`mjerenje_tuning3.png`](dodatak_izvjestaju/amina/mjerenje_tuning3.png)); pojedinačna mjerenja po fazama: [`mjerenje_tuning1.png`](dodatak_izvjestaju/amina/mjerenje_tuning1.png), [`mjerenje_tuning2.png`](dodatak_izvjestaju/amina/mjerenje_tuning2.png); metrike po fazama: [`code_metrics_tuning1.jpg`](dodatak_izvjestaju/amina/code_metrics_tuning1.jpg), [`code_metrics_tuning2.jpg`](dodatak_izvjestaju/amina/code_metrics_tuning2.jpg), [`code_metrics_tuning3.jpg`](dodatak_izvjestaju/amina/code_metrics_tuning3.jpg).


### 3.1. Pregled primijenjenih tehnika i rezultata mjerenja

| Faza / Tehnika tuninga | Git Commit Hash | Opis izmjene (1 rečenica)                                                                                                                   | Vrijeme izvršavanja ($\mu s$) | Alocirana memorija (KB) | McCabe ($V(G)$) | Indeks održavanja (MI) |
| :--- | :---: |:--------------------------------------------------------------------------------------------------------------------------------------------| :---: | :---: | :---: | :---: |
| **0. Baseline (prije tuninga)** | `6b37002` | Početno stanje metode                                                                                                                       | `530.7 µs` | `391.0 KB` | `15` | `42` |
| **1. Tuning pristupa podacima (učitavanje samo potrebnog)** | `a6b9e10` | `Leave2`: umjesto cijelog korisnika učitava se samo njegov `Id` i uklonjen je nepotreban poziv `Reviews.Update` nad već praćenim entitetom. | `495.5 µs` | `386.4 KB` | `15` | `42` |
| **2. Tuning petlje (uklanjanje petlje agregacijom u upitu)** | `d6f3489` | `Leave3`: učitavanje liste svih ocjena i `foreach` petlja zamijenjeni su upitom `GroupBy` koji direktno vraća sumu i broj ocjena.           | `500.7 µs` | `352.4 KB` | `15` | `42` |
| **3. Tuning logičkih izraza (spajanje dva poređenja)** | `2eb7fb5` | `Leave4`: uslov `Rating < 1 \|\| Rating > 5` zamijenjen je jednim poređenjem `(uint)(Rating - 1) > 4`.                                      | `500.6 µs` | `352.4 KB` | `14` | `43` |

### 3.2. Diskusija (Performanse vs. Kvalitet koda)
**Git commit hash sa implementiranim promjenama:** `2eb7fb5`

**Kratka analiza (maksimalno 4 rečenice):** Tuning 1 je donio najveće ubrzanje (530.7 → 495.5 µs, −6.6%), dok tuning 2 (+1.0%) i tuning 3 (0.0%) u odnosu na prethodnu verziju nisu pokazali razliku veću od šuma mjerenja, jer se vrijeme originala između pokretanja kretalo od 530.7 do 617.2 µs. Najveći dobitak u memoriji donio je tuning 2 (386.4 → 352.4 KB, −34 KB po pozivu) jer se lista od 500 ocjena više ne materijalizira, a finalna verzija ukupno alocira 9.9% manje od originala (mjereno na InMemory bazi, pa se rezultati na stvarnoj SQL bazi mogu razlikovati). V(G) ostaje 15 u prve dvije tehnike (u drugoj je uklonjen `foreach`, ali je dodan uslovni operator `?:`), a MI ostaje 42. Tehnika 3 uklanja operator `||`, pa V(G) pada na 14 i MI raste na 43, ali je izraz s `uint` konverzijom manje čitljiv od originalnog uslova.

-Provjera ispravnosti: Test `Leave4_GraniceOcjene` potvrđuje da finalna verzija prihvata ocjene 1 i 5, a odbija 0 i 6.

---

## 4. Refaktoring

**Finalni Git commit hash (nakon refaktoringa):** `a4589ae`
Refaktorisana je tunirana metoda `Leave4`. Testovi `Leave4_IstoKaoOriginal` (7 slučajeva) i `Leave4_GraniceOcjene` (4 slučaja) prolaze, a mjerenje nakon refaktoringa je u
![`mjerenje_refaktoring.png`](dodatak_izvjestaju/amina/mjerenje_refaktoring.png).

### 4.1. Pregled refaktoring koraka po checklisti

| Redni br. | Naziv refaktoring tehnike | Stavka iz checkliste (Predavanje 8-1) | Kratki opis promjene u kodu |
| :---: | :--- | :--- | :--- |
| **1.** | `Replace a magic number with a named constant` | `Data Level Refactorings` | Uvedene konstante `MinRating`, `MaxRating`, `TopRatedThreshold` i `AverageDecimals`. |
| **2.** | `Extract a routine` | `Routine Level Refactorings; razlog: A routine is too long` | Izdvojene `FindCurrentUserId`, `ValidateReview`, `ShowForm`, `TrySaveReview`, `AddReview`, `TryUpdateReview`, `CalculateAverageRating` i `BuildRouteValues`. |
| **3.** | `Move a complex boolean expression into a well-named boolean function` | `Statement Level Refactorings` | Provjera opsega ocjene prebačena u `IsRatingInRange`. |
| **4.** | `Rename a variable with a clearer or more informative name` | `Data Level Refactorings` | Varijabla `h` preimenovana u `hospitality`. |
| **5.** | `Hide routines that are not intended to be used outside the class` | `Class Interface Refactorings` | Sve izdvojene metode su `private`. |


### 4.2. Poređenje metrika (Poslije tuninga vs. Poslije refaktoringa)

| Metrika (Code Metrics) | Poslije Code Tuninga (Faza 3) | Poslije Refaktoringa (Faza 4) | Promjena ($\Delta$) |
| :--- | :---: | :---: | :---: |
| **Ciklomatska kompleksnost ($V(G)$)** | `14` | `4` | `-10` |
| **Broj linija koda (LOC)** | `73` | `18` | `-55` |
| **Broj izvršnih linija** | `31` | `8` | `-23` |
| **Indeks održavanja (MI)** | `43` | `63` | `+20` |
| **Coupling** | `29` | `9` | `-20` |

**Screenshot finalnog stanja Code Metrics alata:**
![Code Metrics - nakon refaktoringa](dodatak_izvjestaju/amina/code_metrics_refaktoring.png)

### 4.3. Zaključak o refaktoringu
**Kratka analiza (maksimalno 3 rečenice):** Refaktoring je `Leave4` sveo sa V(G) = 14 na 4 i sa 73 na 18 linija, a MI je porastao sa 43 na 63, pa se glavna metoda sada čita kao niz jasno imenovanih koraka. Ukupna logika nije nestala, nego je raspoređena u manje metode s pojedinačnim odgovornostima, koje se lakše razumiju i mijenjaju. Mjerenje nakon refaktoringa (523.4 µs i 352.9 KB, naspram 553.1 µs i 391.0 KB originala u istom pokretanju) i regresijski testovi pokazuju da su ponašanje u testiranim slučajevima i dobitak u memoriji zadržani.