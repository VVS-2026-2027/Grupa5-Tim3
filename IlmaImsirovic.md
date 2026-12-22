# Izvještaj – Projektni zadatak II (Verifikacija i validacija softvera)

* **Ime i prezime studenta:** Ilma Imširović
* **Broj indeksa:** 19943
* **Tim / Grupa:** Grupa5-Tim3
* **Analizirana metoda:** `NPSScraper.GetPlayUrls()` (`gosarajevovol3/Services/Scrapers/NPSScraper.cs`)

---

## 0. Proširenje metode

Proširenje nije bilo potrebno: ručno izračunata i alatom izmjerena ciklomatska kompleksnost metode je **V(G) = 7**, što zadovoljava minimum. Metoda sadrži `if` iskaze, `foreach` petlju, složeni uslov sa dva `&&` operatora i algoritam preračunavanja adresa (relativna adresa → apsolutna adresa i uklanjanje duplikata).

```csharp
public async Task<List<string>> GetPlayUrls()
{
    List<string> playUrls = new List<string>();                                     // 1
    try
    {
        string htmlContent = await _httpClient.GetStringAsync(BaseUrl);             // 2
        var doc = new HtmlDocument();                                                // 2
        doc.LoadHtml(htmlContent);                                                   // 2
        var linkNodes = doc.DocumentNode.SelectNodes("//a[contains(@href, '/repertoar/')]"); // 2
        if (linkNodes != null)                                                       // 3
        {
            foreach (HtmlNode node in linkNodes)                                     // 4
            {
                string href = node.GetAttributeValue("href", string.Empty).Trim();  // 5
                if (href.StartsWith("/")) href = "https://nps.ba" + href;           // 6, 7

                if (href != "https://nps.ba/repertoar" &&                           // 8  (c1)
                    href != "https://nps.ba/repertoar/" &&                          // 9  (c2)
                    !playUrls.Contains(href))                                       // 10 (c3)
                {
                    playUrls.Add(href);                                             // 11
                }
            }
        }
    }
    catch                                                                            // 12
    {
    }

    return playUrls;                                                                 // 13
}
```

## 1. McCabe metrika i kontrolni graf

**Početni Git commit hash (baseline):** `2e6eba6`

### 1.1. Poređenje ručnog proračuna i IDE alata

| Metrika | Ručni proračun | Rezultat IDE alata (Code Metrics) | Napomena / Razlika |
| :--- | :---: | :---: | :--- |
| **Ciklomatska kompleksnost ($V(G)$)** | `7` | `7` | Identično. Ručno: V(G) = E − N + 2 = 17 − 12 + 2 = 7; P + 1 = 6 + 1 = 7 (if, foreach, if, if, &&, &&). `catch` blok se ne broji ni ručno (pravila iz predavanja 7: if, while, for, and, or, case) ni u alatu; da se izuzetak računa kao grana, V(G) bi bio 8. |
| **Broj linija koda (LOC)** | - | `30` (izvršnih: `13`) | - |
| **Indeks održavanja (MI)** | - | `57` | - |
| **Dubina nasljeđivanja / Coupling** | - | `1` / `6` | DIT se odnosi na klasu `NPSScraper`; coupling metode: Task, HttpClient, HtmlDocument, HtmlNode, HtmlNodeCollection, List. |

### 1.2. Kontrolni graf i IDE Code Metrics
* **Rukom nacrtan kontrolni graf (CFG):**

  ![Kontrolni graf](dodatak_izvjestaju/ilma/kontrolni_graf.jpeg)

* **Screenshot IDE Code Metrics alata:**

  ![Code Metrics - baseline](dodatak_izvjestaju/ilma/code_metrics_baseline.png)

* **Raspisane putanje u kontrolom grafu:**

  Čvorovi: 1 – inicijalizacija liste, 2 – učitavanje i parsiranje stranice, 3 – `linkNodes != null`, 4 – `foreach`, 5 – čitanje i `Trim()` adrese, 6 – `StartsWith("/")`, 7 – dopuna domene, 8/9/10 – uslovi c1/c2/c3, 11 – `Add`, 12 – `catch`, 13 – `return`. Graf ima 17 grana i 12 čvorova (bez `catch` čvora 12 i isprekidanih grana izuzetka).

  Zbog petlje ukupan broj putanja nije ograničen (zavisi od broja linkova na stranici), pa su raspisane putanje **baznog skupa od V(G) = 7 nezavisnih puteva** (svaki uvodi barem jednu novu granu), uz put izuzetka:

  | Put | Putanja (čvorovi) | Nova grana / opis |
  | :--- | :--- | :--- |
  | P1 | 1-2-3-13 | 3→13: nema linkova na predstave (`SelectNodes` vraća `null`) |
  | P2 | 1-2-3-4-5-6-7-8-9-10-11-4-13 | osnovni put: relativni link, svi uslovi tačni |
  | P3 | 1-2-3-4-5-6-8-9-10-11-4-13 | 6→8: apsolutni link |
  | P4 | 1-2-3-4-5-6-7-8-4-13 | 8→4: c1 = F (moguće samo kada `<a>` ima dva `href` atributa) |
  | P5 | 1-2-3-4-5-6-7-8-9-4-13 | 9→4: c2 = F, link na sam repertoar |
  | P6 | 1-2-3-4-5-6-7-8-9-10-11-4-5-6-7-8-9-10-4-13 | 10→4: c3 = F, duplikat |
  | P7 | 1-2-3-4-5-6-7-8-9-10-11-4-5-6-8-9-10-11-4-13 | dvije iteracije sa različitim ishodom čvora 6 (linearno nezavisan od P1–P6) |
  | P-izuzetak | 1-2-12-13 | greška servera, izuzetak se hvata u `catch` |

### 1.3. Diskusija kvaliteta koda
 **Kratka analiza (maksimalno 3 rečenice):** V(G) = 7 je ispod preporučene granice 10, pa je metoda umjereno složena i za puni obuhvat grana dovoljno je 7 baznih puteva, ali je MI = 57 prema kategorijama iz predavanja 7 (< 65) u zoni „teško za održavanje”, jer metoda u 30 linija miješa mrežni poziv, parsiranje HTML-a, normalizaciju adresa i uklanjanje duplikata. Testabilnost je dobra jer konstruktor prima `HttpClient`, pa se stranica podmeće zamjenskim handlerom bez interneta, ali se uslov c1 može postići samo nevalidnim HTML-om sa dva `href` atributa. Coupling od 6 tipova i prazan `catch` koji guta sve greške dodatno otežavaju održavanje i dijagnostiku.

---

## 2. White-box testiranje

 **Git commit hash sa implementiranim testovima:** `91bacc3`

 Testovi: `gosarajevovol3.Tests/Projekat2/Ilma/GetPlayUrlsWhiteBoxTests.cs` (15 white-box testova) i `gosarajevovol3.Tests/Projekat2/Ilma/GetPlayUrlsVerzijeTests.cs` (regresija za sve verzije iz faza 3 i 4). Iznad svakog testa u komentaru su navedeni tehnika, slučaj i putanja kroz CFG.

### 2.1. Primijenjene tehnike i pokrivenost (Code Coverage)

| Tehnika testiranja | Primjenjiva? (Da/Ne) | Obrazloženje (ako nije primjenjiva) |Naziv unit test metoda u kodu |
| :--- | :---: | :--- | :---: |
| **Statement coverage** | `Da` | `/` (minimalno 2 testa: svi iskazi u `try` bloku + `catch` blok) | `GetPlayUrls_JedanRelativniLink_VracaPunuAdresu`, `GetPlayUrls_ServerVracaGresku_VracaPraznuListu` |
| **Branch (Decision) coverage** | `Da` | `/` (svaka od 4 odluke i T i F: čvor 3, petlja 4, čvor 6, složena odluka 8–10) | `GetPlayUrls_StranicaBezLinkovaNaPredstave_VracaPraznuListu`, `GetPlayUrls_JedanRelativniLink_VracaPunuAdresu`, `GetPlayUrls_JedanApsolutniLink_VracaIstuAdresu`, `GetPlayUrls_RelativniLinkNaSamRepertoar_NijeUListi` |
| **Condition coverage** | `Da` | Primijenjeno na c1 && c2 && c3. c1 = F nije moguć sa jednim `href` atributom (XPath bira samo adrese sa `/repertoar/`), nego samo kada element ima dva `href` atributa: XPath gleda prvi, a `GetAttributeValue` vraća zadnji. | `GetPlayUrls_JedanRelativniLink_VracaPunuAdresu` (T,T,T), `GetPlayUrls_DvaHrefAtributaZadnjiJeRepertoarBezKoseCrte_NijeUListi` (c1 = F), `GetPlayUrls_RelativniLinkNaSamRepertoar_NijeUListi` (c2 = F), `GetPlayUrls_DupliRelativniLink_DodajeSeSamoJednom` (c3 = F), `GetPlayUrls_LinkBezZavrsneKoseCrte_XPathGaNeOdabire` (pokušaj c1 = F sa jednim atributom) |
| **MCDC coverage** | `Da` | Primijenjeno, N + 1 = 4 testa; zbog short-circuit `&&` korišten je „masking” MCDC: (T,T,T)→T naspram (F,–,–), (T,F,–) i (T,T,F)→F, svaki par mijenja samo jedan uslov i ishod odluke. | `GetPlayUrls_JedanRelativniLink_VracaPunuAdresu`, `GetPlayUrls_DvaHrefAtributaZadnjiJeRepertoarBezKoseCrte_NijeUListi`, `GetPlayUrls_RelativniLinkNaSamRepertoar_NijeUListi`, `GetPlayUrls_DupliRelativniLink_DodajeSeSamoJednom` |
| **Loop coverage** | `Da` | Jednostavna petlja: 0, 1, 2, m = 5 i 600 prolaza. 0 prolaza se postiže preko `SelectNodes` = `null` (HtmlAgilityPack ne vraća praznu kolekciju). n, n−1, n+1 nisu primjenjivi jer broj linkova nema gornju granicu. | `GetPlayUrls_StranicaBezLinkovaNaPredstave_VracaPraznuListu`, `GetPlayUrls_JedanRelativniLink_VracaPunuAdresu`, `GetPlayUrls_RelativniIApsolutniLink_VracaObaURedoslijedu`, `GetPlayUrls_PetRazlicitihPredstava_VracaPetAdresa`, `GetPlayUrls_600LinkovaNa200Predstava_Vraca200Adresa` |
| **Data flow coverage** | `Da` | Primijenjeno na varijablu `href` (definicije d5 i d7, upotrebe u6–u11), vidi tabelu ispod. | `GetPlayUrls_JedanRelativniLink_VracaPunuAdresu`, `GetPlayUrls_JedanApsolutniLink_VracaIstuAdresu`, `GetPlayUrls_ApsolutniLinkNaSamRepertoar_NijeUListi`, `GetPlayUrls_DupliApsolutniLink_DodajeSeSamoJednom`, `GetPlayUrls_RelativniLinkSaRazmacima_VracaOcisenuPunuAdresu`, `GetPlayUrls_RelativniPaApsolutniZapisIstePredstave_VracaJednuAdresu` |
| **Path coverage** | `Ne` (potpuna) | Beskonačan broj puteva zbog petlje (broj iteracija = broj linkova). Umjesto toga pokriven je bazni skup od 7 nezavisnih puteva (P1–P7) i put izuzetka. | `GetPlayUrls_StranicaBezLinkovaNaPredstave_VracaPraznuListu` (P1), `GetPlayUrls_JedanRelativniLink_VracaPunuAdresu` (P2), `GetPlayUrls_JedanApsolutniLink_VracaIstuAdresu` (P3), `GetPlayUrls_DvaHrefAtributaZadnjiJeRepertoarBezKoseCrte_NijeUListi` (P4), `GetPlayUrls_RelativniLinkNaSamRepertoar_NijeUListi` (P5), `GetPlayUrls_DupliRelativniLink_DodajeSeSamoJednom` (P6), `GetPlayUrls_RelativniIApsolutniLink_VracaObaURedoslijedu` (P7) |

**Data flow – DU parovi za varijablu `href`** (d = definicija, u = upotreba, broj = čvor CFG-a):

| DU par | Test |
| :--- | :--- |
| (d5, u6), (d5, u7) → (d7, u8, u9, u10, u11) | `GetPlayUrls_JedanRelativniLink_VracaPunuAdresu` |
| (d5, u8, u9, u10, u11) bez d7 | `GetPlayUrls_JedanApsolutniLink_VracaIstuAdresu` |
| (d5, u9) – put se prekida na c2 | `GetPlayUrls_ApsolutniLinkNaSamRepertoar_NijeUListi` |
| (d7, u9) – put se prekida na c2 | `GetPlayUrls_RelativniLinkNaSamRepertoar_NijeUListi` |
| (d5, u10) – put se prekida na c3 | `GetPlayUrls_DupliApsolutniLink_DodajeSeSamoJednom` |
| (d7, u10) – put se prekida na c3 | `GetPlayUrls_DupliRelativniLink_DodajeSeSamoJednom` |
| d5 (`Trim`) mijenja vrijednost prije u6 | `GetPlayUrls_RelativniLinkSaRazmacima_VracaOcisenuPunuAdresu` |
| d7 i d5 daju istu vrijednost, (d5, u10) = F | `GetPlayUrls_RelativniPaApsolutniZapisIstePredstave_VracaJednuAdresu` |

### 2.2. Dizajnirani testni slučajevi (Pregled)

| ID testa | Naziv unit test metode u kodu | Ulazni parametri | Očekivani izlaz / ponašanje | Koju granu / putanju pokriva (čvorovi sa CFG-a) |
| :--- | :--- | :--- | :--- | :--- |
| **TC-01** | `GetPlayUrls_StranicaBezLinkovaNaPredstave_VracaPraznuListu` | `<a href='/o-nama'>` | prazna lista | P1: `1 -> 2 -> 3 -> 13` |
| **TC-02** | `GetPlayUrls_JedanRelativniLink_VracaPunuAdresu` | `/repertoar/hasanaginica` | `[https://nps.ba/repertoar/hasanaginica]` | P2: `1 -> 2 -> 3 -> 4 -> 5 -> 6 -> 7 -> 8 -> 9 -> 10 -> 11 -> 4 -> 13` |
| **TC-03** | `GetPlayUrls_JedanApsolutniLink_VracaIstuAdresu` | `https://nps.ba/repertoar/ero` | `[https://nps.ba/repertoar/ero]` | P3: `1 -> 2 -> 3 -> 4 -> 5 -> 6 -> 8 -> 9 -> 10 -> 11 -> 4 -> 13` |
| **TC-04** | `GetPlayUrls_DvaHrefAtributaZadnjiJeRepertoarBezKoseCrte_NijeUListi` | `<a href='/repertoar/hasanaginica' href='/repertoar'>` | prazna lista | P4: `1 -> 2 -> 3 -> 4 -> 5 -> 6 -> 7 -> 8 -> 4 -> 13` |
| **TC-05** | `GetPlayUrls_RelativniLinkNaSamRepertoar_NijeUListi` | `/repertoar/` | prazna lista | P5: `1 -> 2 -> 3 -> 4 -> 5 -> 6 -> 7 -> 8 -> 9 -> 4 -> 13` |
| **TC-06** | `GetPlayUrls_DupliRelativniLink_DodajeSeSamoJednom` | `/repertoar/hasanaginica` × 2 | jedna adresa | P6: `1 -> 2 -> 3 -> 4 -> 5 -> 6 -> 7 -> 8 -> 9 -> 10 -> 11 -> 4 -> 5 -> 6 -> 7 -> 8 -> 9 -> 10 -> 4 -> 13` |
| **TC-07** | `GetPlayUrls_RelativniIApsolutniLink_VracaObaURedoslijedu` | `/repertoar/hasanaginica`, `https://nps.ba/repertoar/ero` | obje adrese, redoslijed iz HTML-a | P7: `1 -> 2 -> 3 -> 4 -> 5 -> 6 -> 7 -> 8 -> 9 -> 10 -> 11 -> 4 -> 5 -> 6 -> 8 -> 9 -> 10 -> 11 -> 4 -> 13` |
| **TC-08** | `GetPlayUrls_ServerVracaGresku_VracaPraznuListu` | HTTP 500 | prazna lista, izuzetak uhvaćen | `1 -> 2 -> 12 -> 13` |
| **TC-09** | `GetPlayUrls_LinkBezZavrsneKoseCrte_XPathGaNeOdabire` | `https://nps.ba/repertoar` | prazna lista | `1 -> 2 -> 3 -> 13` (XPath ga ne odabire) |
| **TC-10** | `GetPlayUrls_PetRazlicitihPredstava_VracaPetAdresa` | 5 različitih relativnih linkova | 5 adresa | petlja 5 × `4 -> … -> 11 -> 4` |
| **TC-11** | `GetPlayUrls_600LinkovaNa200Predstava_Vraca200Adresa` | 200 predstava × 3 linka | 200 adresa | petlja 600 ×, 400 puta `10 -> 4` |
| **TC-12** | `GetPlayUrls_ApsolutniLinkNaSamRepertoar_NijeUListi` | `https://nps.ba/repertoar/` | prazna lista | `1 -> 2 -> 3 -> 4 -> 5 -> 6 -> 8 -> 9 -> 4 -> 13` |
| **TC-13** | `GetPlayUrls_DupliApsolutniLink_DodajeSeSamoJednom` | `https://nps.ba/repertoar/ero` × 2 | jedna adresa | `1 -> 2 -> 3 -> 4 -> 5 -> 6 -> 8 -> 9 -> 10 -> 11 -> 4 -> 5 -> 6 -> 8 -> 9 -> 10 -> 4 -> 13` |
| **TC-14** | `GetPlayUrls_RelativniLinkSaRazmacima_VracaOcisenuPunuAdresu` | `"  /repertoar/ero  "` | `[https://nps.ba/repertoar/ero]` | P2 (d5 mijenja vrijednost) |
| **TC-15** | `GetPlayUrls_RelativniPaApsolutniZapisIstePredstave_VracaJednuAdresu` | `/repertoar/ero`, `https://nps.ba/repertoar/ero` | jedna adresa | `1 -> 2 -> 3 -> 4 -> 5 -> 6 -> 7 -> 8 -> 9 -> 10 -> 11 -> 4 -> 5 -> 6 -> 8 -> 9 -> 10 -> 4 -> 13` |
| **TC-16** | `GetPlayUrlsVerzija_IstiHtml_IstiRezultatKaoOriginal` | 15 HTML slučajeva × 4 verzije (DynamicData) | isti rezultat kao `GetPlayUrls` | regresija za faze 3 i 4 |
| **TC-17** | `GetPlayUrlsVerzija_ServerVracaGresku_VracaPraznuListu` | HTTP 500 × 4 verzije | prazna lista | `catch` grana svih verzija |

### 2.3. Dokaz izvršavanja i pokrivenosti
 **Screenshot Test Runner-a i Code Coverage alata:**

  ![Test Explorer - 15 testova](dodatak_izvjestaju/ilma/testovi.png)

  ![Code Coverage - GetPlayUrls 100%](dodatak_izvjestaju/ilma/pokrivenost.png)

---

## 3. Code Tuning (Optimizacija performansi)

 **Alat korišten za mjerenje:** `Stopwatch` + `GC.GetTotalAllocatedBytes(precise: true)` u testu `GetPlayUrlsBenchmarkTests` (Release konfiguracija): 200 poziva zagrijavanja, zatim 15 krugova × 500 poziva po verziji; verzije se mjere naizmjenično u svakom krugu i uzima se medijana. Ulaz: stranica repertoara od 55 KB sa 600 linkova na 200 predstava, preko zamjenskog HTTP handlera. Vrijednosti u tabeli su iz istog pokretanja ([`mjerenje_tuning3.png`](dodatak_izvjestaju/ilma/mjerenje_tuning3.png)); pojedinačna mjerenja po fazama: [`mjerenje_tuning1.png`](dodatak_izvjestaju/ilma/mjerenje_tuning1.png), [`mjerenje_tuning2.png`](dodatak_izvjestaju/ilma/mjerenje_tuning2.png); metrike po fazama: [`code_metrics_tuning1.png`](dodatak_izvjestaju/ilma/code_metrics_tuning1.png), [`code_metrics_tuning2.png`](dodatak_izvjestaju/ilma/code_metrics_tuning2.png), [`code_metrics_tuning3.png`](dodatak_izvjestaju/ilma/code_metrics_tuning3.png).

### 3.1. Pregled primijenjenih tehnika i rezultata mjerenja

| Faza / Tehnika tuninga | Git Commit Hash | Opis izmjene (1 rečenica) | Vrijeme izvršavanja ($\mu s$ / $ms$) | Alocirana memorija (B / KB) | McCabe ($V(G)$) | Indeks održavanja (MI) |
| :--- | :---: | :--- | :---: | :---: | :---: | :---: |
| **0. Baseline (prije tuninga)** | `2e6eba6` | Početno stanje metode | `1683.1 µs` | `2130.2 KB` | `7` | `57` |
| **1. Tuning petlje (minimiziranje posla u petlji)** | `cc0a228` | `GetPlayUrls2`: linearna pretraga `List.Contains` unutar petlje (O(n²)) zamijenjena pomoćnim indeksom `HashSet<string>` (O(n)). | `1477.4 µs` | `2145.9 KB` | `7` | `55` |
| **2. Tuning logičkih izraza (uklanjanje dupliranog testa)** | `bedabe3` | `GetPlayUrls3`: `!seenUrls.Contains(href)` + `seenUrls.Add(href)` spojeni u jedan `seenUrls.Add(href)` koji već vraća `false` za duplikat, uz jeftina poređenja na početku `&&` izraza. | `1486.8 µs` | `2145.9 KB` | `7` | `56` |
| **3. Code tuning specifičan za .NET** | `6765a75` | `GetPlayUrls4`: XPath upit zamijenjen ručnim obilaskom DOM-a sa `Stack<HtmlNode>` i `for` petljama po indeksu (bez alokacija enumeratora), a kulturno-osjetljivi `StartsWith("/")` ordinalnim `StartsWith('/')`. | `1493.6 µs` | `2087.9 KB` | `12` | `47` |

### 3.2. Diskusija (Performanse vs. Kvalitet koda)
 **Git commit hash sa implementiranim promjenama:** `6765a75`
 **Kratka analiza (maksimalno 4 rečenice):** Tuning petlje je jedini donio jasno ubrzanje (1683.1 → 1477.4 µs, −12.2%) uz 15.7 KB više memorije za `HashSet`, dok su razlike tuninga 2 (+0.6%) i tuninga 3 (+0.5%) u odnosu na prethodnu verziju manje od šuma mjerenja, jer se vrijeme originala između pokretanja kretalo od 1646.0 do 1716.9 µs. Tuning 3 je ipak smanjio alokacije za 58 KB po pozivu (2145.9 → 2087.9 KB) jer nema XPath navigatora i enumeratora, ali vrijeme nije palo jer većinu vremena troši parsiranje HTML-a (`LoadHtml`), koje nije mijenjano. Tehnike 1 i 2 ne mijenjaju broj odluka, pa V(G) ostaje 7, a MI se mijenja samo s brojem linija i operanada (55–57). Tehnika 3 podiže V(G) na 12 i spušta MI na 47, jer ručni obilazak stabla uvodi `while` petlju, dvije `for` petlje i dodatne uslove koje je ranije skrivao XPath izraz, pa je to primjer tuninga koji pogoršava kvalitet koda bez mjerljivog dobitka u brzini.

---

## 4. Refaktoring

 **Finalni Git commit hash (nakon refaktoringa):** `8741a49`

 Refaktorisana je tunirana metoda `GetPlayUrls4`; svih 64 regresijska testa (`GetPlayUrlsVerzijeTests`) prolaze bez izmjena, a mjerenje nakon refaktoringa je u [`mjerenje_refaktoring.png`](dodatak_izvjestaju/ilma/mjerenje_refaktoring.png).

### 4.1. Pregled refaktoring koraka po checklisti

| Redni br. | Naziv refaktoring tehnike | Stavka iz checkliste (Predavanje 8-1) | Kratki opis promjene u kodu |
| :---: | :--- | :--- | :--- |
| **1.** | `Replace a magic number with a named constant` | `Data Level Refactorings – Replace a magic number with a named constant` | `Uvedene konstante SiteRoot, RepertoireRootUrl, RepertoireRootUrlWithSlash, RepertoirePathMarker, AnchorTag i HrefAttribute umjesto string literala.` |
| **2.** | `Extract Method (odvajanje I/O od obrade)` | `Routine Level Refactorings – Extract a routine; razlog: A routine is too long` | `Učitavanje stranice izdvojeno u LoadDocumentAsync, a obrada dokumenta u ExtractPlayUrls (internal static, može se testirati bez HTTP-a).` |
| **3.** | `Extract Method (tijelo petlje)` | `Routine Level Refactorings – Extract a routine; razlog: A loop is too long or too deeply nested` | `Obilazak stabla izdvojen u AnchorsInDocumentOrder i PushChildrenInReverseOrder, a traženje prvog href atributa u FirstHrefValue.` |
| **4.** | `Move a complex boolean expression into a well-named boolean function` | `Statement Level Refactorings – Move a complex boolean expression into a well-named boolean function` | `Uslov c1 && c2 prebačen u IsRepertoireRoot(url), a filter firstHref != null && Contains(...) u LinksToRepertoire(anchor).` |
| **5.** | `Replace an expression with a routine` | `Data Level Refactorings – Replace an expression with a routine` | `Dopuna relativne adrese domenom izdvojena u ToAbsoluteUrl(href).` |
| **6.** | `Return as soon as you know the answer` | `Statement Level Refactorings – Return as soon as you know the answer instead of assigning a return value` | `FirstHrefValue odmah vraća vrijednost umjesto firstHref = ...; break;, a GetPlayUrls4 vraća rezultat direktno iz try i catch bloka.` |
| **7.** | `Rename a variable with a clearer name` | `Data Level Refactorings – Rename a variable with a clearer or more informative name; razlog: Comments are used to explain difficult code` | `node → anchor, href → url nakon normalizacije, doc → document/repertoire; dugi komentar tuninga zamijenjen opisnim imenima metoda.` |

### 4.2. Poređenje metrika (Poslije tuninga vs. Poslije refaktoringa)

| Metrika (Code Metrics) | Poslije Code Tuninga (Faza 3) | Poslije Refaktoringa (Faza 4) | Promjena ($\Delta$) |
| :--- | :---: | :---: | :---: |
| **Ciklomatska kompleksnost ($V(G)$)** | `12` | `1` | `-11` |
| **Broj linija koda (LOC)** | `59` | `16` | `-43` |
| **Indeks održavanja (MI)** | `47` | `76` | `+29` |

 Izdvojene pomoćne metode:

| Metoda | V(G) | MI | LOC |
| :--- | :---: | :---: | :---: |
| `LoadDocumentAsync` | 1 | 75 | 7 |
| `ExtractPlayUrls` | 5 | 64 | 18 |
| `AnchorsInDocumentOrder` | 3 | 69 | 12 |
| `PushChildrenInReverseOrder` | 2 | 76 | 8 |
| `LinksToRepertoire` | 2 | 81 | 6 |
| `FirstHrefValue` | 3 | 72 | 10 |
| `ToAbsoluteUrl` | 2 | 90 | 4 |
| `IsRepertoireRoot` | 2 | 91 | 4 |

 **Screenshot finalnog stanja Code Metrics alata:**

  ![Code Metrics - nakon refaktoringa](dodatak_izvjestaju/ilma/code_metrics_refaktoring.png)

### 4.3. Zaključak o refaktoringu
 **Kratka analiza (maksimalno 3 rečenice):** Refaktoring je `GetPlayUrls4` sveo na V(G) = 1, MI = 76 (zona „umjereno za održavanje”) i coupling sa 11 na 3, a nijedna izdvojena metoda nema V(G) veći od 5, pa se svaka čita i testira zasebno, dok obrada stranice (`ExtractPlayUrls`) više ne zavisi od HTTP-a. Zbir V(G) svih novih metoda (21) veći je od 12 jer svaka metoda donosi baznu jedinicu, ali je složenost raspoređena na kratke, imenovane cjeline umjesto jedne metode od 59 linija. Mjerenje nakon refaktoringa (1483.2 µs i 2088.0 KB, naspram 1646.0 µs i 2130.2 KB originala u istom pokretanju) i svih 64 regresijska testa potvrđuju da su ponašanje i dobitak od tuninga zadržani.