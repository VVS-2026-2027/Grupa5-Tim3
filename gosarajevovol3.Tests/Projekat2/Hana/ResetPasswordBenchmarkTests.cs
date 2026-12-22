using System.Diagnostics;
using System.Reflection;
using System.Text;
using gosarajevovol3.Controllers;
using gosarajevovol3.Models;
using gosarajevovol3.ViewModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;

namespace gosarajevovol3.Tests.Projekat2.Hana;

// Code tuning - mjerenje vremena izvrsavanja (Stopwatch) i alocirane memorije (GC.GetTotalAllocatedBytes)
// za sve verzije metode: ResetPassword, ResetPassword2, ResetPassword3, ... (pronalaze se automatski).
// Mjere se tri scenarija: uspjesan reset, neispravan token i reset s 10 gresaka.
[TestClass]
public class ResetPasswordBenchmarkTests
{
    private const int Zagrijavanje = 2000;   // pozivi prije mjerenja (JIT)
    private const int Iteracije = 20000;     // poziva u jednom krugu mjerenja
    private const int Krugovi = 15;          // krugova po verziji, uzima se medijana

    public TestContext TestContext { get; set; } = null!;

    // Token slican pravom Identity tokenu (oko 300 znakova).
    private static readonly string IspravanToken =
        WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(string.Concat(Enumerable.Range(0, 22).Select(i => $"CfDJ8{i:D4}Xy_"))));

    // Isti token s jednim nedozvoljenim znakom, pa dekodiranje ne uspijeva.
    private static readonly string NeispravanToken = IspravanToken.Substring(0, 100) + "*" + IspravanToken.Substring(101);

    private static readonly IdentityResult DesetGresaka = IdentityResult.Failed(
        Enumerable.Range(1, 10).Select(i => new IdentityError
        {
            Code = i % 2 == 0 ? "InvalidToken" : $"Greska{i}",
            Description = $"Opis greske {i}"
        }).ToArray());

    // Code tuning - mjerenje: medijana vremena [µs] i memorije [B] po pozivu, verzije se mjere naizmjenicno u svakom krugu.
    [TestMethod]
    [TestCategory("VVS2HanaBenchmark")]
    public async Task ResetPasswordVerzije_TriScenarija_IzmjeriVrijemeIMemoriju()
    {
        var verzije = typeof(AccountController).GetMethods(BindingFlags.Public | BindingFlags.Instance)
            .Where(m => m.Name.StartsWith("ResetPassword")
                        && m.GetParameters().Length == 1
                        && m.GetParameters()[0].ParameterType == typeof(ResetPasswordViewModel))
            .OrderBy(m => m.Name.Length).ThenBy(m => m.Name)
            .ToList();

        var scenariji = new (string Naziv, string Token, IdentityResult Rezultat)[]
        {
            ("Uspjeh", IspravanToken, IdentityResult.Success),
            ("Neispravan token", NeispravanToken, IdentityResult.Success),
            ("10 gresaka", IspravanToken, DesetGresaka),
        };

        TestContext.WriteLine($"{Krugovi} krugova x {Iteracije} poziva, medijana po pozivu");
        foreach (var scenarij in scenariji)
        {
            var pozivi = new List<Func<Task<IActionResult>>>();
            foreach (var verzija in verzije)
            {
                var userManager = new FakeUserManager
                {
                    KorisnikZaVratiti = new RegisteredUser { Email = "hana@test.ba" },
                    RezultatReseta = scenarij.Rezultat
                };
                var controller = new AccountController(null!, userManager, null!, null!);
                var model = new ResetPasswordViewModel { Email = "hana@test.ba", Token = scenarij.Token, Password = "NovaLozinka1!" };
                Func<Task<IActionResult>> poziv = () =>
                {
                    controller.ModelState.Clear();
                    return (Task<IActionResult>)verzija.Invoke(controller, new object[] { model })!;
                };
                for (int i = 0; i < Zagrijavanje; i++) await poziv();
                pozivi.Add(poziv);
            }

            var vremena = verzije.Select(_ => new List<double>()).ToList();
            var memorije = verzije.Select(_ => new List<double>()).ToList();
            for (int krug = 0; krug < Krugovi; krug++)
            {
                for (int v = 0; v < verzije.Count; v++)
                {
                    GC.Collect();
                    GC.WaitForPendingFinalizers();
                    GC.Collect();
                    long memPrije = GC.GetTotalAllocatedBytes(precise: true);
                    var sw = Stopwatch.StartNew();
                    for (int i = 0; i < Iteracije; i++) await pozivi[v]();
                    sw.Stop();
                    long memPoslije = GC.GetTotalAllocatedBytes(precise: true);
                    vremena[v].Add(sw.Elapsed.TotalMilliseconds * 1000.0 / Iteracije);
                    memorije[v].Add((double)(memPoslije - memPrije) / Iteracije);
                }
            }

            TestContext.WriteLine($"--- Scenarij: {scenarij.Naziv} ---");
            for (int v = 0; v < verzije.Count; v++)
            {
                TestContext.WriteLine($"{verzije[v].Name,-16} vrijeme: {Medijana(vremena[v]),8:F2} µs/poziv   memorija: {Medijana(memorije[v]),8:F0} B/poziv");
            }
        }
    }

    private static double Medijana(List<double> vrijednosti)
    {
        var sortirano = vrijednosti.OrderBy(x => x).ToList();
        return sortirano[sortirano.Count / 2];
    }
}
