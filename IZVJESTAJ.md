# Izvještaj – Projektni zadatak III (Verifikacija i validacija softvera)

* **Tim / Grupa:** Grupa 5, Tim 3
* **Članovi tima:**

| Ime i prezime | Broj indeksa | GitHub korisničko ime |
| :--- | :---: | :--- |
| Amina Đuderija | 20040 | aduderija1 |
| Hana Helać | 19925 | hhelac2 |
| Amna Hrustić | 19866 | ahrustic6 |
| Ilma Imširović | 19943 | iimsirovic1 |
| Dževad Zejćirović | 20070 | dzejcirovi |

* **Testirana aplikacija:** Practice Software Testing – Toolshop (verzija s bugovima) – https://with-bugs.practicesoftwaretesting.com/#/
* **Testiny projekat:** https://app.testiny.io/p/1/

---

## 0. Opis aplikacije

**Kratki opis (maksimalno 4 rečenice):** Toolshop je demo web trgovina alatom, namijenjena vježbanju testiranja softvera. Posjetioci mogu pregledati, pretraživati, sortirati i filtrirati proizvode, dodavati ih u korpu, registrovati se i poslati poruku trgovini. Prijavljeni korisnici mogu i završiti narudžbu, čuvati favorite i pregledati svoj profil. Testirana je verzija koja namjerno sadrži bugove.

### 0.1. Testirane funkcionalnosti

Za svaku funkcionalnost kreiran je GitHub issue sa labelom `funkcionalnost`.

| Funkcionalnost | GitHub issue | Pokrivena testovima (Testiny ID) |
| :--- | :---: | :--- |
| 01 Navigacija | [#7](https://github.com/VVS-2026-2027/Grupa5-Tim3/issues/7) | TC-1, TC-2, TC-3 |
| 02 Pretraga proizvoda | [#8](https://github.com/VVS-2026-2027/Grupa5-Tim3/issues/8) | TC-4, TC-5, TC-6 |
| 03 Sortiranje i filtriranje | [#9](https://github.com/VVS-2026-2027/Grupa5-Tim3/issues/9) | TC-7, TC-8, TC-9 |
| 04 Detalji proizvoda | [#10](https://github.com/VVS-2026-2027/Grupa5-Tim3/issues/10) | TC-10, TC-11, TC-12, TC-13 |
| 05 Korpa | [#11](https://github.com/VVS-2026-2027/Grupa5-Tim3/issues/11) | TC-14, TC-15, TC-16, TC-17 |
| 06 Registracija | [#12](https://github.com/VVS-2026-2027/Grupa5-Tim3/issues/12) | TC-18, TC-19, TC-20 |
| 07 Prijava i odjava | [#13](https://github.com/VVS-2026-2027/Grupa5-Tim3/issues/13) | TC-21, TC-22, TC-23, TC-24 |
| 08 Zaboravljena lozinka | [#14](https://github.com/VVS-2026-2027/Grupa5-Tim3/issues/14) | TC-25 |
| 09 Kontakt forma | [#15](https://github.com/VVS-2026-2027/Grupa5-Tim3/issues/15) | TC-26, TC-27, TC-28 |
| 10 Checkout i plaćanje | [#16](https://github.com/VVS-2026-2027/Grupa5-Tim3/issues/16) | TC-29, TC-30 |
| 11 Favoriti | [#17](https://github.com/VVS-2026-2027/Grupa5-Tim3/issues/17) | TC-31, TC-32 |
| 12 Korisnički profil | [#18](https://github.com/VVS-2026-2027/Grupa5-Tim3/issues/18) | TC-33 |

---

## 1. Funkcionalno black-box testiranje (Testiny)

* **Link na test plan:** https://app.testiny.io/p/1/testplans/tp/1
* **Link na test run:** https://app.testiny.io/p/1/testruns/tr/1

### 1.1. Testni slučajevi

| Testiny ID | Naziv testnog slučaja | Tehnika black-box testiranja | Funkcionalnost (GitHub issue) | Rezultat izvršavanja | Prijavljeni bug |
| :---: | :--- | :--- | :---: | :---: | :---: |
| TC-1 | Link Home vodi na početnu stranicu | use case | [#7](https://github.com/VVS-2026-2027/Grupa5-Tim3/issues/7) | Failed | - |
| TC-2 | Kategorija Hand Tools prikazuje proizvode | use case | [#7](https://github.com/VVS-2026-2027/Grupa5-Tim3/issues/7) | Passed | - |
| TC-3 | Kategorija Chainsaws otvara stranicu kategorije | use case | [#7](https://github.com/VVS-2026-2027/Grupa5-Tim3/issues/7) | Failed | - |
| TC-4 | Pretraga po postojećem nazivu | EC klase | [#8](https://github.com/VVS-2026-2027/Grupa5-Tim3/issues/8) | Passed | - |
| TC-5 | Pretraga po nepostojećem nazivu | EC klase | [#8](https://github.com/VVS-2026-2027/Grupa5-Tim3/issues/8) | Passed | - |
| TC-6 | Minimalna dužina pojma za pretragu (2 i 3 znaka) | BVA | [#8](https://github.com/VVS-2026-2027/Grupa5-Tim3/issues/8) | Passed | - |
| TC-7 | Sortiranje po nazivu od A do Z | EC klase | [#9](https://github.com/VVS-2026-2027/Grupa5-Tim3/issues/9) | Failed | [#21](https://github.com/VVS-2026-2027/Grupa5-Tim3/issues/21) |
| TC-8 | Filtriranje po kategoriji Hammer | EC klase | [#9](https://github.com/VVS-2026-2027/Grupa5-Tim3/issues/9) | Passed | - |
| TC-9 | Filtriranje po maksimalnoj cijeni | BVA | [#9](https://github.com/VVS-2026-2027/Grupa5-Tim3/issues/9) | Failed | [#20](https://github.com/VVS-2026-2027/Grupa5-Tim3/issues/20) |
| TC-10 | Prikaz detalja proizvoda | use case | [#10](https://github.com/VVS-2026-2027/Grupa5-Tim3/issues/10) | Passed | - |
| TC-11 | Dugme plus povećava količinu | prelaz stanja | [#10](https://github.com/VVS-2026-2027/Grupa5-Tim3/issues/10) | Failed | - |
| TC-12 | Granične vrijednosti količine (0, 1, 99, 100) | BVA | [#10](https://github.com/VVS-2026-2027/Grupa5-Tim3/issues/10) | Passed | - |
| TC-13 | Proizvod kojeg nema na stanju ne može u korpu | EC klase | [#10](https://github.com/VVS-2026-2027/Grupa5-Tim3/issues/10) | Passed | - |
| TC-14 | Dodavanje proizvoda u korpu prikazuje poruku o uspjehu | use case | [#11](https://github.com/VVS-2026-2027/Grupa5-Tim3/issues/11) | Failed | - |
| TC-15 | Ukupan iznos stavke u korpi | EC klase | [#11](https://github.com/VVS-2026-2027/Grupa5-Tim3/issues/11) | Failed | [#22](https://github.com/VVS-2026-2027/Grupa5-Tim3/issues/22) |
| TC-16 | Promjena količine u korpi mijenja ukupan iznos | EC klase | [#11](https://github.com/VVS-2026-2027/Grupa5-Tim3/issues/11) | Passed | - |
| TC-17 | Uklanjanje proizvoda iz korpe | prelaz stanja | [#11](https://github.com/VVS-2026-2027/Grupa5-Tim3/issues/11) | Failed | [#19](https://github.com/VVS-2026-2027/Grupa5-Tim3/issues/19) |
| TC-18 | Registracija s ispravnim podacima | EC klase | [#12](https://github.com/VVS-2026-2027/Grupa5-Tim3/issues/12) | Passed | - |
| TC-19 | Registracija s praznim obaveznim poljima | EC klase | [#12](https://github.com/VVS-2026-2027/Grupa5-Tim3/issues/12) | Passed | - |
| TC-20 | Minimalna dužina lozinke (9 i 10 znakova) | BVA | [#12](https://github.com/VVS-2026-2027/Grupa5-Tim3/issues/12) | Failed | - |
| TC-21 | Prijava s ispravnim podacima | EC klase | [#13](https://github.com/VVS-2026-2027/Grupa5-Tim3/issues/13) | Passed | - |
| TC-22 | Prijava s neregistrovanim e-mailom | EC klase | [#13](https://github.com/VVS-2026-2027/Grupa5-Tim3/issues/13) | Passed | - |
| TC-23 | Prijava s praznim poljima | EC klase | [#13](https://github.com/VVS-2026-2027/Grupa5-Tim3/issues/13) | Failed | - |
| TC-24 | Odjava korisnika | prelaz stanja | [#13](https://github.com/VVS-2026-2027/Grupa5-Tim3/issues/13) | Passed | - |
| TC-25 | Zahtjev za novu lozinku bez e-maila | EC klase | [#14](https://github.com/VVS-2026-2027/Grupa5-Tim3/issues/14) | Failed | - |
| TC-26 | Slanje ispravne kontakt poruke | use case | [#15](https://github.com/VVS-2026-2027/Grupa5-Tim3/issues/15) | Passed | - |
| TC-27 | Slanje prazne kontakt forme | EC klase | [#15](https://github.com/VVS-2026-2027/Grupa5-Tim3/issues/15) | Passed | - |
| TC-28 | Minimalna dužina kontakt poruke (49 i 50 znakova) | BVA | [#15](https://github.com/VVS-2026-2027/Grupa5-Tim3/issues/15) | Passed | - |
| TC-29 | Gost na checkoutu mora unijeti podatke za prijavu | EC klase | [#16](https://github.com/VVS-2026-2027/Grupa5-Tim3/issues/16) | Passed | - |
| TC-30 | Uspješna narudžba prijavljenog korisnika | use case | [#16](https://github.com/VVS-2026-2027/Grupa5-Tim3/issues/16) | Failed | - |
| TC-31 | Gost ne može dodati proizvod u favorite | EC klase | [#17](https://github.com/VVS-2026-2027/Grupa5-Tim3/issues/17) | Passed | - |
| TC-32 | Prijavljeni korisnik dodaje proizvod u favorite | use case | [#17](https://github.com/VVS-2026-2027/Grupa5-Tim3/issues/17) | Failed | - |
| TC-33 | Profil prikazuje ispravno ime i prezime | use case | [#18](https://github.com/VVS-2026-2027/Grupa5-Tim3/issues/18) | Failed | - |

### 1.2. Primjena tehnika

| Tehnika | Funkcionalnost | Klase / granice / uslovi / stanja | Testiny ID |
| :--- | :--- | :--- | :---: |
| EC klase | Pretraga – pojam | validna: naziv koji postoji ("Hammer"); nevalidna: naziv koji ne postoji ("xyzxyz") | TC-4, TC-5 |
| EC klase | Sortiranje – izabrana opcija | klasa: naziv A–Z; ostale opcije sortiranja nisu pokrivene | TC-7 |
| EC klase | Filtriranje – kategorija | klase: proizvodi izabrane kategorije "Hammer" (prikazani) i proizvodi ostalih kategorija (nisu prikazani) | TC-8 |
| EC klase | Detalji proizvoda – stanje zaliha | nevalidna: proizvod kojeg nema na stanju; validna klasa (proizvod na stanju) pokrivena je testom TC-14 | TC-13 |
| EC klase | Korpa – količina i iznosi | validna: količina veća od 1; za količinu 2 iznos stavke $28.30, za količinu 5 ukupan iznos $70.75 | TC-15, TC-16 |
| EC klase | Registracija – obavezna polja | validna: sva polja ispravno popunjena; nevalidna: sva obavezna polja prazna | TC-18, TC-19 |
| EC klase | Prijava – e-mail i lozinka | validna: podaci postojećeg naloga; nevalidne: neregistrovan e-mail, prazna polja | TC-21, TC-22, TC-23 |
| EC klase | Zaboravljena lozinka – e-mail | nevalidna: prazno polje | TC-25 |
| EC klase | Kontakt forma – obavezna polja | nevalidna: sva obavezna polja prazna; validna klasa pokrivena je testom TC-26 | TC-27 |
| EC klase | Checkout – prijava gosta | nevalidna: prazni podaci za prijavu | TC-29 |
| EC klase | Favoriti – vrsta korisnika | nevalidna: neprijavljen korisnik; validna klasa (prijavljen korisnik) pokrivena je testom TC-32 | TC-31 |
| BVA | Pretraga – dužina pojma | donja granica 3 znaka: 2 (nevalidno), 3 (validno) | TC-6 |
| BVA | Filtriranje – maksimalna cijena | gornja granica raspona $10: cijene do $10 se prikazuju, cijene iznad $10 ne | TC-9 |
| BVA | Detalji proizvoda – količina | dozvoljeno 1–99: 0 (nevalidno), 1 (validno), 99 (validno), 100 (nevalidno) | TC-12 |
| BVA | Registracija – dužina lozinke | donja granica 10 znakova, prema poruci aplikacije: 9 (nevalidno), 10 (validno) | TC-20 |
| BVA | Kontakt forma – dužina poruke | donja granica 50 znakova: 49 (nevalidno), 50 (validno) | TC-28 |
| prelaz stanja | Detalji proizvoda – količina | količina 1 → klik na "+" → količina 2 | TC-11 |
| prelaz stanja | Korpa – uklanjanje | korpa s proizvodom → klik na dugme za brisanje → korpa bez proizvoda | TC-17 |
| prelaz stanja | Odjava | prijavljen → klik na "Sign out" → odjavljen | TC-24 |
| use case | Navigacija | korisnik iz menija otvara početnu stranicu, kategoriju Hand Tools i kategoriju Chainsaws | TC-1, TC-2, TC-3 |
| use case | Detalji proizvoda | korisnik s početne stranice otvara detalje proizvoda | TC-10 |
| use case | Korpa – dodavanje | korisnik dodaje proizvod u korpu i dobija poruku o uspjehu | TC-14 |
| use case | Kontakt forma | posjetilac šalje ispravno popunjenu poruku | TC-26 |
| use case | Checkout i plaćanje | prijavljeni korisnik prolazi korpu, prijavu, adresu i plaćanje do potvrde narudžbe | TC-30 |
| use case | Favoriti | prijavljeni korisnik dodaje proizvod i pronalazi ga na listi favorita | TC-32 |
| use case | Korisnički profil | prijavljeni korisnik otvara profil i provjerava ime i prezime | TC-33 |

### 1.3. Prijavljeni bugovi

Bugovi su prijavljeni iz neuspjelih rezultata test runa u Testinyju kao GitHub issue-i sa labelom `bug`.

| GitHub issue | Naslov | Ozbiljnost | Testiny ID |
| :---: | :--- | :---: | :---: |
| [#19](https://github.com/VVS-2026-2027/Grupa5-Tim3/issues/19) | Proizvod se ne može ukloniti iz korpe | Visoka | TC-17 |
| [#20](https://github.com/VVS-2026-2027/Grupa5-Tim3/issues/20) | Filter cijene prikazuje proizvode skuplje od maksimalne cijene | Visoka | TC-9 |
| [#21](https://github.com/VVS-2026-2027/Grupa5-Tim3/issues/21) | Sortiranje "Name (A - Z)" prikazuje proizvode od Z do A | Srednja | TC-7 |
| [#22](https://github.com/VVS-2026-2027/Grupa5-Tim3/issues/22) | Iznos stavke u korpi prikazuje $00.00 | Visoka | TC-15 |

### 1.4. Dokaz izvršavanja
**Screenshot pregleda test runa u Testinyju:**

![Pregled završenog test runa u Testinyju](dodatak_izvjestaju/testiny-test-run.png)

---

## 2. Automatizacija testova

### 2.1. Selenium IDE

* **Putanja do .side fajla:** `/selenium-ide/projekat3.side`
 
| Testiny ID | Naziv testa u Selenium IDE | Rezultat izvršavanja |
| :---: | :--- | :---: |
| TC-1 | TC-1 Link Home vodi na početnu stranicu | Failed |
| TC-2 | TC-2 Kategorija Hand Tools prikazuje proizvode | Passed |
| TC-3 | TC-3 Kategorija Chainsaws otvara stranicu kategorije | Failed |
| TC-4 | TC-4 Pretraga po postojećem nazivu | Passed |
| TC-5 | TC-5 Pretraga po nepostojećem nazivu | Passed |
| TC-6 | TC-6 Minimalna dužina pojma za pretragu (2 i 3 znaka) | Passed |
| TC-7 | TC-7 Sortiranje po nazivu od A do Z | Failed |
| TC-8 | TC-8 Filtriranje po kategoriji Hammer | Passed |
| TC-9 | TC-9 Filtriranje po maksimalnoj cijeni | Failed |
| TC-10 | TC-10 Prikaz detalja proizvoda | Passed |
| TC-11 | TC-11 Dugme plus povećava količinu | Failed |
| TC-12 | TC-12 Granične vrijednosti količine (0, 1, 99, 100) | Passed |
| TC-13 | TC-13 Proizvod kojeg nema na stanju ne može u korpu | Passed |
| TC-14 | TC-14 Dodavanje proizvoda u korpu prikazuje poruku o uspjehu | Failed |
| TC-15 | TC-15 Ukupan iznos stavke u korpi | Failed |
| TC-16 | TC-16 Promjena količine u korpi mijenja ukupan iznos | Passed |
| TC-17 | TC-17 Uklanjanje proizvoda iz korpe | Failed |
| TC-18 | TC-18 Registracija s ispravnim podacima | Passed |
| TC-19 | TC-19 Registracija s praznim obaveznim poljima | Passed |
| TC-20 | TC-20 Minimalna dužina lozinke (9 i 10 znakova) | Failed |
| TC-21 | TC-21 Prijava s ispravnim podacima | Passed |
| TC-22 | TC-22 Prijava s neregistrovanim e-mailom | Passed |
| TC-23 | TC-23 Prijava s praznim poljima | Failed |
| TC-24 | TC-24 Odjava korisnika | Passed |
| TC-25 | TC-25 Zahtjev za novu lozinku bez e-maila | Failed |
| TC-26 | TC-26 Slanje ispravne kontakt poruke | Passed |
| TC-27 | TC-27 Slanje prazne kontakt forme | Passed |
| TC-28 | TC-28 Minimalna dužina kontakt poruke (49 i 50 znakova) | Passed |
| TC-29 | TC-29 Gost na checkoutu mora unijeti podatke za prijavu | Passed |
| TC-30 | TC-30 Uspješna narudžba prijavljenog korisnika | Failed |
| TC-31 | TC-31 Gost ne može dodati proizvod u favorite | Passed |
| TC-32 | TC-32 Prijavljeni korisnik dodaje proizvod u favorite | Failed |
| TC-33 | TC-33 Profil prikazuje ispravno ime i prezime | Failed |
 
**Screenshot izvršavanja test suitea:**
 
![Izvršavanje test suitea u Selenium IDE](dodatak_izvjestaju/selenium-ide-suite.png)
 
### 2.2. NUnit Selenium

* **Putanja do NUnit projekta:** `[npr. /nunit/ProjekatIII.Tests]`
* **Commit hash sa implementiranim testovima:** `[unijeti hash]`

| Testiny ID | Naziv test metode (Klasa.Metoda) | Rezultat izvršavanja |
| :---: | :--- | :---: |
| `[TC-1]` | `[LoginTests.Login_ValidniPodaci_PrikazujeKorisnika]` | `[Passed/Failed]` |
| `[...]` | `[...]` | `[...]` |

### 2.3. Primijenjeni dizajn paterni

| Patern | Klasa / klase u kodu | Uloga u projektu (1 rečenica) |
| :--- | :--- | :--- |
| **Page Object Model** | `[npr. LoginPage, CartPage]` | `[...]` |
| **Singleton** | `[npr. DriverManager]` | `[...]` |

### 2.4. Dokaz izvršavanja
**Screenshot Test Explorera (svi NUnit testovi):**
  `(slika)`

### 2.5. Diskusija
 **Kratka analiza (maksimalno 3 rečenice):** `[Poređenje Selenium IDE i NUnit Selenium pristupa: održavanje, stabilnost, čitljivost.]`

---

## 3. API testiranje (Postman)

* **Putanja do kolekcije:** `[npr. /postman/kolekcija.json]`
* **GitHub Actions workflow:** `[npr. /.github/workflows/api-testovi.yml]`
* **Link na uspješan workflow run:** [link]
* **Komanda za lokalno izvršavanje:** `[npr. postman collection run ./postman/kolekcija.json -e ./postman/environment.json]`

### 3.1. Pregled API testova

| Request | HTTP metoda | Endpoint | Funkcionalnost (GitHub issue) | Šta testovi provjeravaju |
| :--- | :---: | :--- | :---: | :--- |
| `[npr. Login]` | `[POST]` | `[/api/login]` | `[#1]` | `[npr. status 200, token u odgovoru, vrijeme < 500 ms]` |
| `[...]` | `[...]` | `[...]` | `[...]` | `[...]` |

### 3.2. Dokaz izvršavanja
**Screenshot rezultata workflow runa (tab Actions):**
  `(slika)`

---

## 4. Load testiranje

* **Alat:** `[naziv]`


### 4.1. Konfiguracija testa

| Parametar | Vrijednost |
| :--- | :--- |
| **Testirani URL / scenarij** | `[...]` |
| **Broj virtuelnih korisnika (max)** | `[broj]` |
| **Ramp-up** | `[npr. 0 → 20 korisnika za 1 min]` |
| **Trajanje testa** | `[npr. 3 min]` |

### 4.2. Rezultati

| Metrika | Vrijednost |
| :--- | :---: |
| **Prosječno vrijeme odziva** | `[ms]` |
| **Maksimalno vrijeme odziva** | `[ms]` |
| **Propusnost (zahtjeva/s)** | `[broj]` |
| **Procenat neuspjelih zahtjeva** | `[%]` |

**Grafovi (vrijeme odziva i broj korisnika kroz vrijeme):**
  `(slika)`

### 4.3. Analiza rezultata
 **Kratka analiza (maksimalno 4 rečenice):** `[Kako se aplikacija ponaša s porastom opterećenja, gdje počinje degradacija i šta to govori o aplikaciji.]`


