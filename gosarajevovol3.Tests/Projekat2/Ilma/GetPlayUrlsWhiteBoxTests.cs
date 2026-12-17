using System.Net;
using gosarajevovol3.Services.Scrapers;
using gosarajevovol3.Tests.Helpers;

namespace gosarajevovol3.Tests.Projekat2.Ilma;

// White-box testovi za NPSScraper.GetPlayUrls().
// Cvorovi CFG-a: 1 lista | 2 ucitavanje i parsiranje | 3 linkNodes != null | 4 foreach | 5 href = Trim()
// 6 StartsWith("/") | 7 dopuna domene | 8 c1 | 9 c2 | 10 c3 | 11 Add | 12 catch | 13 return
[TestClass]
public class GetPlayUrlsWhiteBoxTests
{
    private const string RepertoarUrl = "nps.ba/repertoar";

    private FakeHttpMessageHandler _handler = null!;
    private NPSScraper _scraper = null!;

    [TestInitialize]
    public void Setup()
    {
        _handler = new FakeHttpMessageHandler();
        _scraper = new NPSScraper(new HttpClient(_handler));
    }

    private static string Repertoar(params string[] hrefs)
    {
        return "<html><body>" + string.Concat(hrefs.Select(h => $"<a href='{h}'>predstava</a>")) + "</body></html>";
    }

    // Statement + Branch (cvor 3 = F), put P1: 1-2-3-13. Stranica nema linkova na predstave.
    [TestMethod]
    [TestCategory("VVS2IlmaWhiteBox")]
    public async Task GetPlayUrls_StranicaBezLinkovaNaPredstave_VracaPraznuListu()
    {
        _handler.AddResponse(RepertoarUrl, "<html><body><a href='/o-nama'>O nama</a></body></html>");

        var urls = await _scraper.GetPlayUrls();

        Assert.AreEqual(0, urls.Count);
    }

    // Statement + Condition (c1, c2, c3 = T) + MCDC (T,T,T), put P2. Jedan relativni link se dopunjava domenom.
    [TestMethod]
    [TestCategory("VVS2IlmaWhiteBox")]
    public async Task GetPlayUrls_JedanRelativniLink_VracaPunuAdresu()
    {
        _handler.AddResponse(RepertoarUrl, Repertoar("/repertoar/hasanaginica"));

        var urls = await _scraper.GetPlayUrls();

        CollectionAssert.AreEqual(new[] { "https://nps.ba/repertoar/hasanaginica" }, urls);
    }

    // Branch (cvor 6 = F), put P3. Apsolutni link ostaje nepromijenjen.
    [TestMethod]
    [TestCategory("VVS2IlmaWhiteBox")]
    public async Task GetPlayUrls_JedanApsolutniLink_VracaIstuAdresu()
    {
        _handler.AddResponse(RepertoarUrl, Repertoar("https://nps.ba/repertoar/ero"));

        var urls = await _scraper.GetPlayUrls();

        CollectionAssert.AreEqual(new[] { "https://nps.ba/repertoar/ero" }, urls);
    }

    // Branch (odluka = F) + Condition (c2 = F) + MCDC (T,F,-), put P5. Link na sam repertoar se ne dodaje.
    [TestMethod]
    [TestCategory("VVS2IlmaWhiteBox")]
    public async Task GetPlayUrls_RelativniLinkNaSamRepertoar_NijeUListi()
    {
        _handler.AddResponse(RepertoarUrl, Repertoar("/repertoar/"));

        var urls = await _scraper.GetPlayUrls();

        Assert.AreEqual(0, urls.Count);
    }

    // Condition (c3 = F) + MCDC (T,T,F), put P6. Duplikat se dodaje samo jednom.
    [TestMethod]
    [TestCategory("VVS2IlmaWhiteBox")]
    public async Task GetPlayUrls_DupliRelativniLink_DodajeSeSamoJednom()
    {
        _handler.AddResponse(RepertoarUrl, Repertoar("/repertoar/hasanaginica", "/repertoar/hasanaginica"));

        var urls = await _scraper.GetPlayUrls();

        CollectionAssert.AreEqual(new[] { "https://nps.ba/repertoar/hasanaginica" }, urls);
    }

    // Path (put P7) + Loop (2 prolaza). Relativni pa apsolutni link, redoslijed ostaje isti.
    [TestMethod]
    [TestCategory("VVS2IlmaWhiteBox")]
    public async Task GetPlayUrls_RelativniIApsolutniLink_VracaObaURedoslijedu()
    {
        _handler.AddResponse(RepertoarUrl, Repertoar("/repertoar/hasanaginica", "https://nps.ba/repertoar/ero"));

        var urls = await _scraper.GetPlayUrls();

        CollectionAssert.AreEqual(
            new[] { "https://nps.ba/repertoar/hasanaginica", "https://nps.ba/repertoar/ero" },
            urls);
    }

    // Statement (catch blok), put izuzetka 1-2-12-13. Server vraca gresku 500.
    [TestMethod]
    [TestCategory("VVS2IlmaWhiteBox")]
    public async Task GetPlayUrls_ServerVracaGresku_VracaPraznuListu()
    {
        _handler.AddResponse(RepertoarUrl, string.Empty, HttpStatusCode.InternalServerError);

        var urls = await _scraper.GetPlayUrls();

        Assert.AreEqual(0, urls.Count);
    }

    // Condition - pokusaj c1 = F sa jednim href atributom: XPath ne odabere link, izvrsava se put P1.
    [TestMethod]
    [TestCategory("VVS2IlmaWhiteBox")]
    public async Task GetPlayUrls_LinkBezZavrsneKoseCrte_XPathGaNeOdabire()
    {
        _handler.AddResponse(RepertoarUrl, Repertoar("https://nps.ba/repertoar"));

        var urls = await _scraper.GetPlayUrls();

        Assert.AreEqual(0, urls.Count);
    }

    // Condition (c1 = F) + MCDC (F,-,-), put P4. Dva href atributa: XPath gleda prvi, GetAttributeValue vraca zadnji.
    [TestMethod]
    [TestCategory("VVS2IlmaWhiteBox")]
    public async Task GetPlayUrls_DvaHrefAtributaZadnjiJeRepertoarBezKoseCrte_NijeUListi()
    {
        _handler.AddResponse(RepertoarUrl, "<html><body><a href='/repertoar/hasanaginica' href='/repertoar'>x</a></body></html>");

        var urls = await _scraper.GetPlayUrls();

        Assert.AreEqual(0, urls.Count);
    }

    // Loop - m prolaza (m = 5). Pet razlicitih predstava.
    [TestMethod]
    [TestCategory("VVS2IlmaWhiteBox")]
    public async Task GetPlayUrls_PetRazlicitihPredstava_VracaPetAdresa()
    {
        _handler.AddResponse(RepertoarUrl, Repertoar(
            "/repertoar/a", "/repertoar/b", "/repertoar/c", "/repertoar/d", "/repertoar/e"));

        var urls = await _scraper.GetPlayUrls();

        Assert.AreEqual(5, urls.Count);
    }

    // Loop - velik broj prolaza (600 linkova, 200 predstava po 3 linka).
    [TestMethod]
    [TestCategory("VVS2IlmaWhiteBox")]
    public async Task GetPlayUrls_600LinkovaNa200Predstava_Vraca200Adresa()
    {
        var hrefs = Enumerable.Range(1, 200).SelectMany(i => Enumerable.Repeat($"/repertoar/predstava-{i}", 3)).ToArray();
        _handler.AddResponse(RepertoarUrl, Repertoar(hrefs));

        var urls = await _scraper.GetPlayUrls();

        Assert.AreEqual(200, urls.Count);
    }

    // Data flow - DU par (d5, u9): apsolutni link na sam repertoar, c2 = F.
    [TestMethod]
    [TestCategory("VVS2IlmaWhiteBox")]
    public async Task GetPlayUrls_ApsolutniLinkNaSamRepertoar_NijeUListi()
    {
        _handler.AddResponse(RepertoarUrl, Repertoar("https://nps.ba/repertoar/"));

        var urls = await _scraper.GetPlayUrls();

        Assert.AreEqual(0, urls.Count);
    }

    // Data flow - DU par (d5, u10): isti apsolutni link dva puta, c3 = F.
    [TestMethod]
    [TestCategory("VVS2IlmaWhiteBox")]
    public async Task GetPlayUrls_DupliApsolutniLink_DodajeSeSamoJednom()
    {
        _handler.AddResponse(RepertoarUrl, Repertoar("https://nps.ba/repertoar/ero", "https://nps.ba/repertoar/ero"));

        var urls = await _scraper.GetPlayUrls();

        CollectionAssert.AreEqual(new[] { "https://nps.ba/repertoar/ero" }, urls);
    }

    // Data flow - definicija d5 (Trim) pa d7 (dopuna domene) prije upotrebe u11. Razmaci oko adrese.
    [TestMethod]
    [TestCategory("VVS2IlmaWhiteBox")]
    public async Task GetPlayUrls_RelativniLinkSaRazmacima_VracaOcisenuPunuAdresu()
    {
        _handler.AddResponse(RepertoarUrl, Repertoar("  /repertoar/ero  "));

        var urls = await _scraper.GetPlayUrls();

        CollectionAssert.AreEqual(new[] { "https://nps.ba/repertoar/ero" }, urls);
    }

    // Data flow - d7 i d5 daju istu adresu, (d5, u10) = F. Relativni i apsolutni zapis iste predstave.
    [TestMethod]
    [TestCategory("VVS2IlmaWhiteBox")]
    public async Task GetPlayUrls_RelativniPaApsolutniZapisIstePredstave_VracaJednuAdresu()
    {
        _handler.AddResponse(RepertoarUrl, Repertoar("/repertoar/ero", "https://nps.ba/repertoar/ero"));

        var urls = await _scraper.GetPlayUrls();

        CollectionAssert.AreEqual(new[] { "https://nps.ba/repertoar/ero" }, urls);
    }
}