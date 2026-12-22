# Izvještaj – Projektni zadatak II (Verifikacija i validacija softvera)

* **Ime i prezime studenta:** Hana Helać
* **Broj indeksa:** 19925
* **Tim / Grupa:** Grupa5-Tim3
* **Analizirana metoda:** `AccountController.ResetPassword(ResetPasswordViewModel)` – POST (`gosarajevovol3/Controllers/AccountController.cs`)

---

## 0. Proširenje metode

Originalna metoda ima ciklomatsku kompleksnost **5** u Code Metrics alatu ([`code_metrics_1.png`](dodatak_izvjestaju/hana/code_metrics_1.png)), što je ispod minimuma 7, pa je proširena sa dva `if` iskaza koja imaju smisla u aplikaciji. Prvi (čvor 5) odbija prazan token prije dekodiranja, umjesto da se prazan link (očekivan slučaj) hvata tek kroz izuzetak u `catch` bloku. Drugi (čvor 12) u petlji kroz greške iz Identity-ja daje korisniku jasnu poruku za istekao link (`InvalidToken`) umjesto tehničke poruke „Invalid token.”. Metoda sadrži `if` iskaze, `try/catch`, `foreach` petlju i algoritam preračunavanja (dekodiranje Base64Url tokena u tekst).

```csharp
[HttpPost]
[ValidateAntiForgeryToken]
public async Task<IActionResult> ResetPassword(ResetPasswordViewModel model)
{
    if (!ModelState.IsValid)                                                  // 1
        return View(model);                                                   // 2

    var user = await _userManager.FindByEmailAsync(model.Email);
    if (user == null)                                                         // 3
        return RedirectToAction("ResetPasswordConfirmation");                 // 4

    if (string.IsNullOrWhiteSpace(model.Token))                               // 5 (NOVO)
    {
        ModelState.AddModelError("", "Invalid or corrupted reset link.");
        return View(model);                                                   // 6
    }

    string decodedToken;
    try
    {
        var bytes = WebEncoders.Base64UrlDecode(model.Token);                 // 7
        decodedToken = Encoding.UTF8.GetString(bytes);
    }
    catch
    {
        ModelState.AddModelError("", "Invalid or corrupted reset link.");
        return View(model);                                                   // 8
    }

    var result = await _userManager.ResetPasswordAsync(user, decodedToken, model.Password);

    if (result.Succeeded)                                                     // 9
        return RedirectToAction("ResetPasswordConfirmation");                 // 10

    foreach (var error in result.Errors)                                      // 11
    {
        if (error.Code == "InvalidToken")                                     // 12 (NOVO)
            ModelState.AddModelError("",
                "This reset link has expired. Please request a new one.");    // 13
        else
            ModelState.AddModelError("", error.Description);                  // 14
    }

    return View(model);                                                       // 15
}                                                                             // 16
```

## 1. McCabe metrika i kontrolni graf

**Početni Git commit hash (baseline):** `ea0f237`

### 1.1. Poređenje ručnog proračuna i IDE alata

| Metrika | Ručni proračun | Rezultat IDE alata (Code Metrics) | Napomena / Razlika |
| :--- | :---: | :---: | :--- |
| **Ciklomatska kompleksnost (V(G))** | 7 | 7 | Identično. Ručno: P + 1 = 6 + 1 = 7 (if, if, if, if, foreach, if – čvorovi 1, 3, 5, 9, 11, 12); bez `catch` čvora 8 i isprekidanih grana: V(G) = E − N + 2 = 20 − 15 + 2 = 7. `catch` se ne broji ni ručno (pravila iz predavanja 7: if, while, for, and, or, case) ni u alatu; ako se izuzetak računa kao grana (graf sa isprekidanim granama), V(G) = 22 − 16 + 2 = 8. |
| **Broj linija koda (LOC)** | - | 47 (izvršnih: `18`) | Original prije proširenja: 33 / 14. |
| **Indeks održavanja (MI)** | - | 53 | Original prije proširenja: 56. |
| **Dubina nasljeđivanja / Coupling** | - | 3 / `15` | DIT se odnosi na klasu `AccountController` (Controller → ControllerBase → object); coupling metode: UserManager, User, ResetPasswordViewModel, IdentityResult, IdentityError, WebEncoders, Encoding, ModelStateDictionary, IActionResult, ViewResult, RedirectToActionResult, Task... |

### 1.2. Kontrolni graf i IDE Code Metrics
* **Rukom nacrtan kontrolni graf (CFG):**

  ![Kontrolni graf](dodatak_izvjestaju/hana/kontrolni_graf.jpg)

* **Screenshot IDE Code Metrics alata:**

  ![Code Metrics - baseline](dodatak_izvjestaju/hana/code_metrics_2.png)

* **Raspisane putanje u kontrolnom grafu:**

  Čvorovi: 1 – `!ModelState.IsValid`, 2 – return View (neispravan unos), 3 – `FindByEmailAsync`, `user == null`, 4 – return Redirect (korisnik ne postoji), 5 – `IsNullOrWhiteSpace(Token)`, 6 – return View (prazan token), 7 – `try`: dekodiranje tokena, 8 – `catch`, 9 – `ResetPasswordAsync`, `Succeeded`, 10 – return Redirect (uspjeh), 11 – `foreach` greške, 12 – `error.Code == "InvalidToken"`, 13 – poruka o isteklom linku, 14 – `error.Description`, 15 – return View (s greškama), 16 – kraj. Graf ima 22 grane i 16 čvorova (sa `catch` čvorom 8 i isprekidanim granama izuzetka), odnosno 20 grana i 15 čvorova bez njih.

  Zbog petlje ukupan broj putanja nije ograničen (zavisi od broja grešaka), pa su raspisane putanje **baznog skupa od V(G) = 7 nezavisnih puteva**, uz put izuzetka (P4). Oznake P1–P8 su iste kao u komentarima testova.

  | Put | Putanja (čvorovi) | Nova grana / opis |
  | :--- | :--- | :--- |
  | P1 | 1-2-16 | 1→2: neispravan model |
  | P2 | 1-3-4-16 | 3→4: korisnik ne postoji |
  | P3 | 1-3-5-6-16 | 5→6: prazan token |
  | P4 (izuzetak) | 1-3-5-7-8-16 | 7→8: token nije ispravan Base64, izuzetak se hvata u `catch` |
  | P5 | 1-3-5-7-9-10-16 | 9→10: uspješan reset |
  | P6 | 1-3-5-7-9-11-15-16 | 11→15: neuspjeh bez grešaka (petlja 0 puta) |
  | P7 | 1-3-5-7-9-11-12-13-11-15-16 | 12→13: istekao token |
  | P8 | 1-3-5-7-9-11-12-14-11-15-16 | 12→14: druga greška (npr. slaba lozinka) |

### 1.3. Diskusija kvaliteta koda
V(G) = 7 je ispod preporučene granice 10, pa je metoda umjereno složena i za puni obuhvat grana dovoljno je 7 baznih puteva uz put izuzetka, ali je MI = 53 prema kategorijama iz predavanja 7 (< 65) u zoni „teško za održavanje”, jer metoda u 47 linija miješa validaciju forme, traženje korisnika, dekodiranje tokena, reset lozinke i mapiranje grešaka. Testabilnost je dobra jer se `UserManager` (virtualne metode `FindByEmailAsync` i `ResetPasswordAsync`) može zamijeniti fake klasom bez baze, a ostale zavisnosti kontrolera metoda ne koristi. Coupling od 15 tipova i `try/catch` koji se koristi za očekivan slučaj (neispravan link) dodatno otežavaju održavanje i usporavaju metodu.

---

## 2. White-box testiranje

**Git commit hash sa implementiranim testovima:** `26b35ea`

Testovi: `gosarajevovol3.Tests/Projekat2/Hana/ResetPasswordWhiteBoxTests.cs` (13 white-box testova), pomoćna klasa `FakeUserManager.cs` (nasljeđuje `UserManager<User>`, vraća zadane vrijednosti i pamti argumente poziva) i `ResetPasswordVerzijeTests.cs` (regresija za sve verzije iz faza 3 i 4). Iznad svakog testa u komentaru su navedeni tehnika, slučaj i putanja kroz CFG.

### 2.1. Primijenjene tehnike i pokrivenost

| Tehnika testiranja | Primjenjiva | Obrazloženje | Naziv unit test metoda u kodu |
| :--- | :---: | :--- | :---: |
| **Statement coverage** | Da | Svi iskazi su izvršeni testovima za P1, P2, P3, P4, P5, P7 i P8. | `ResetPassword_NeispravanModel_VracaFormuBezTrazenjaKorisnika`, `ResetPassword_KorisnikNePostoji_PreusmjeravaNaPotvrdu`, `ResetPassword_PrazanToken_VracaFormuSaGreskom`, `ResetPassword_TokenNijeBase64_VracaFormuSaGreskom`, `ResetPassword_UspjesanReset_PreusmjeravaNaPotvrdu`, `ResetPassword_IstekaoToken_VracaPorukuOIsteklomLinku`, `ResetPassword_SlabaLozinka_VracaOpisGreske` |
| **Branch (Decision) coverage** | Da | Svaka od 6 odluka (čvorovi 1, 3, 5, 9, petlja 11, čvor 12) je bila i T i F, uz granu izuzetka 7→8. | isti testovi kao za statement + `ResetPassword_NeuspjehBezGresaka_VracaFormuBezPoruka` (11 = F odmah) |
| **Condition coverage** | Da | Svaka odluka ima samo jedan prost uslov, pa se poklapa sa branch coverage; za `IsNullOrWhiteSpace` testiran je i prazan string i string od samih razmaka. | `ResetPassword_PrazanToken_VracaFormuSaGreskom`, `ResetPassword_TokenSamoRazmaci_VracaFormuSaGreskom`, `ResetPassword_IstekaoToken_VracaPorukuOIsteklomLinku`, `ResetPassword_SlabaLozinka_VracaOpisGreske` |
| **MCDC coverage** | Ne | Metoda nema nijedan složeni uslov (`&&`, `||`), pa nema uslova čiji bi se nezavisni utjecaj na odluku pokazivao. | - |
| **Loop coverage** | Da | Jednostavna petlja: 0, 1, 2 i m = 10 prolaza. n, n−1, n+1 nisu primjenjivi jer broj grešaka iz Identity-ja nema gornju granicu. | `ResetPassword_NeuspjehBezGresaka_VracaFormuBezPoruka`, `ResetPassword_IstekaoToken_VracaPorukuOIsteklomLinku`, `ResetPassword_DvijeGreske_VracaObjePorukeURedoslijedu`, `ResetPassword_DesetGresaka_VracaDesetPoruka` |
| **Data flow coverage** | Da | Primijenjeno na varijable `decodedToken`, `user` i parametre `model.Email`, `model.Password`, vidi tabelu ispod. | `ResetPassword_IspravanToken_UserManagerDobijaDekodiraniToken`, `ResetPassword_IspravanZahtjev_KoristiEmailKorisnikaILozinkuIzForme` |
| **Path coverage** | Ne (potpuna) | Beskonačan broj puteva zbog petlje (broj iteracija = broj grešaka). Umjesto toga pokriven je bazni skup od 7 nezavisnih puteva i put izuzetka (P1–P8). | `..._NeispravanModel_...` (P1), `..._KorisnikNePostoji_...` (P2), `..._PrazanToken_...` (P3), `..._TokenNijeBase64_...` (P4), `..._UspjesanReset_...` (P5), `..._NeuspjehBezGresaka_...` (P6), `..._IstekaoToken_...` (P7), `..._SlabaLozinka_...` (P8) |

**Data flow – DU parovi** (d = definicija, u = upotreba, broj = čvor CFG-a, d0 = parametar metode):

| DU par | Test |
| :--- | :--- |
| `decodedToken` (d7, u9) | `ResetPassword_IspravanToken_UserManagerDobijaDekodiraniToken` |
| `model.Email` (d0, u3) | `ResetPassword_IspravanZahtjev_KoristiEmailKorisnikaILozinkuIzForme` |
| `user` (d3, u3) i (d3, u9) | `ResetPassword_IspravanZahtjev_KoristiEmailKorisnikaILozinkuIzForme`, `ResetPassword_KorisnikNePostoji_PreusmjeravaNaPotvrdu` |
| `model.Password` (d0, u9) | `ResetPassword_IspravanZahtjev_KoristiEmailKorisnikaILozinkuIzForme` |
| `model.Token` (d0, u5) i (d0, u7) | `ResetPassword_PrazanToken_VracaFormuSaGreskom`, `ResetPassword_TokenNijeBase64_VracaFormuSaGreskom` |
| `result` (d9, u9) i (d9, u11) | `ResetPassword_UspjesanReset_PreusmjeravaNaPotvrdu`, `ResetPassword_IstekaoToken_VracaPorukuOIsteklomLinku` |

### 2.2. Dizajnirani testni slučajevi

| ID testa | Naziv unit test metode u kodu | Ulazni parametri | Očekivani izlaz / ponašanje | Koju granu / putanju pokriva (čvorovi sa CFG-a) |
| :--- | :--- | :--- | :--- | :--- |
| **TC-01** | `ResetPassword_NeispravanModel_VracaFormuBezTrazenjaKorisnika` | ModelState sa greškom za `Email` | `View(model)`, `FindByEmailAsync` se ne poziva | P1: `1 -> 2 -> 16` |
| **TC-02** | `ResetPassword_KorisnikNePostoji_PreusmjeravaNaPotvrdu` | `FindByEmailAsync` vraća `null` | Redirect na `ResetPasswordConfirmation`, reset se ne poziva | P2: `1 -> 3 -> 4 -> 16` |
| **TC-03** | `ResetPassword_PrazanToken_VracaFormuSaGreskom` | `Token = ""` | `View`, poruka „Invalid or corrupted reset link.” | P3: `1 -> 3 -> 5 -> 6 -> 16` |
| **TC-04** | `ResetPassword_TokenSamoRazmaci_VracaFormuSaGreskom` | `Token = "   "` | `View`, ista poruka | P3: `1 -> 3 -> 5 -> 6 -> 16` |
| **TC-05** | `ResetPassword_TokenNijeBase64_VracaFormuSaGreskom` | `Token = "a"` | `View`, ista poruka, reset se ne poziva | P4: `1 -> 3 -> 5 -> 7 -> 8 -> 16` |
| **TC-06** | `ResetPassword_UspjesanReset_PreusmjeravaNaPotvrdu` | ispravan token, `IdentityResult.Success` | Redirect na `ResetPasswordConfirmation` | P5: `1 -> 3 -> 5 -> 7 -> 9 -> 10 -> 16` |
| **TC-07** | `ResetPassword_NeuspjehBezGresaka_VracaFormuBezPoruka` | `IdentityResult.Failed()` bez grešaka | `View`, 0 poruka | P6: `1 -> 3 -> 5 -> 7 -> 9 -> 11 -> 15 -> 16` |
| **TC-08** | `ResetPassword_IstekaoToken_VracaPorukuOIsteklomLinku` | greška `InvalidToken` | `View`, „This reset link has expired. Please request a new one.” | P7: `1 -> 3 -> 5 -> 7 -> 9 -> 11 -> 12 -> 13 -> 11 -> 15 -> 16` |
| **TC-09** | `ResetPassword_SlabaLozinka_VracaOpisGreske` | greška `PasswordRequiresDigit` | `View`, originalni opis greške | P8: `1 -> 3 -> 5 -> 7 -> 9 -> 11 -> 12 -> 14 -> 11 -> 15 -> 16` |
| **TC-10** | `ResetPassword_DvijeGreske_VracaObjePorukeURedoslijedu` | `InvalidToken` + `PasswordTooShort` | obje poruke, redoslijed isti | petlja 2 ×, čvor 12 T pa F |
| **TC-11** | `ResetPassword_DesetGresaka_VracaDesetPoruka` | 10 grešaka | 10 poruka | petlja 10 × `11 -> 12 -> 14 -> 11` |
| **TC-12** | `ResetPassword_IspravanToken_UserManagerDobijaDekodiraniToken` | Base64Url(`"identity-reset-token-123"`) | reset dobija `"identity-reset-token-123"` | P5, DU (d7, u9) |
| **TC-13** | `ResetPassword_IspravanZahtjev_KoristiEmailKorisnikaILozinkuIzForme` | email `hana@test.ba`, lozinka `NovaLozinka1!` | `FindByEmailAsync` dobija email, reset dobija istog korisnika i lozinku | P5, DU (d0, u3), (d3, u9), (d0, u9) |
| **TC-14** | `ResetPasswordVerzija_IstiUlaz_IstiRezultatKaoOriginal` | 21 slučaj × 5 verzija (DynamicData) | isti rezultat kao `ResetPassword` | regresija za faze 3 i 4 |

### 2.3. Dokaz izvršavanja i pokrivenosti
**Screenshot Test Runner-a i Code Coverage alata:**

  ![Test Explorer - 13 testova](dodatak_izvjestaju/hana/testovi_whitebox.png)

  ![Code Coverage - ResetPassword](dodatak_izvjestaju/hana/pokrivenost.png)

---

## 3. Code tuning

**Alat korišten za mjerenje:** `Stopwatch` + `GC.GetTotalAllocatedBytes(precise: true)` u testu `ResetPasswordBenchmarkTests` (Release konfiguracija): 2000 poziva zagrijavanja, zatim 15 krugova × 20 000 poziva po verziji; verzije se mjere naizmjenično u svakom krugu i uzima se medijana. Mjere se dva scenarija: uspješan reset i neispravan token (token od oko 300 znakova sa jednim nedozvoljenim znakom), uz `FakeUserManager` umjesto baze. Vrijednosti u tabeli su iz istog pokretanja ([`benchmark_testovi.png`](dodatak_izvjestaju/hana/benchmark_testovi.png)); metrike svih verzija: [`code_metrics_verzije.png`](dodatak_izvjestaju/hana/code_metrics_verzije.png); regresija (84/84): [`verzije_testovi.png`](dodatak_izvjestaju/hana/verzije_testovi.png). Sve verzije imaju `[NonAction]`, da ih ASP.NET ne izloži kao nove rute.

### 3.1. Pregled primijenjenih tehnika i rezultata mjerenja

| Faza / Tehnika tuninga | Git Commit Hash | Opis izmjene | Vrijeme izvršavanja (µs) uspjeh / neispravan token | Alocirana memorija (B) uspjeh / neispravan token | McCabe (V(G)) | Indeks održavanja (MI) |
| :--- | :---: | :--- | :---: | :---: | :---: | :---: |
| **0. Baseline (prije tuninga)** | `ea0f237` | Početno stanje metode | 1.75 / 11.69 | 1880 / 1608 | 7 | 53 |
| **1. Izbjegavanje izuzetaka za kontrolu toka** | `954c6cc` | `ResetPassword2`: `try/catch` oko `WebEncoders.Base64UrlDecode` zamijenjen ručnim dekodiranjem po istim pravilima i `Convert.TryFromBase64Chars`, koji vraća `false` umjesto da baci `FormatException`. | 1.20 / 0.87 | 1880 / 1288 | 14 | 44 |
| **2. Ponovna upotreba memorije (ArrayPool)** | `954c6cc` | `ResetPassword3`: novi `char[]` i `byte[]` u svakom pozivu zamijenjeni nizovima iz `ArrayPool<T>.Shared` (`Rent`/`Return` sa `clearArray: true`, jer je token osjetljiv podatak). | 1.10 / 0.76 | 864 / 272 | 15 | 43 |
| **3. Code tuning specifičan za .NET (Span/SIMD)** | `954c6cc` | `ResetPassword4`: ručne petlje koje prepisuju token znak po znak zamijenjene vektorizovanim `Span.CopyTo`, `Replace` i `Fill`. | 0.86 / 0.53 | 864 / 272 | 11 | 44 |

### 3.2. Diskusija: performanse i kvalitet koda
**Git commit hash sa implementiranim promjenama:** `954c6cc`
Tehnika 1 je donijela najveći dobitak kod neispravnog tokena (11.69 → 0.87 µs, −93%) jer više nema bacanja izuzetka, a i uspješan poziv je brži (1.75 → 1.20 µs) jer ručno dekodiranje preskače dodatne provjere iz `WebEncoders`. Tehnika 2 je smanjila alociranu memoriju za 54% kod uspjeha (1880 → 864 B) i 79% kod neispravnog tokena (1288 → 272 B), a tehnika 3 je dodatno ubrzala oba scenarija (0.86 i 0.53 µs), pa je na kraju uspješan poziv oko 2 puta, a neispravan token oko 22 puta brži od originala. Cijena je kvalitet koda: dekodiranje, koje je bilo jedan poziv, sada je napisano u metodi sa petljama i dodatnim uslovima, pa V(G) raste sa 7 na 14 i 15, a MI pada sa 53 na 43–44, dok tehnika 3 uklanjanjem petlji vraća V(G) na 11. Mjeri se samo kod same metode jer je `UserManager` zamijenjen fake klasom, pa bi u pravoj aplikaciji, gdje upiti prema bazi traju milisekundama, ubrzanje cijelog zahtjeva bilo malo.

---

## 4. Refaktoring

**Finalni Git commit hash (nakon refaktoringa):** `7266191`

Refaktorisana je tunirana metoda `ResetPassword4`, rezultat je `ResetPassword5`; svih 105 regresijskih testova (`ResetPasswordVerzijeTests`, 21 slučaj × 5 verzija) prolaze bez izmjena ([`verzije_testovi_refaktoring.png`](dodatak_izvjestaju/hana/verzije_testovi_refaktoring.png)), a mjerenje nakon refaktoringa je u [`benchmark_testovi_refaktoring.png`](dodatak_izvjestaju/hana/benchmark_testovi_refaktoring.png).

### 4.1. Pregled refaktoring koraka po checklisti

| Redni br. | Naziv refaktoring tehnike | Stavka iz checkliste (Predavanje 8-1) | Kratki opis promjene u kodu |
| :---: | :--- | :--- | :--- |
| **1.** | `Replace a magic number with a named constant` | `Data Level Refactorings – Replace a magic number with a named constant; razlog: Code is duplicated` | `Uvedene konstante PorukaNeispravanLink (ista poruka bila je 3 puta), PorukaIstekaoLink, KodIstekaoToken i AkcijaPotvrdaReseta = nameof(ResetPasswordConfirmation) umjesto string literala.` |
| **2.** | `Extract Method` | `Routine Level Refactorings – Extract a routine; razlog: A routine is too long` | `Cijelo dekodiranje (provjera praznog tokena, dužina, ArrayPool, Span, TryFromBase64Chars) izdvojeno u private static bool TryDekodirajToken(string?, out string).` |
| **3.** | `Consolidate duplicated code fragments` | `Statement Level Refactorings – Consolidate fragments that are duplicated within different parts of a conditional; razlog: Code is duplicated` | `Tri ista bloka AddModelError + return View(model) spojena u jedan if (!TryDekodirajToken(...)).` |
| **4.** | `Replace an expression with a routine` | `Data Level Refactorings – Replace an expression with a routine; razlog: A loop is too long or too deeply nested` | `if/else iz tijela petlje izdvojen u PorukaZaGresku(IdentityError), pa je tijelo petlje jedan red.` |
| **5.** | `Return as soon as you know the answer` | `Statement Level Refactorings – Return as soon as you know the answer instead of assigning a return value` | `TryDekodirajToken odmah vraća false za prazan token i nemoguću dužinu; uslovni izraz za dužinu sa dopunom (ostatak == 0 ? … : …) zamijenjen jednim izrazom token.Length + (4 − ostatak) % 4.` |

### 4.2. Poređenje metrika poslije tuninga i poslije refaktoringa

| Metrika (Code Metrics) | Poslije Code Tuninga (Faza 3) | Poslije Refaktoringa (Faza 4) | Promjena (Δ) |
| :--- | :---: | :---: | :---: |
| **Ciklomatska kompleksnost (V(G))** | 11 | 6 | -5 |
| **Broj linija koda (LOC)** | 63 | 27 | -36 |
| **Indeks održavanja (MI)** | 44 | 59 | +15 |
| **Class Coupling** | 18 | 12 | -6 |

Izdvojene pomoćne metode:

| Metoda | V(G) | MI | LOC |
| :--- | :---: | :---: | :---: |
| `TryDekodirajToken` | 4 | 54 | 30 |
| `PorukaZaGresku` | 2 | 90 | 5 |

**Screenshot finalnog stanja Code Metrics alata:**

  ![Code Metrics - nakon refaktoringa](dodatak_izvjestaju/hana/code_metrics_refaktoring.png)

### 4.3. Zaključak o refaktoringu
Izdvajanjem dekodiranja (R2) i spajanjem dupliranih blokova (R3) `ResetPassword5` je sa V(G) = 11 pao na 6, sa 63 na 27 linija i sa coupling 18 na 12, a MI je porastao sa 44 na 59, pa je bolji od originala (V(G) 7, MI 53) po svim metrikama, iako je MI i dalje ispod granice 65. Zbir V(G) novih metoda (6 + 4 + 2 = 12) približno je jednak prethodnom jer je složenost samo raspoređena, ali svaka metoda sada radi jednu stvar, a `PorukaZaGresku` (MI = 90) je u zoni „lako za održavanje”. Mjerenje nakon refaktoringa (0.69 µs i 864 B kod uspjeha, isto kao `ResetPassword4`, naspram 1.51 µs i 1880 B originala u istom pokretanju) i svih 105 regresijskih testova potvrđuju da su ponašanje i dobitak od tuninga zadržani.
