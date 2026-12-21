# Izvještaj - VVS projekat, 2. dio

**Hana Helać**

Za drugi dio projekta odabrala sam metodu `ResetPassword(ResetPasswordViewModel)` iz klase `AccountController`. To je POST akcija koja korisniku postavlja novu lozinku nakon što klikne na link iz emaila. Metoda provjerava formu, traži korisnika po emailu, dekodira token iz linka, poziva `UserManager.ResetPasswordAsync` i, ako reset ne uspije, prikazuje greške korisniku.

Metodu sam izabrala jer već ima nekoliko `if` iskaza, `try/catch` blok i `foreach` petlju, a nije prevelika, pa se kontrolni graf može nacrtati ručno.

Kod i testovi se nalaze na branchu `projekat-2`:

| Šta | Gdje |
|---|---|
| metoda i sve verzije | `gosarajevovol3/Controllers/AccountController.cs` |
| testovi | `gosarajevovol3.Tests/Projekat2/Hana/` |
| slike | `dodatak_izvjestaju/hana/` |

## Proširenje metode

Prije bilo kakvih izmjena izračunala sam Code Metrics za originalnu metodu. Ciklomatska kompleksnost je bila 5, a minimum za projekat je 7.

![Code Metrics originalne metode](dodatak_izvjestaju/hana/code_metrics_1.png)

| Verzija | MI | CC | Class Coupling | Lines of Source | Lines of Executable |
|---|---|---|---|---|---|
| original | 56 | 5 | 15 | 33 | 14 |

Zato sam metodu proširila sa dva `if` iskaza koja imaju smisla u aplikaciji:

1. Prije dekodiranja tokena provjerava se da li je token prazan. U originalu bi se prazan token "uhvatio" tek kroz izuzetak u `catch` bloku, a prazan link je normalna situacija, a ne izuzetak.
2. U petlji koja prolazi kroz greške iz Identity-ja, za grešku s kodom `InvalidToken` prikazuje se jasnija poruka ("This reset link has expired. Please request a new one.") umjesto tehničke poruke "Invalid token.".

```csharp
if (string.IsNullOrWhiteSpace(model.Token))
{
    ModelState.AddModelError("", "Invalid or corrupted reset link.");
    return View(model);
}
...
foreach (var error in result.Errors)
{
    if (error.Code == "InvalidToken")
        ModelState.AddModelError("", "This reset link has expired. Please request a new one.");
    else
        ModelState.AddModelError("", error.Description);
}
```

Nakon proširenja Code Metrics pokazuje CC = 7.

![Code Metrics nakon proširenja](dodatak_izvjestaju/hana/code_metrics_2.png)

| Verzija | MI | CC | Class Coupling | Lines of Source | Lines of Executable |
|---|---|---|---|---|---|
| prošireno (baseline) | 53 | 7 | 15 | 47 | 18 |

## 1. McCabe metrika i kontrolni graf

Kontrolni graf sam nacrtala za proširenu metodu. Čvorovi su označeni i u kodu komentarima `// [1]` do `// [16]`.

| Čvor | Šta predstavlja |
|---|---|
| 1 | `!ModelState.IsValid` ? |
| 2 | return View (neispravan unos) |
| 3 | `FindByEmailAsync`, `user == null` ? |
| 4 | return Redirect ResetPasswordConfirmation (korisnik ne postoji) |
| 5 | `IsNullOrWhiteSpace(model.Token)` ? |
| 6 | AddModelError, return View (prazan token) |
| 7 | try: `Base64UrlDecode`, `GetString` |
| 8 | catch: AddModelError, return View |
| 9 | `ResetPasswordAsync`, `result.Succeeded` ? |
| 10 | return Redirect ResetPasswordConfirmation (uspjeh) |
| 11 | foreach greške (ima li još?) |
| 12 | `error.Code == "InvalidToken"` ? |
| 13 | AddModelError (poruka o isteklom linku) |
| 14 | AddModelError (`error.Description`) |
| 15 | return View (s greškama) |
| 16 | kraj, jedinstveni izlaz |

![Kontrolni graf](dodatak_izvjestaju/hana/kontrolni_graf.jpg)

Isprekidanom linijom je označen tok izuzetka (7 → 8 → 16). Svi `return` iskazi idu u zajednički čvor 16, da bi graf imao jedan ulaz i jedan izlaz.

Graf ima 16 čvorova i 22 grane, pa je:

- V(G) = E − N + 2 = 22 − 16 + 2 = **8**
- preko predikatskih čvorova (1, 3, 5, 7, 9, 11, 12): V(G) = P + 1 = 7 + 1 = **8**
- preko regiona: 7 zatvorenih + 1 vanjski = **8**

Sva tri načina daju isti rezultat, pa je graf dobro nacrtan.

**Poređenje s Code Metrics:** ručno sam dobila 8, a Visual Studio pokazuje 7. Razlika je zbog `try/catch` bloka. U grafu sam izuzetak nacrtala kao posebnu granu, jer to zaista jeste druga putanja kroz metodu, ali Code Metrics `catch` ne broji kao odluku. Broji samo `if`, petlje i operatore kao što su `&&`, `||`, `?:`, `??` i `?.`. Isto se vidi i kod originalne metode: ručno ima 6, a VS pokazuje 5.

**Kvalitet koda:** CC = 7 je još uvijek prihvatljivo (do 10 se smatra jednostavnim kodom), ali znači da metoda ima 8 nezavisnih putanja i da treba najmanje 8 testova da se sve pokriju. Maintainability Index je 53, što je u zelenoj zoni, ali je pao sa 56 jer je metoda postala duža. Class Coupling 15 je očekivan za akciju kontrolera, jer metoda koristi `UserManager`, `WebEncoders`, `Encoding`, `IdentityResult`, `ModelState` i druge klase. Metoda radi dosta različitih stvari odjednom (validacija, dekodiranje, reset, poruke), pa je dobar kandidat za refaktoring.

## 2. White box testiranje

Testovi su u fajlu `ResetPasswordWhiteBoxTests.cs` (13 testova, kategorija `VVS2HanaWhiteBox`).

Metoda zavisi samo od `UserManager<User>`, a pravi UserManager traži bazu. Zato sam napravila klasu `FakeUserManager`, koja nasljeđuje `UserManager<User>` i preklapa metode `FindByEmailAsync` i `ResetPasswordAsync`. Fake vraća vrijednosti koje test zada, broji koliko puta je pozvan i pamti s kojim argumentima je pozvan. Tako u testu mogu provjeriti, na primjer, da se reset uopšte ne poziva kad je token neispravan. Nisam koristila Moq ni drugi dodatni paket.

Iznad svakog testa je komentar s white box metodom i slučajem koji se testira, npr:

```csharp
// Statement (catch blok) + Branch (cvor 7 = izuzetak), put P4: 1-3-5-7-8-16.
// Token "a" nije ispravan Base64Url (duzina 1), pa Base64UrlDecode baca FormatException.
[TestMethod]
[TestCategory("VVS2HanaWhiteBox")]
public async Task ResetPassword_TokenNijeBase64_VracaFormuSaGreskom()
```

Korištene metode:

- **Pokrivanje iskaza i grana:** svaka od 7 odluka je u nekom testu bila i tačna i netačna.
- **Pokrivanje uslova:** svaki `if` ima samo jedan uslov, pa je to isto kao pokrivanje grana. Za `IsNullOrWhiteSpace` sam dodatno testirala i prazan string i string od samih razmaka.
- **MC/DC** nije primjenjiv, jer metoda nema nijedan složeni uslov sa `&&` ili `||`.
- **Pokrivanje putanja:** V(G) = 8, pa ima 8 osnovnih putanja i svaka ima svoj test.
- **Testiranje petlje:** petlja kroz greške je testirana sa 0, 1, 2 i 10 prolaza. Gornja granica broja grešaka ne postoji, pa slučajevi n−1, n i n+1 nisu primjenjivi.
- **Data flow:** provjerila sam da dekodirani token (definisan u čvoru 7) stigne do `ResetPasswordAsync` (čvor 9), i isto za korisnika, email i lozinku.

| Put | Čvorovi | Test |
|---|---|---|
| P1 | 1-2-16 | `NeispravanModel_VracaFormuBezTrazenjaKorisnika` |
| P2 | 1-3-4-16 | `KorisnikNePostoji_PreusmjeravaNaPotvrdu` |
| P3 | 1-3-5-6-16 | `PrazanToken_VracaFormuSaGreskom`, `TokenSamoRazmaci_...` |
| P4 | 1-3-5-7-8-16 | `TokenNijeBase64_VracaFormuSaGreskom` |
| P5 | 1-3-5-7-9-10-16 | `UspjesanReset_PreusmjeravaNaPotvrdu` |
| P6 | 1-3-5-7-9-11-15-16 | `NeuspjehBezGresaka_VracaFormuBezPoruka` (petlja 0 puta) |
| P7 | ...-11-12-13-11-15-16 | `IstekaoToken_VracaPorukuOIsteklomLinku` |
| P8 | ...-11-12-14-11-15-16 | `SlabaLozinka_VracaOpisGreske` |

Ostali testovi su `DvijeGreske_VracaObjePorukeURedoslijedu` (2 prolaza petlje), `DesetGresaka_VracaDesetPoruka` (10 prolaza), `IspravanToken_UserManagerDobijaDekodiraniToken` i `IspravanZahtjev_KoristiEmailKorisnikaILozinkuIzForme` (data flow).

Svih 13 testova prolazi.

![White box testovi](dodatak_izvjestaju/hana/testovi_whitebox.png)

Tokom testiranja sam primijetila par stvari:

- Ako Identity vrati neuspjeh bez ijedne greške (put P6), korisnik dobije formu bez ikakve poruke. U praksi se to vjerovatno ne dešava, ali je slaba tačka koda.
- `Token` u ViewModelu ima `[Required]`, pa u pravoj aplikaciji prazan token zaustavi već provjera `ModelState`. Moja provjera praznog tokena je zato dodatna zaštita, ali se u unit testu normalno može doći do nje.
- Kad korisnik s tim emailom ne postoji, metoda ipak vodi na stranicu potvrde. To je namjerno, da napadač ne bi mogao saznati koji emailovi postoje u sistemu.

## 3. Code tuning

Jedini posao koji metoda radi sama, bez baze i Identity-ja, je dekodiranje tokena. Kod neispravnog tokena se još i baca i hvata izuzetak, što je sporo. Zato sam sve tri tehnike primijenila na dekodiranje. Svaka verzija je napravljena od prethodne. Na sve verzije sam dodala `[NonAction]`, da ih ASP.NET ne bi napravio kao nove rute (`/Account/ResetPassword2`...).

**Tehnika 1 (`ResetPassword2`): izbjegavanje izuzetaka.** `WebEncoders.Base64UrlDecode` za neispravan token baca `FormatException`, a bacanje izuzetka je skupo (pravi se objekat izuzetka, stack trace...). Dekodiranje sam napisala ručno po istim pravilima (`-` u `+`, `_` u `/`, dopuna sa `=`) i koristila `Convert.TryFromBase64Chars`, koji samo vrati `false` umjesto da baci izuzetak. Token čija dužina pri dijeljenju sa 4 daje ostatak 1 odbija se odmah, jer takav ne može nastati Base64 kodiranjem.

```csharp
if (!Convert.TryFromBase64Chars(znakovi, bajtovi, out int upisano))
{
    ModelState.AddModelError("", "Invalid or corrupted reset link.");
    return View(model);
}
```

**Tehnika 2 (`ResetPassword3`): ponovna upotreba memorije (ArrayPool).** Verzija 2 svaki put pravi novi `char[]` i `byte[]`, koje kasnije čisti garbage collector. U verziji 3 nizove uzimam iz `ArrayPool<T>.Shared` i vraćam ih nakon upotrebe, pa se isti nizovi koriste ponovo. Kod vraćanja koristim `clearArray: true`, jer je token osjetljiv podatak i ne bi trebao ostati u memoriji.

**Tehnika 3 (`ResetPassword4`): bibliotečke operacije umjesto ručnih petlji.** U verziji 3 petlja prolazi kroz token znak po znak i za svaki znak radi dva poređenja. U verziji 4 sam to zamijenila sa `CopyTo`, `Replace` i `Fill` nad `Span<char>`, koji koriste SIMD instrukcije i obrađuju više znakova odjednom.

```csharp
token.AsSpan().CopyTo(znakovi);
znakovi.AsSpan(0, token.Length).Replace('-', '+');
znakovi.AsSpan(0, token.Length).Replace('_', '/');
znakovi.AsSpan(token.Length, duzina - token.Length).Fill('=');
```

Probala sam i spajanje dvije petlje u jednu (loop jamming), tako da se provjera razmaka radi u istoj petlji kao dekodiranje. Ta verzija je ispala sporija, jer `IsNullOrWhiteSpace` stane već na prvom znaku koji nije razmak, a spojena petlja provjerava svaki znak. Zato je nisam zadržala.

Da bih bila sigurna da tuning nije promijenio ponašanje, napravila sam regresijske testove (`ResetPasswordVerzijeTests`). Za 21 slučaj (sve putanje iz white box testova i dodatni slučajevi kao što su token sa razmakom u sredini, token sa `=`, token od 4000 znakova i null token) svaka verzija se izvrši i rezultat se uporedi s originalnom metodom. Verzije se pronalaze automatski preko refleksije, pa se nova verzija sama doda u testove. Svih 84 testa (21 × 4 verzije) prolazi.

![Regresijski testovi](dodatak_izvjestaju/hana/verzije_testovi.png)

Vrijeme i memoriju sam mjerila testom `ResetPasswordBenchmarkTests`, u Release konfiguraciji, jer Debug isključuje optimizacije. Svaka verzija se prvo pozove 2000 puta za zagrijavanje, a onda se mjeri 15 krugova po 20 000 poziva i uzima medijana (manje je osjetljiva na slučajne skokove nego prosjek). Mjerila sam tri scenarija: uspješan reset, neispravan token i reset koji vrati 10 grešaka.

![Benchmark nakon code tuninga](dodatak_izvjestaju/hana/benchmark_testovi.png)

| Verzija | Uspjeh (µs / B) | Neispravan token (µs / B) | 10 grešaka (µs / B) |
|---|---|---|---|
| ResetPassword | 1.75 / 1880 | 11.69 / 1608 | 2.30 / 2240 |
| ResetPassword2 | 1.20 / 1880 | 0.87 / 1288 | 1.89 / 2240 |
| ResetPassword3 | 1.10 / 864 | 0.76 / 272 | 1.74 / 1224 |
| ResetPassword4 | 0.86 / 864 | 0.53 / 272 | 1.58 / 1224 |

Najveća razlika je kod neispravnog tokena, gdje je verzija 2 oko 13 puta brža od originala, samo zato što više nema izuzetka. ArrayPool u verziji 3 je smanjio memoriju sa 1880 na 864 B po pozivu (oko 54% manje). Verzija 4 je dodatno ubrzala sve scenarije. Na kraju je uspješan poziv oko 2 puta brži, a neispravan token oko 22 puta brži nego u originalu.

Treba napomenuti da je u mjerenju `UserManager` zamijenjen fake klasom, pa se mjeri samo kod same metode. U pravoj aplikaciji `FindByEmailAsync` i `ResetPasswordAsync` idu u bazu i traju puno duže, pa ovo ubrzanje u cijelom zahtjevu ne bi bilo toliko vidljivo.

**McCabe i indeks održavanja prije i poslije tuninga:**

![Code Metrics verzija](dodatak_izvjestaju/hana/code_metrics_verzije.png)

| Verzija | MI | CC | Class Coupling | Lines of Source | Lines of Executable |
|---|---|---|---|---|---|
| ResetPassword | 53 | 7 | 15 | 47 | 18 |
| ResetPassword2 | 44 | 14 | 16 | 66 | 30 |
| ResetPassword3 | 43 | 15 | 18 | 70 | 33 |
| ResetPassword4 | 44 | 11 | 18 | 63 | 31 |

Tuning je metodu ubrzao, ali su sve metrike postale lošije. Dekodiranje je prije bilo jedan poziv `WebEncoders.Base64UrlDecode`, a sada je napisano u samoj metodi, sa petljama i dodatnim provjerama. Zato je CC porastao sa 7 na 14, odnosno 15. U verziji 3 je dodan još jedan uslovni izraz i nove klase (`ArrayPool`), pa je porastao i coupling. Verzija 4 je uklonila petlje i `if` iskaze u njima, pa je CC pao na 11, ali je i dalje veći nego na početku. Maintainability Index je pao sa 53 na 43-44. To je očekivano, jer je brži kod obično duži i teži za čitanje, i zato je sljedeći korak refaktoring.

## 4. Refaktoring

Refaktoring sam radila na najbržoj verziji (`ResetPassword4`), a rezultat je `ResetPassword5`. Za svaku promjenu sam navela kojoj stavki iz checkliste za refaktoring pripada.

| # | Promjena | Stavka iz checkliste |
|---|---|---|
| R1 | Poruke, `"InvalidToken"` i naziv akcije postali su konstante (za akciju `nameof(ResetPasswordConfirmation)`) | Ponavljanje koda, "magični" literali → zamjena literala imenovanom konstantom |
| R2 | Cijelo dekodiranje tokena izdvojeno je u metodu `TryDekodirajToken` | Metoda je predugačka i radi više stvari → izdvajanje metode (Extract Method) |
| R3 | Tri ista bloka (`AddModelError` + `return View`) spojena su u jedan | Ponavljanje koda → spajanje dupliranih dijelova u uslovima |
| R4 | `if/else` iz petlje izdvojen je u metodu `PorukaZaGresku` | Složena logika u tijelu petlje → složen izraz premješten u funkciju s jasnim imenom |
| R5 | `ostatak == 0 ? ... : ...` zamijenjeno sa `token.Length + (4 - ostatak) % 4` | Nepotrebno složen uslov → pojednostavljenje uslovnog izraza |

Ovako izgleda metoda nakon refaktoringa:

```csharp
[NonAction]
public async Task<IActionResult> ResetPassword5(ResetPasswordViewModel model)
{
    if (!ModelState.IsValid)
        return View(model);

    var user = await _userManager.FindByEmailAsync(model.Email);
    if (user == null)
        return RedirectToAction(AkcijaPotvrdaReseta);

    if (!TryDekodirajToken(model.Token, out string decodedToken))
    {
        ModelState.AddModelError("", PorukaNeispravanLink);
        return View(model);
    }

    var result = await _userManager.ResetPasswordAsync(user, decodedToken, model.Password);
    if (result.Succeeded)
        return RedirectToAction(AkcijaPotvrdaReseta);

    foreach (var error in result.Errors)
        ModelState.AddModelError("", PorukaZaGresku(error));

    return View(model);
}
```

![Code Metrics nakon refaktoringa](dodatak_izvjestaju/hana/code_metrics_refaktoring.png)

| Metoda | MI | CC | Class Coupling | Lines of Source | Lines of Executable |
|---|---|---|---|---|---|
| ResetPassword (original) | 53 | 7 | 15 | 47 | 18 |
| ResetPassword4 (prije refaktoringa) | 44 | 11 | 18 | 63 | 31 |
| ResetPassword5 | 59 | 6 | 12 | 27 | 11 |
| TryDekodirajToken | 54 | 4 | 6 | 30 | 16 |
| PorukaZaGresku | 90 | 2 | 1 | 5 | 1 |

Najviše je pomogla promjena R2. Kad je dekodiranje izašlo iz metode, CC je pao sa 11 na 6, broj linija sa 63 na 27, a coupling sa 18 na 12, jer su `ArrayPool`, `Convert` i `Encoding` prešli u pomoćnu metodu. R3 i R4 su uklonili ponavljanje i odluku iz petlje, a R1 je smanjio broj različitih literala, što pomaže indeksu održavanja. `ResetPassword5` je na kraju bolji od originala po svim metrikama: MI 59 umjesto 53, CC 6 umjesto 7, coupling 12 umjesto 15 i skoro upola manje linija.

Ukupna kompleksnost nije nestala, nego je podijeljena na tri metode (6 + 4 + 2). Ali svaka metoda je sada kratka i radi jednu stvar, pa se lakše čita i testira. Indeks održavanja kažnjava dugačke metode s puno odluka, a ne broj metoda, i zato je porastao.

Regresijski testovi prolaze i za `ResetPassword5` (105 testova, 21 × 5 verzija), što znači da refaktoring nije promijenio ponašanje.

![Regresijski testovi nakon refaktoringa](dodatak_izvjestaju/hana/verzije_testovi_refaktoring.png)

I brzina je ostala ista kao kod verzije 4:

![Benchmark nakon refaktoringa](dodatak_izvjestaju/hana/benchmark_testovi_refaktoring.png)

| Verzija | Uspjeh (µs / B) | Neispravan token (µs / B) | 10 grešaka (µs / B) |
|---|---|---|---|
| ResetPassword | 1.51 / 1880 | 8.13 / 1608 | 1.82 / 2240 |
| ResetPassword4 | 0.69 / 864 | 0.44 / 272 | 1.13 / 1224 |
| ResetPassword5 | 0.69 / 864 | 0.51 / 272 | 1.16 / 1224 |

Razlika između verzija 4 i 5 je nekoliko stotinki mikrosekunde, što je cijena poziva pomoćne metode i u granicama šuma mjerenja.

## Zaključak

Metodu `ResetPassword` sam proširila sa dva `if` iskaza da bi imala CC 7. Ručno izračunat McCabe je 8, jer sam `try/catch` računala kao odluku, a Code Metrics to ne radi. Sa 13 white box testova pokrila sam svih 8 osnovnih putanja, sve grane, petlju i data flow, a MC/DC nije bio primjenjiv. Code tuningom sa tri tehnike metoda je postala oko 2 puta brža za uspješan reset i oko 22 puta brža za neispravan token, uz upola manje memorije, ali su metrike postale lošije (CC do 15, MI do 43). Refaktoringom sam metrike popravila tako da su bolje nego na početku (CC 6, MI 59), bez gubitka brzine, a regresijski testovi potvrđuju da se ponašanje nije promijenilo.
