using System.Diagnostics;
using System.Net;
using System.Reflection;
using System.Text;
using gosarajevovol3.Services.Scrapers;

namespace gosarajevovol3.Tests.Projekat2.Ilma;

// Code tuning - mjerenje vremena izvrsavanja (Stopwatch) i alocirane memorije (GC.GetTotalAllocatedBytes)
// za sve verzije metode: GetPlayUrls, GetPlayUrls2, GetPlayUrls3, ... (pronalaze se automatski).
// Pokretati u Release konfiguraciji. Rezultat: Test Explorer -> Test Detail Summary -> Standard Output.
[TestClass]
public class GetPlayUrlsBenchmarkTests
{
    private const int BrojPredstava = 200;   // 3 linka po predstavi -> 600 linkova na stranici
    private const int Zagrijavanje = 200;    // pozivi prije mjerenja (JIT)
    private const int Iteracije = 500;       // poziva u jednom krugu mjerenja
    private const int Krugovi = 15;          // krugova po verziji, uzima se medijana

    public TestContext TestContext { get; set; } = null!;

    // Code tuning - mjerenje: medijana vremena [µs] i memorije [KB] po pozivu, verzije se mjere naizmjenicno u svakom krugu.
    [TestMethod]
    [TestCategory("VVS2IlmaBenchmark")]
    public async Task GetPlayUrlsVerzije_600Linkova_IzmjeriVrijemeIMemoriju()
    {
        string html = NapraviStranicuRepertoara();
        var verzije = typeof(NPSScraper).GetMethods(BindingFlags.Public | BindingFlags.Instance)
            .Where(m => m.Name.StartsWith("GetPlayUrls") && m.GetParameters().Length == 0)
            .OrderBy(m => m.Name.Length).ThenBy(m => m.Name)
            .ToList();

        var pozivi = new List<Func<Task<List<string>>>>();
        foreach (var verzija in verzije)
        {
            var scraper = new NPSScraper(new HttpClient(new StatickiHandler(html)));
            Func<Task<List<string>>> poziv = () => (Task<List<string>>)verzija.Invoke(scraper, null)!;
            Assert.AreEqual(BrojPredstava, (await poziv()).Count, verzija.Name);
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
                memorije[v].Add((memPoslije - memPrije) / 1024.0 / Iteracije);
            }
        }

        TestContext.WriteLine($"Stranica: {html.Length / 1024} KB, {BrojPredstava * 3} linkova; {Krugovi} krugova x {Iteracije} poziva, medijana");
        for (int v = 0; v < verzije.Count; v++)
        {
            TestContext.WriteLine($"{verzije[v].Name,-14} vrijeme: {Medijana(vremena[v]),8:F1} µs/poziv   memorija: {Medijana(memorije[v]),8:F1} KB/poziv");
        }
    }

    private static double Medijana(List<double> vrijednosti)
    {
        var sortirano = vrijednosti.OrderBy(x => x).ToList();
        return sortirano[sortirano.Count / 2];
    }

    // Stranica slicna nps.ba/repertoar: meni, linkovi na repertoar i po 3 linka za svaku predstavu.
    private static string NapraviStranicuRepertoara()
    {
        var sb = new StringBuilder("<html><head><title>Repertoar</title></head><body><nav>");
        foreach (var stavka in new[] { "/", "/o-nama", "/drama", "/opera", "/balet", "/kontakt", "/repertoar/", "https://nps.ba/repertoar/" })
        {
            sb.Append($"<a href='{stavka}'>meni</a>");
        }
        sb.Append("</nav><main>");
        for (int i = 1; i <= BrojPredstava; i++)
        {
            sb.Append("<div class='predstava'>")
              .Append($"<a href='/repertoar/predstava-{i}'><img src='/storage/performance/p{i}.jpg'></a>")
              .Append($"<h3><a href=' /repertoar/predstava-{i} '>Predstava {i}</a></h3>")
              .Append($"<p>Opis predstave broj {i}. Trajanje 90 min.</p>")
              .Append($"<a href='https://nps.ba/repertoar/predstava-{i}'>Kupi ulaznicu</a>")
              .Append("</div>");
        }
        sb.Append("</main><footer><a href='/impressum'>Impressum</a></footer></body></html>");
        return sb.ToString();
    }

    // Zamjenski HTTP handler: na svaki zahtjev vraca istu HTML stranicu, bez interneta.
    private sealed class StatickiHandler : HttpMessageHandler
    {
        private readonly string _html;

        public StatickiHandler(string html)
        {
            _html = html;
        }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(_html) });
        }
    }
}