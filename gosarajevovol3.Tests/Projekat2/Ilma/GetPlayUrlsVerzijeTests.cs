using System.Net;
using System.Reflection;
using gosarajevovol3.Services.Scrapers;
using gosarajevovol3.Tests.Helpers;

namespace gosarajevovol3.Tests.Projekat2.Ilma;

/// <summary>
/// VVS projekat II - regresijski testovi za code tuning i refaktoring (Ilma Imsirovic).
/// Svi slucajevi iz white-box testiranja izvrsavaju se nad SVIM verzijama metode
/// (GetPlayUrls, GetPlayUrls2, GetPlayUrls3, ...), cime se dokazuje da tuning i refaktoring
/// ne mijenjaju ponasanje metode. Verzije se pronalaze automatski (refleksijom).
/// </summary>
[TestClass]
public class GetPlayUrlsVerzijeTests
{
    private static readonly (string Opis, string[] Hrefs, string[] Ocekivano)[] Slucajevi =
    {
        ("bez linkova na predstave", new[] { "/o-nama" }, Array.Empty<string>()),
        ("jedan relativni link", new[] { "/repertoar/hasanaginica" }, new[] { "https://nps.ba/repertoar/hasanaginica" }),
        ("jedan apsolutni link", new[] { "https://nps.ba/repertoar/ero" }, new[] { "https://nps.ba/repertoar/ero" }),
        ("relativni link na repertoar", new[] { "/repertoar/" }, Array.Empty<string>()),
        ("apsolutni link na repertoar", new[] { "https://nps.ba/repertoar/" }, Array.Empty<string>()),
        ("link bez zavrsne kose crte", new[] { "https://nps.ba/repertoar" }, Array.Empty<string>()),
        ("dupli relativni link", new[] { "/repertoar/h", "/repertoar/h" }, new[] { "https://nps.ba/repertoar/h" }),
        ("dupli apsolutni link", new[] { "https://nps.ba/repertoar/e", "https://nps.ba/repertoar/e" }, new[] { "https://nps.ba/repertoar/e" }),
        ("relativni pa apsolutni ista predstava", new[] { "/repertoar/e", "https://nps.ba/repertoar/e" }, new[] { "https://nps.ba/repertoar/e" }),
        ("relativni i apsolutni razlicite", new[] { "/repertoar/h", "https://nps.ba/repertoar/e" }, new[] { "https://nps.ba/repertoar/h", "https://nps.ba/repertoar/e" }),
        ("link sa razmacima", new[] { "  /repertoar/ero  " }, new[] { "https://nps.ba/repertoar/ero" }),
        // Dva href atributa (nevalidan HTML): filter (XPath) gleda prvi, a adresa se cita iz zadnjeg (GetAttributeValue).
        // Navodnik unutar stringa zatvara prvi atribut, pa nastaje <a href='prvi' href='drugi'>.
        ("dva href - zadnji je repertoar bez kose crte", new[] { "/repertoar/h' href='/repertoar" }, Array.Empty<string>()),
        ("dva href - prvi nije predstava", new[] { "/o-nama' href='/repertoar/drugi" }, Array.Empty<string>()),
        ("dva href - prvi je predstava, zadnji druga predstava", new[] { "/repertoar/h' href='/repertoar/drugi" }, new[] { "https://nps.ba/repertoar/drugi" }),
        ("mjesavina menija i predstava", new[] { "/", "/repertoar/", "/repertoar/a", "/kontakt", "https://nps.ba/repertoar/a", "/repertoar/b" },
            new[] { "https://nps.ba/repertoar/a", "https://nps.ba/repertoar/b" }),
    };

    private static IEnumerable<string> Verzije => typeof(NPSScraper).GetMethods(BindingFlags.Public | BindingFlags.Instance)
        .Where(m => m.Name.StartsWith("GetPlayUrls") && m.GetParameters().Length == 0)
        .Select(m => m.Name);

    public static IEnumerable<object[]> VerzijeISlucajevi =>
        Verzije.SelectMany(v => Slucajevi.Select(s => new object[] { v, s.Opis, s.Hrefs, s.Ocekivano }));

    public static IEnumerable<object[]> SveVerzije => Verzije.Select(v => new object[] { v });

    private static Task<List<string>> Pozovi(string verzija, FakeHttpMessageHandler handler)
    {
        var scraper = new NPSScraper(new HttpClient(handler));
        return (Task<List<string>>)typeof(NPSScraper).GetMethod(verzija)!.Invoke(scraper, null)!;
    }

    // Regresija (code tuning / refaktoring): svaka verzija za isti HTML vraca iste adrese u istom redoslijedu kao originalna metoda.
    [TestMethod]
    [TestCategory("VVS2IlmaRegresija")]
    [DynamicData(nameof(VerzijeISlucajevi))]
    public async Task GetPlayUrlsVerzija_IstiHtml_IstiRezultatKaoOriginal(string verzija, string opis, string[] hrefs, string[] ocekivano)
    {
        var handler = new FakeHttpMessageHandler()
            .AddResponse("nps.ba/repertoar", "<html><body>" + string.Concat(hrefs.Select(h => $"<a href='{h}'>x</a>")) + "</body></html>");

        var urls = await Pozovi(verzija, handler);

        CollectionAssert.AreEqual(ocekivano, urls, $"{verzija}: {opis}");
    }

    // Regresija (tuning/refaktoring): catch grana - svaka verzija vraca praznu listu kada server vrati gresku.
    [TestMethod]
    [TestCategory("VVS2IlmaRegresija")]
    [DynamicData(nameof(SveVerzije))]
    public async Task GetPlayUrlsVerzija_ServerVracaGresku_VracaPraznuListu(string verzija)
    {
        var handler = new FakeHttpMessageHandler().AddResponse("nps.ba/repertoar", string.Empty, HttpStatusCode.InternalServerError);

        var urls = await Pozovi(verzija, handler);

        Assert.AreEqual(0, urls.Count, verzija);
    }
}