using System.Text;
using gosarajevovol3.Controllers;
using gosarajevovol3.Models;
using gosarajevovol3.ViewModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;

namespace gosarajevovol3.Tests.Projekat2.Hana;

// White-box testovi za AccountController.ResetPassword(ResetPasswordViewModel) - POST.
// Cvorovi CFG-a: 1 !ModelState.IsValid | 2 return View (neispravan unos) | 3 user == null | 4 return Redirect (nema usera)
// 5 IsNullOrWhiteSpace(Token) | 6 return View (prazan token) | 7 try: dekodiranje tokena | 8 catch: return View
// 9 result.Succeeded | 10 return Redirect (uspjeh) | 11 foreach greske | 12 error.Code == "InvalidToken"
// 13 poruka o isteklom linku | 14 error.Description | 15 return View (s greskama) | 16 kraj
// Osnovni putevi (V(G) = 8):
// P1: 1-2-16 | P2: 1-3-4-16 | P3: 1-3-5-6-16 | P4: 1-3-5-7-8-16 | P5: 1-3-5-7-9-10-16
// P6: 1-3-5-7-9-11-15-16 | P7: 1-3-5-7-9-11-12-13-11-15-16 | P8: 1-3-5-7-9-11-12-14-11-15-16
[TestClass]
public class ResetPasswordWhiteBoxTests
{
    private const string Email = "hana@test.ba";
    private const string Lozinka = "NovaLozinka1!";
    private const string OriginalniToken = "identity-reset-token-123";
    private const string PorukaNeispravanLink = "Invalid or corrupted reset link.";
    private const string PorukaIstekaoLink = "This reset link has expired. Please request a new one.";

    private FakeUserManager _userManager = null!;
    private AccountController _controller = null!;
    private RegisteredUser _korisnik = null!;

    [TestInitialize]
    public void Setup()
    {
        _korisnik = new RegisteredUser { UserName = Email, Email = Email };
        _userManager = new FakeUserManager { KorisnikZaVratiti = _korisnik };
        // ResetPassword koristi samo UserManager, ostale zavisnosti nisu potrebne.
        _controller = new AccountController(null!, _userManager, null!, null!);
    }

    private static string Kodiraj(string token)
    {
        return WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));
    }

    private static ResetPasswordViewModel Model(string token)
    {
        return new ResetPasswordViewModel { Email = Email, Token = token, Password = Lozinka, ConfirmPassword = Lozinka };
    }

    private List<string> GreskeModela()
    {
        return _controller.ModelState.TryGetValue("", out var stanje)
            ? stanje.Errors.Select(e => e.ErrorMessage).ToList()
            : new List<string>();
    }

    private static IdentityError Greska(string code, string opis)
    {
        return new IdentityError { Code = code, Description = opis };
    }

    // Statement + Branch (cvor 1 = T), put P1: 1-2-16. Neispravan model, metoda ne trazi korisnika.
    [TestMethod]
    [TestCategory("VVS2HanaWhiteBox")]
    public async Task ResetPassword_NeispravanModel_VracaFormuBezTrazenjaKorisnika()
    {
        _controller.ModelState.AddModelError("Email", "The Email field is required.");
        var model = Model(Kodiraj(OriginalniToken));

        var rezultat = await _controller.ResetPassword(model);

        Assert.IsInstanceOfType(rezultat, typeof(ViewResult));
        var view = (ViewResult)rezultat;
        Assert.AreSame(model, view.Model);
        Assert.AreEqual(0, _userManager.BrojPozivaFindByEmail);
    }

    // Statement + Branch (cvor 1 = F, cvor 3 = T), put P2: 1-3-4-16. Korisnik ne postoji,
    // a metoda ipak vodi na potvrdu (ne otkriva da email ne postoji u sistemu).
    [TestMethod]
    [TestCategory("VVS2HanaWhiteBox")]
    public async Task ResetPassword_KorisnikNePostoji_PreusmjeravaNaPotvrdu()
    {
        _userManager.KorisnikZaVratiti = null;

        var rezultat = await _controller.ResetPassword(Model(Kodiraj(OriginalniToken)));

        Assert.IsInstanceOfType(rezultat, typeof(RedirectToActionResult));
        var redirect = (RedirectToActionResult)rezultat;
        Assert.AreEqual("ResetPasswordConfirmation", redirect.ActionName);
        Assert.AreEqual(0, _userManager.BrojPozivaReset);
    }

    // Statement + Branch (cvor 5 = T) + Condition (Token = ""), put P3: 1-3-5-6-16. Prazan token.
    [TestMethod]
    [TestCategory("VVS2HanaWhiteBox")]
    public async Task ResetPassword_PrazanToken_VracaFormuSaGreskom()
    {
        var rezultat = await _controller.ResetPassword(Model(""));

        Assert.IsInstanceOfType(rezultat, typeof(ViewResult));
        CollectionAssert.AreEqual(new[] { PorukaNeispravanLink }, GreskeModela());
        Assert.AreEqual(0, _userManager.BrojPozivaReset);
    }

    // Condition (cvor 5: IsNullOrWhiteSpace = T za token od samih razmaka), put P3. Razmaci se tretiraju kao prazan token.
    [TestMethod]
    [TestCategory("VVS2HanaWhiteBox")]
    public async Task ResetPassword_TokenSamoRazmaci_VracaFormuSaGreskom()
    {
        var rezultat = await _controller.ResetPassword(Model("   "));

        Assert.IsInstanceOfType(rezultat, typeof(ViewResult));
        CollectionAssert.AreEqual(new[] { PorukaNeispravanLink }, GreskeModela());
        Assert.AreEqual(0, _userManager.BrojPozivaReset);
    }

    // Statement (catch blok) + Branch (cvor 7 = izuzetak), put P4: 1-3-5-7-8-16.
    // Token "a" nije ispravan Base64Url (duzina 1), pa Base64UrlDecode baca FormatException.
    [TestMethod]
    [TestCategory("VVS2HanaWhiteBox")]
    public async Task ResetPassword_TokenNijeBase64_VracaFormuSaGreskom()
    {
        var rezultat = await _controller.ResetPassword(Model("a"));

        Assert.IsInstanceOfType(rezultat, typeof(ViewResult));
        CollectionAssert.AreEqual(new[] { PorukaNeispravanLink }, GreskeModela());
        Assert.AreEqual(0, _userManager.BrojPozivaReset);
    }

    // Statement + Branch (cvor 7 = OK, cvor 9 = T), put P5: 1-3-5-7-9-10-16. Uspjesan reset lozinke.
    [TestMethod]
    [TestCategory("VVS2HanaWhiteBox")]
    public async Task ResetPassword_UspjesanReset_PreusmjeravaNaPotvrdu()
    {
        var rezultat = await _controller.ResetPassword(Model(Kodiraj(OriginalniToken)));

        Assert.IsInstanceOfType(rezultat, typeof(RedirectToActionResult));
        var redirect = (RedirectToActionResult)rezultat;
        Assert.AreEqual("ResetPasswordConfirmation", redirect.ActionName);
        Assert.AreEqual(1, _userManager.BrojPozivaReset);
    }

    // Path (put P6: 1-3-5-7-9-11-15-16) + Loop (0 prolaza). Neuspjeh bez ijedne greske:
    // petlja se ne izvrsava, korisnik dobija formu bez poruke.
    [TestMethod]
    [TestCategory("VVS2HanaWhiteBox")]
    public async Task ResetPassword_NeuspjehBezGresaka_VracaFormuBezPoruka()
    {
        _userManager.RezultatReseta = IdentityResult.Failed();

        var rezultat = await _controller.ResetPassword(Model(Kodiraj(OriginalniToken)));

        Assert.IsInstanceOfType(rezultat, typeof(ViewResult));
        Assert.AreEqual(0, GreskeModela().Count);
    }

    // Path (put P7) + Branch (cvor 12 = T) + Loop (1 prolaz). Istekao token dobija razumljivu poruku.
    [TestMethod]
    [TestCategory("VVS2HanaWhiteBox")]
    public async Task ResetPassword_IstekaoToken_VracaPorukuOIsteklomLinku()
    {
        _userManager.RezultatReseta = IdentityResult.Failed(Greska("InvalidToken", "Invalid token."));

        var rezultat = await _controller.ResetPassword(Model(Kodiraj(OriginalniToken)));

        Assert.IsInstanceOfType(rezultat, typeof(ViewResult));
        CollectionAssert.AreEqual(new[] { PorukaIstekaoLink }, GreskeModela());
    }

    // Path (put P8) + Branch (cvor 12 = F) + Loop (1 prolaz). Ostale greske se prikazuju s originalnim opisom.
    [TestMethod]
    [TestCategory("VVS2HanaWhiteBox")]
    public async Task ResetPassword_SlabaLozinka_VracaOpisGreske()
    {
        _userManager.RezultatReseta = IdentityResult.Failed(
            Greska("PasswordRequiresDigit", "Passwords must have at least one digit ('0'-'9')."));

        var rezultat = await _controller.ResetPassword(Model(Kodiraj(OriginalniToken)));

        Assert.IsInstanceOfType(rezultat, typeof(ViewResult));
        CollectionAssert.AreEqual(new[] { "Passwords must have at least one digit ('0'-'9')." }, GreskeModela());
    }

    // Loop (2 prolaza) + Branch (cvor 12 = T pa F u istom izvrsavanju). Redoslijed poruka ostaje isti.
    [TestMethod]
    [TestCategory("VVS2HanaWhiteBox")]
    public async Task ResetPassword_DvijeGreske_VracaObjePorukeURedoslijedu()
    {
        _userManager.RezultatReseta = IdentityResult.Failed(
            Greska("InvalidToken", "Invalid token."),
            Greska("PasswordTooShort", "Passwords must be at least 6 characters."));

        await _controller.ResetPassword(Model(Kodiraj(OriginalniToken)));

        CollectionAssert.AreEqual(
            new[] { PorukaIstekaoLink, "Passwords must be at least 6 characters." },
            GreskeModela());
    }

    // Loop (m prolaza, m = 10). Sve greske se dodaju u ModelState.
    [TestMethod]
    [TestCategory("VVS2HanaWhiteBox")]
    public async Task ResetPassword_DesetGresaka_VracaDesetPoruka()
    {
        var greske = Enumerable.Range(1, 10).Select(i => Greska($"Greska{i}", $"Opis {i}")).ToArray();
        _userManager.RezultatReseta = IdentityResult.Failed(greske);

        await _controller.ResetPassword(Model(Kodiraj(OriginalniToken)));

        Assert.AreEqual(10, GreskeModela().Count);
    }

    // Data flow - DU par (d7 decodedToken, u9 ResetPasswordAsync). Dekodirani token je jednak originalnom.
    [TestMethod]
    [TestCategory("VVS2HanaWhiteBox")]
    public async Task ResetPassword_IspravanToken_UserManagerDobijaDekodiraniToken()
    {
        await _controller.ResetPassword(Model(Kodiraj(OriginalniToken)));

        Assert.AreEqual(OriginalniToken, _userManager.PrimljeniToken);
    }

    // Data flow - DU parovi (d0 model.Email, u3) i (d3 user, u9) i (d0 model.Password, u9).
    // Email iz forme se koristi za trazenje, a pronadjeni korisnik i nova lozinka idu u reset.
    [TestMethod]
    [TestCategory("VVS2HanaWhiteBox")]
    public async Task ResetPassword_IspravanZahtjev_KoristiEmailKorisnikaILozinkuIzForme()
    {
        await _controller.ResetPassword(Model(Kodiraj(OriginalniToken)));

        Assert.AreEqual(Email, _userManager.PrimljeniEmail);
        Assert.AreSame(_korisnik, _userManager.PrimljeniKorisnik);
        Assert.AreEqual(Lozinka, _userManager.PrimljenaLozinka);
    }
}
