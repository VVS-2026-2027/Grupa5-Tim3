using System.Net;
using gosarajevovol3.Services.Scrapers;
using gosarajevovol3.Tests.Helpers;

namespace gosarajevovol3.Tests.Projekat2.Ilma;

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

    // Pomocna metoda: HTML stranica repertoara sa zadanim href vrijednostima linkova.
    private static string Repertoar(params string[] hrefs)
    {
        return "<html><body>" + string.Concat(hrefs.Select(h => $"<a href='{h}'>predstava</a>")) + "</body></html>";
    }

    [TestMethod]
    [TestCategory("VVS2IlmaWhiteBox")]
    public async Task GetPlayUrls_StranicaBezLinkovaNaPredstave_VracaPraznuListu()
    {
        _handler.AddResponse(RepertoarUrl, "<html><body><a href='/o-nama'>O nama</a></body></html>");

        var urls = await _scraper.GetPlayUrls();

        Assert.AreEqual(0, urls.Count);
    }

    [TestMethod]
    [TestCategory("VVS2IlmaWhiteBox")]
    public async Task GetPlayUrls_JedanRelativniLink_VracaPunuAdresu()
    {
        _handler.AddResponse(RepertoarUrl, Repertoar("/repertoar/hasanaginica"));

        var urls = await _scraper.GetPlayUrls();

        CollectionAssert.AreEqual(new[] { "https://nps.ba/repertoar/hasanaginica" }, urls);
    }

    [TestMethod]
    [TestCategory("VVS2IlmaWhiteBox")]
    public async Task GetPlayUrls_JedanApsolutniLink_VracaIstuAdresu()
    {
        _handler.AddResponse(RepertoarUrl, Repertoar("https://nps.ba/repertoar/ero"));

        var urls = await _scraper.GetPlayUrls();

        CollectionAssert.AreEqual(new[] { "https://nps.ba/repertoar/ero" }, urls);
    }

    [TestMethod]
    [TestCategory("VVS2IlmaWhiteBox")]
    public async Task GetPlayUrls_RelativniLinkNaSamRepertoar_NijeUListi()
    {
        _handler.AddResponse(RepertoarUrl, Repertoar("/repertoar/"));

        var urls = await _scraper.GetPlayUrls();

        Assert.AreEqual(0, urls.Count);
    }


    [TestMethod]
    [TestCategory("VVS2IlmaWhiteBox")]
    public async Task GetPlayUrls_DupliRelativniLink_DodajeSeSamoJednom()
    {
        _handler.AddResponse(RepertoarUrl, Repertoar("/repertoar/hasanaginica", "/repertoar/hasanaginica"));

        var urls = await _scraper.GetPlayUrls();

        CollectionAssert.AreEqual(new[] { "https://nps.ba/repertoar/hasanaginica" }, urls);
    }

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

    [TestMethod]
    [TestCategory("VVS2IlmaWhiteBox")]
    public async Task GetPlayUrls_ServerVracaGresku_VracaPraznuListu()
    {
        _handler.AddResponse(RepertoarUrl, string.Empty, HttpStatusCode.InternalServerError);

        var urls = await _scraper.GetPlayUrls();

        Assert.AreEqual(0, urls.Count);
    }



    [TestMethod]
    [TestCategory("VVS2IlmaWhiteBox")]
    public async Task GetPlayUrls_LinkBezZavrsneKoseCrte_XPathGaNeOdabire()
    {
        _handler.AddResponse(RepertoarUrl, Repertoar("https://nps.ba/repertoar"));

        var urls = await _scraper.GetPlayUrls();

        Assert.AreEqual(0, urls.Count);
    }

    [TestMethod]
    [TestCategory("VVS2IlmaWhiteBox")]
    public async Task GetPlayUrls_DvaHrefAtributaZadnjiJeRepertoarBezKoseCrte_NijeUListi()
    {
        _handler.AddResponse(RepertoarUrl, "<html><body><a href='/repertoar/hasanaginica' href='/repertoar'>x</a></body></html>");

        var urls = await _scraper.GetPlayUrls();

        Assert.AreEqual(0, urls.Count);
    }

    [TestMethod]
    [TestCategory("VVS2IlmaWhiteBox")]
    public async Task GetPlayUrls_PetRazlicitihPredstava_VracaPetAdresa()
    {
        _handler.AddResponse(RepertoarUrl, Repertoar(
            "/repertoar/a", "/repertoar/b", "/repertoar/c", "/repertoar/d", "/repertoar/e"));

        var urls = await _scraper.GetPlayUrls();

        Assert.AreEqual(5, urls.Count);
    }

    [TestMethod]
    [TestCategory("VVS2IlmaWhiteBox")]
    public async Task GetPlayUrls_600LinkovaNa200Predstava_Vraca200Adresa()
    {
        var hrefs = Enumerable.Range(1, 200).SelectMany(i => Enumerable.Repeat($"/repertoar/predstava-{i}", 3)).ToArray();
        _handler.AddResponse(RepertoarUrl, Repertoar(hrefs));

        var urls = await _scraper.GetPlayUrls();

        Assert.AreEqual(200, urls.Count);
    }

  
    [TestMethod]
    [TestCategory("VVS2IlmaWhiteBox")]
    public async Task GetPlayUrls_ApsolutniLinkNaSamRepertoar_NijeUListi()
    {
        _handler.AddResponse(RepertoarUrl, Repertoar("https://nps.ba/repertoar/"));

        var urls = await _scraper.GetPlayUrls();

        Assert.AreEqual(0, urls.Count);
    }


    [TestMethod]
    [TestCategory("VVS2IlmaWhiteBox")]
    public async Task GetPlayUrls_DupliApsolutniLink_DodajeSeSamoJednom()
    {
        _handler.AddResponse(RepertoarUrl, Repertoar("https://nps.ba/repertoar/ero", "https://nps.ba/repertoar/ero"));

        var urls = await _scraper.GetPlayUrls();

        CollectionAssert.AreEqual(new[] { "https://nps.ba/repertoar/ero" }, urls);
    }


    [TestMethod]
    [TestCategory("VVS2IlmaWhiteBox")]
    public async Task GetPlayUrls_RelativniLinkSaRazmacima_VracaOcisenuPunuAdresu()
    {
        _handler.AddResponse(RepertoarUrl, Repertoar("  /repertoar/ero  "));

        var urls = await _scraper.GetPlayUrls();

        CollectionAssert.AreEqual(new[] { "https://nps.ba/repertoar/ero" }, urls);
    }

    [TestMethod]
    [TestCategory("VVS2IlmaWhiteBox")]
    public async Task GetPlayUrls_RelativniPaApsolutniZapisIstePredstave_VracaJednuAdresu()
    {
        _handler.AddResponse(RepertoarUrl, Repertoar("/repertoar/ero", "https://nps.ba/repertoar/ero"));

        var urls = await _scraper.GetPlayUrls();

        CollectionAssert.AreEqual(new[] { "https://nps.ba/repertoar/ero" }, urls);
    }
}