using System.Security.Claims;
using gosarajevovol3.Controllers;
using gosarajevovol3.Data;
using gosarajevovol3.Models;
using gosarajevovol3.Models.Enums;
using gosarajevovol3.Tests.Helpers;
using gosarajevovol3.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace gosarajevovol3.Tests.Projekat2.Amina;

[TestClass]
[TestCategory("LeaveWhiteBox")]
public class LeaveWhiteBoxTests
{
    private const string Email = "amina@test.ba";
    private const int UserId = 20;
    private const int HospitalityId = 1;

    private ApplicationDbContext _context = null!;
    private ReviewController _controller = null!;

    [TestInitialize]
    public void Setup()
    {
        _context = TestHelper.CreateContext();
        _context.RegisteredUsers.Add(new RegisteredUser { Id = UserId, Email = Email, UserName = Email });
        _context.Hospitality.Add(new Hospitality
        {
            Id = HospitalityId,
            HospitalityName = "Inat kuća",
            HospitalityDescription = "Opis",
            HospitalityType = HospitalityType.Restaurant,
            LocationAddress = "Adresa"
        });
        _context.SaveChanges();

        _controller = new ReviewController(_context);
        TestHelper.SetUser(_controller, Email);
    }

    [TestCleanup]
    public void Cleanup() => _context.Dispose();

    // Path coverage P1 (1-2-24); Statement i Branch: čvor 1 = T
    [TestMethod]
    public async Task TC01_NijePrijavljen_PreusmjeravaNaLogin()
    {
        TestHelper.SetUser(_controller, null);

        var result = await _controller.Leave(Model(5));

        AssertLogin(result);
    }

    // Path coverage P2 (1-3-4-24); Statement i Branch: čvor 3 = T
    [TestMethod]
    public async Task TC02_KorisnikNePostoji_PreusmjeravaNaLogin()
    {
        TestHelper.SetUser(_controller, "nepoznat@test.ba");

        var result = await _controller.Leave(Model(5));

        AssertLogin(result);
    }

    // Path coverage P3; Branch: čvor 12 = F, čvor 21 = T; Loop: 1 prolaz
    [TestMethod]
    public async Task TC03_NovaRecenzija_VisokProsjek_TopRated()
    {
        var result = await _controller.Leave(Model(5));

        AssertRedirect(result, 5.0, true);
        Assert.AreEqual(1, _context.Reviews.Count());
    }

    // Path coverage P4; Condition: c1 (Rating < 1) = T; MCDC par za c1 sa TC10
    [TestMethod]
    public async Task TC04_OcjenaManjaOdJedan_VracaFormu()
    {
        var result = await _controller.Leave(Model(0));

        AssertForm(result, "Rating");
    }

    // Path coverage P5; Condition: c1 = F, c2 (Rating > 5) = T; MCDC par za c2 sa TC10
    [TestMethod]
    public async Task TC05_OcjenaVecaOdPet_VracaFormu()
    {
        var result = await _controller.Leave(Model(6));

        AssertForm(result, "Rating");
    }

    // Path coverage P6; Branch: čvor 8 = T
    [TestMethod]
    public async Task TC06_PrazanKomentar_VracaFormu()
    {
        var result = await _controller.Leave(Model(4, komentar: "   "));

        AssertForm(result, "Comment");
    }

    // Path coverage P7: ModelState neispravan prije ulaska u metodu (čvor 10 = T bez 7 i 9)
    [TestMethod]
    public async Task TC07_ModelStateVecNeispravan_VracaFormu()
    {
        _controller.ModelState.AddModelError("x", "greška");

        var result = await _controller.Leave(Model(4));

        AssertForm(result, "x");
    }

    // Path coverage P8; Branch: čvor 13 = T
    // Condition (LINQ &&): Id se ne poklapa (F); Id se poklapa, ali korisnik ne (T,F)
    [TestMethod]
    [DataRow(999)]
    [DataRow(50)]
    public async Task TC08_RecenzijaZaIzmjenuNijeNadjena_NotFound(int reviewId)
    {
        AddReview(50, 77, 2);

        var result = await _controller.Leave(Model(5, reviewId));

        Assert.IsInstanceOfType(result, typeof(NotFoundResult));
        Assert.AreEqual(2, _context.Reviews.Single().Rating);
    }

    // Path coverage P9; Branch: čvor 12 = T, čvor 13 = F
    // Data flow (sum): def 17 -> use 19, def 19 -> use 20
    [TestMethod]
    public async Task TC09_IzmjenaRecenzije_VisokProsjek_TopRated()
    {
        AddReview(50, UserId, 2);

        var result = await _controller.Leave(Model(5, 50));

        AssertRedirect(result, 5.0, true);
        Assert.AreEqual(5, _context.Reviews.Single().Rating);
    }

    // Path coverage P10; Branch: čvor 21 = F
    // Condition/MCDC: c1 = F, c2 = F; Data flow (average): def 20 -> use 21 (F)
    [TestMethod]
    public async Task TC10_NovaRecenzija_NizakProsjek_NijeTopRated()
    {
        var result = await _controller.Leave(Model(3));

        AssertRedirect(result, 3.0, false);
    }

    // Path coverage P11; Loop: 0 prolaza
    // Data flow (sum): def 17 -> use 20 (bez čvora 19)
    [TestMethod]
    public async Task TC11_IzmjenaUzObjekatBezRecenzija_ProsjekNaN()
    {
        AddReview(50, UserId, 4);

        var result = await _controller.Leave(Model(5, 50, hospitalityId: 999));

        AssertRedirect(result, double.NaN, false);
    }

    // Loop coverage: 2, 5 i 100 prolaza; Data flow (sum): def 19 -> use 19
    [TestMethod]
    [DataRow(2)]
    [DataRow(5)]
    [DataRow(100)]
    public async Task TC12_ViseProlazaKrozPetlju_RacunaProsjek(int brojProlaza)
    {
        for (int i = 1; i < brojProlaza; i++)
            AddReview(100 + i, 100 + i, 4);

        var result = await _controller.Leave(Model(4));

        AssertRedirect(result, 4.0, false);
        Assert.AreEqual(brojProlaza, _context.Reviews.Count());
    }

    // Branch: čvor 21 = T na samoj granici (prosjek tačno 4.5)
    [TestMethod]
    public async Task TC13_ProsjekTacnoNaGranici_TopRated()
    {
        AddReview(50, 77, 4);

        var result = await _controller.Leave(Model(5));

        AssertRedirect(result, 4.5, true);
    }

    // Condition (IL nivo): h?.HospitalityName ?? "" kada objekat ne postoji (h == null); put P4
    [TestMethod]
    public async Task TC14_NeispravnaOcjenaNepostojeciObjekat_PrazanNaziv()
    {
        var result = await _controller.Leave(Model(0, hospitalityId: 999));

        AssertForm(result, "Rating");
        var model = (ReviewFormViewModel)((ViewResult)result).Model!;
        Assert.AreEqual(string.Empty, model.HospitalityName);
    }

    // Condition (IL nivo): User.Identity?.IsAuthenticated kada je Identity == null; put P1
    [TestMethod]
    public async Task TC15_KorisnikBezIdentiteta_PreusmjeravaNaLogin()
    {
        _controller.HttpContext.User = new ClaimsPrincipal();

        var result = await _controller.Leave(Model(5));

        AssertLogin(result);
    }

    private static ReviewFormViewModel Model(int ocjena, int? reviewId = null,
        string komentar = "Komentar", int hospitalityId = HospitalityId) =>
        new() { ReviewId = reviewId, HospitalityId = hospitalityId, Rating = ocjena, Comment = komentar };

    private void AddReview(int id, int userId, int ocjena)
    {
        _context.Reviews.Add(new Review
        {
            Id = id, RegisteredUserId = userId, HospitalityId = HospitalityId,
            Rating = ocjena, Comment = "Staro"
        });
        _context.SaveChanges();
    }

    private static void AssertLogin(IActionResult result)
    {
        var redirect = (RedirectToActionResult)result;
        Assert.AreEqual("Login", redirect.ActionName);
        Assert.AreEqual("Account", redirect.ControllerName);
    }

    private void AssertForm(IActionResult result, string kljucGreske)
    {
        Assert.IsInstanceOfType(result, typeof(ViewResult));
        Assert.IsTrue(_controller.ModelState.ContainsKey(kljucGreske));
        Assert.AreEqual(0, _context.Reviews.Count());
    }

    private static void AssertRedirect(IActionResult result, double prosjek, bool topRated)
    {
        var redirect = (RedirectToActionResult)result;
        Assert.AreEqual("HospitalityDetails", redirect.ActionName);
        Assert.AreEqual(prosjek, (double)redirect.RouteValues!["average"]!);
        Assert.AreEqual(topRated, redirect.RouteValues.ContainsKey("topRated"));
    }
}