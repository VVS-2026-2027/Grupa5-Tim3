using System.Diagnostics;
using gosarajevovol3.Controllers;
using gosarajevovol3.Data;
using gosarajevovol3.Models;
using gosarajevovol3.Tests.Helpers;
using gosarajevovol3.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace gosarajevovol3.Tests.Projekat2.Amina;

[TestClass]
[TestCategory("LeaveBenchmark")]
public class LeaveBenchmarkTests
{
    private const string Email = "amina@test.ba";
    private const int Zagrijavanje = 200, Krugovi = 15, Poziva = 100, BrojRecenzija = 500;

    // Nakon svakog tuninga otkomentarisati odgovarajuci red
    private static readonly (string Naziv, Func<ReviewController, ReviewFormViewModel, Task<IActionResult>> Metoda)[] Verzije =
    {
        ("Baseline", (c, m) => c.Leave(m)),
        ("Tuning1", (c, m) => c.Leave2(m)),
        ("Tuning2", (c, m) => c.Leave3(m)),
        ("Tuning3", (c, m) => c.Leave4(m)),
    };

    [TestMethod]
    public async Task Mjerenje()
    {
        var options = await PripremiBazu();
        var vremena = Verzije.Select(_ => new List<double>()).ToArray();
        var memorija = Verzije.Select(_ => new List<double>()).ToArray();

        foreach (var verzija in Verzije)
            for (int i = 0; i < Zagrijavanje; i++)
                await Pozovi(options, verzija.Metoda);

        for (int krug = 0; krug < Krugovi; krug++)
        {
            for (int v = 0; v < Verzije.Length; v++)
            {
                GC.Collect();
                long prije = GC.GetTotalAllocatedBytes(true);
                var sat = Stopwatch.StartNew();
                for (int i = 0; i < Poziva; i++)
                    await Pozovi(options, Verzije[v].Metoda);
                sat.Stop();
                memorija[v].Add((GC.GetTotalAllocatedBytes(true) - prije) / 1024.0 / Poziva);
                vremena[v].Add(sat.Elapsed.TotalMicroseconds / Poziva);
            }
        }

        for (int v = 0; v < Verzije.Length; v++)
            Console.WriteLine($"{Verzije[v].Naziv}: {Medijana(vremena[v]):F1} us, {Medijana(memorija[v]):F1} KB");
    }

    // Regresija: svaka verzija daje isti prosjek i istu topRated oznaku
    [TestMethod]
    public async Task SveVerzije_IstiRezultat()
    {
        foreach (var verzija in Verzije)
        {
            var options = await PripremiBazu();
            var result = (RedirectToActionResult)await Pozovi(options, verzija.Metoda);

            // 499 ocjena 4 i jedna ocjena 5
            Assert.AreEqual(4.0, (double)result.RouteValues!["average"]!, verzija.Naziv);
            Assert.IsFalse(result.RouteValues.ContainsKey("topRated"), verzija.Naziv);
        }
    }

    private static async Task<DbContextOptions<ApplicationDbContext>> PripremiBazu()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        await using var context = new ApplicationDbContext(options);
        context.RegisteredUsers.Add(new RegisteredUser { Id = 1, Email = Email, UserName = Email });
        for (int i = 1; i <= BrojRecenzija; i++)
            context.Reviews.Add(new Review
            {
                Id = i, RegisteredUserId = i, HospitalityId = 1, Rating = 4, Comment = "Staro"
            });
        await context.SaveChangesAsync();
        return options;
    }

    // Izmjena postojece recenzije, da baza ne raste izmedju poziva
    private static async Task<IActionResult> Pozovi(DbContextOptions<ApplicationDbContext> options,
        Func<ReviewController, ReviewFormViewModel, Task<IActionResult>> metoda)
    {
        await using var context = new ApplicationDbContext(options);
        var controller = new ReviewController(context);
        TestHelper.SetUser(controller, Email);
        return await metoda(controller, new ReviewFormViewModel
        {
            ReviewId = 1, HospitalityId = 1, Rating = 5, Comment = "Novo"
        });
    }

    private static double Medijana(List<double> x) => x.Order().ElementAt(x.Count / 2);
    
    [TestMethod]
    [DataRow(0, false)]
    [DataRow(1, true)]
    [DataRow(5, true)]
    [DataRow(6, false)]
    public async Task Leave4_GraniceOcjene(int ocjena, bool ispravna)
    {
        var options = await PripremiBazu();
        await using var context = new ApplicationDbContext(options);
        var controller = new ReviewController(context);
        TestHelper.SetUser(controller, Email);

        await controller.Leave4(new ReviewFormViewModel
        {
            ReviewId = 1, HospitalityId = 1, Rating = ocjena, Comment = "Novo"
        });

        Assert.AreEqual(ispravna, controller.ModelState.IsValid);
    }
    
    [TestMethod]
    [DataRow(null, 5, "Novo", 1)]
    [DataRow(null, 5, "Novo", 2)]   // topRated
    [DataRow(1, 5, "Novo", 1)]
    [DataRow(999, 5, "Novo", 1)]    // NotFound
    [DataRow(1, 0, "Novo", 1)]
    [DataRow(1, 6, "Novo", 1)]
    [DataRow(1, 5, "  ", 1)]
    public async Task Leave4_IstoKaoOriginal(int? reviewId, int ocjena, string komentar, int objekat)
    {
        async Task<string> Izvrsi(Func<ReviewController, ReviewFormViewModel, Task<IActionResult>> metoda)
        {
            var options = await PripremiBazu();
            await using var context = new ApplicationDbContext(options);
            var controller = new ReviewController(context);
            TestHelper.SetUser(controller, Email);

            var result = await metoda(controller, new ReviewFormViewModel
            {
                ReviewId = reviewId, HospitalityId = objekat, Rating = ocjena, Comment = komentar
            });

            var opis = result.GetType().Name;
            if (result is RedirectToActionResult r)
                opis += string.Join(";", r.RouteValues!.Select(p => $"{p.Key}={p.Value}"));
            return opis + "|" + string.Join(",", controller.ModelState.Keys);
        }

        Assert.AreEqual(await Izvrsi((c, m) => c.Leave(m)), await Izvrsi((c, m) => c.Leave4(m)));
    }
}