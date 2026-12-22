using System.Reflection;
using System.Text;
using gosarajevovol3.Controllers;
using gosarajevovol3.Models;
using gosarajevovol3.ViewModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;

namespace gosarajevovol3.Tests.Projekat2.Hana;

/// Svaki slucaj iz white-box testiranja izvrsava se nad SVIM verzijama metode
/// (ResetPassword, ResetPassword2, ResetPassword3, ...) i rezultat se poredi sa originalnom metodom.
/// Time se dokazuje da tuning i refaktoring ne mijenjaju ponasanje. Verzije se pronalaze refleksijom.
[TestClass]
public class ResetPasswordVerzijeTests
{
    private const string Email = "hana@test.ba";
    private const string Lozinka = "NovaLozinka1!";

    private static string Kodiraj(string token) => WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));

    private static readonly string DugiToken = Kodiraj(new string('x', 3000));

    // (opis, token, modelIspravan, korisnikPostoji, greske iz Identity-ja: null = uspjeh)
    private static readonly (string Opis, string? Token, bool ModelIspravan, bool KorisnikPostoji, IdentityError[]? Greske)[] Slucajevi =
    {
        ("neispravan model", Kodiraj("t"), false, true, null),
        ("korisnik ne postoji", Kodiraj("t"), true, false, null),
        ("korisnik ne postoji i los token", "a", true, false, null),
        ("prazan token", "", true, true, null),
        ("null token", null, true, true, null),
        ("token samo razmaci (duzina 3)", "   ", true, true, null),
        ("token samo razmaci (duzina 4)", "    ", true, true, null),
        ("token duzine 1", "a", true, true, null),
        ("token duzine 5", "abcde", true, true, null),
        ("nedozvoljen znak u tokenu", "ab*d", true, true, null),
        ("ispravan token", Kodiraj("identity-reset-token-123"), true, true, null),
        ("ispravan token bez paddinga 2", Kodiraj("ab"), true, true, null),
        ("ispravan token bez paddinga 1", Kodiraj("abcd"), true, true, null),
        ("token sa - i _ znakovima", Kodiraj("\u00ff\u00fe\u00fd?>~"), true, true, null),
        ("token sa razmakom u sredini", Kodiraj("abcdef").Insert(4, " "), true, true, null),
        ("token sa = paddingom", Convert.ToBase64String(Encoding.UTF8.GetBytes("ab")), true, true, null),
        ("dugacak token (4000 znakova)", DugiToken, true, true, null),
        ("neuspjeh bez gresaka", Kodiraj("t"), true, true, Array.Empty<IdentityError>()),
        ("istekao token", Kodiraj("t"), true, true, new[] { new IdentityError { Code = "InvalidToken", Description = "Invalid token." } }),
        ("slaba lozinka", Kodiraj("t"), true, true, new[] { new IdentityError { Code = "PasswordTooShort", Description = "Too short." } }),
        ("dvije greske", Kodiraj("t"), true, true, new[]
        {
            new IdentityError { Code = "InvalidToken", Description = "Invalid token." },
            new IdentityError { Code = "PasswordRequiresDigit", Description = "Digit." }
        }),
    };

    private static IEnumerable<string> Verzije => typeof(AccountController).GetMethods(BindingFlags.Public | BindingFlags.Instance)
        .Where(m => m.Name.StartsWith("ResetPassword")
                    && m.GetParameters().Length == 1
                    && m.GetParameters()[0].ParameterType == typeof(ResetPasswordViewModel))
        .Select(m => m.Name);

    public static IEnumerable<object[]> VerzijeISlucajevi =>
        Verzije.SelectMany(v => Enumerable.Range(0, Slucajevi.Length).Select(i => new object[] { v, i, Slucajevi[i].Opis }));

    private static async Task<string> Izvrsi(string verzija, int slucaj)
    {
        var s = Slucajevi[slucaj];
        var korisnik = new RegisteredUser { UserName = Email, Email = Email };
        var userManager = new FakeUserManager
        {
            KorisnikZaVratiti = s.KorisnikPostoji ? korisnik : null,
            RezultatReseta = s.Greske == null ? IdentityResult.Success : IdentityResult.Failed(s.Greske)
        };
        var controller = new AccountController(null!, userManager, null!, null!);
        if (!s.ModelIspravan)
            controller.ModelState.AddModelError("Email", "Required");

        var model = new ResetPasswordViewModel { Email = Email, Token = s.Token!, Password = Lozinka, ConfirmPassword = Lozinka };
        var metoda = typeof(AccountController).GetMethod(verzija, new[] { typeof(ResetPasswordViewModel) })!;
        var rezultat = await (Task<IActionResult>)metoda.Invoke(controller, new object[] { model })!;

        string opisRezultata = rezultat switch
        {
            ViewResult v => $"View(model={ReferenceEquals(v.Model, model)})",
            RedirectToActionResult r => $"Redirect({r.ActionName})",
            _ => rezultat.GetType().Name
        };
        string greske = string.Join(" | ", controller.ModelState.SelectMany(e => e.Value!.Errors.Select(g => $"{e.Key}:{g.ErrorMessage}")));
        return $"{opisRezultata}; greske=[{greske}]; reset={userManager.BrojPozivaReset}; token={userManager.PrimljeniToken}";
    }

    // Regresija: svaka verzija za isti ulaz daje isti rezultat kao originalna metoda.
    [TestMethod]
    [TestCategory("VVS2HanaRegresija")]
    [DynamicData(nameof(VerzijeISlucajevi))]
    public async Task ResetPasswordVerzija_IstiUlaz_IstiRezultatKaoOriginal(string verzija, int slucaj, string opis)
    {
        string ocekivano = await Izvrsi("ResetPassword", slucaj);

        string dobijeno = await Izvrsi(verzija, slucaj);

        Assert.AreEqual(ocekivano, dobijeno, $"{verzija}: {opis}");
    }
}
