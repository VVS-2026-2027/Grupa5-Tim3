using gosarajevovol3.Controllers;

namespace gosarajevovol3.Tests.Projekat2.Dzevad;

[TestClass]
public class HaversineRutaWhiteBoxTests
{
    private const double LatA = 43.8568075;
    private const double LonA = 18.4207024;
    private const double LatB = 43.8668075;
    private const double LonB = 18.4207024;

    private static List<(double Lat, double Lon)> Tacke(params (double Lat, double Lon)[] tacke)
        => new(tacke);

    // White box: put P1, branch. Uslov tacke == null je true (MC/DC par za ||).
    // Petlja se ne izvršava. Očekivano: 0.
    [TestMethod]
    [TestCategory("VVS2WhiteBox")]
    public void HaversineRuta_NullLista_Vraca0()
    {
        double zbir = SmartPlannerController.HaversineRuta(null!, 0);

        Assert.AreEqual(0, zbir, 0.001);
    }

    // White box: put P2, loop 0. Uslov Count < 2 je true, tacke == null je false.
    // Očekivano: 0.
    [TestMethod]
    [TestCategory("VVS2WhiteBox")]
    public void HaversineRuta_JednaTacka_Vraca0()
    {
        var tacke = Tacke((43.85, 18.42));

        double zbir = SmartPlannerController.HaversineRuta(tacke, 0);

        Assert.AreEqual(0, zbir, 0.001);
    }

    // White box: put P3, statement + branch. Oba ulazna uslova su false, širine i dužine su u opsegu,
    // maxSegment > 0 je false, d > 0 je true. d se definiše i dodaje u ukupno (data flow).
    // Očekivano: ista dužina kao Haversine.
    [TestMethod]
    [TestCategory("VVS2WhiteBox")]
    public void HaversineRuta_JedanIspravanSegmentBezLimita_JednakJeHaversine()
    {
        double ocekivano = SmartPlannerController.Haversine(LatA, LonA, LatB, LonB);

        double zbir = SmartPlannerController.HaversineRuta(Tacke((LatA, LonA), (LatB, LonB)), 0);

        Assert.AreEqual(ocekivano, zbir, 0.001);
    }

    // White box: put P4, condition. Abs(lat1) > 90 je true, drugi dio || se ne gleda.
    // Continue, formula se ne računa. Očekivano: 0.
    [TestMethod]
    [TestCategory("VVS2WhiteBox")]
    public void HaversineRuta_PrvaSirinaVanOpsega_PreskaceSegment()
    {
        double zbir = SmartPlannerController.HaversineRuta(Tacke((91, 18), (43, 18)), 0);

        Assert.AreEqual(0, zbir, 0.001);
    }

    // White box: put P5, condition / MC/DC. Abs(lat1) > 90 je false, Abs(lat2) > 90 je true.
    // Očekivano: 0.
    [TestMethod]
    [TestCategory("VVS2WhiteBox")]
    public void HaversineRuta_DrugaSirinaVanOpsega_PreskaceSegment()
    {
        double zbir = SmartPlannerController.HaversineRuta(Tacke((43, 18), (-91, 18)), 0);

        Assert.AreEqual(0, zbir, 0.001);
    }

    // White box: put P6, condition. Širine prolaze, Abs(lon1) > 180 je true.
    // Očekivano: 0.
    [TestMethod]
    [TestCategory("VVS2WhiteBox")]
    public void HaversineRuta_PrvaDuzinaVanOpsega_PreskaceSegment()
    {
        double zbir = SmartPlannerController.HaversineRuta(Tacke((43, 181), (43.01, 18)), 0);

        Assert.AreEqual(0, zbir, 0.001);
    }

    // White box: put P7, condition / MC/DC. Abs(lon1) > 180 je false, Abs(lon2) > 180 je true.
    // Očekivano: 0.
    [TestMethod]
    [TestCategory("VVS2WhiteBox")]
    public void HaversineRuta_DrugaDuzinaVanOpsega_PreskaceSegment()
    {
        double zbir = SmartPlannerController.HaversineRuta(Tacke((43, 18), (43.01, -181)), 0);

        Assert.AreEqual(0, zbir, 0.001);
    }

    // White box: put P8, MC/DC za &&. maxSegment > 0 je true i d > max je true.
    // d se samo poredi, u zbir ide limit (data flow). Očekivano: 100.
    [TestMethod]
    [TestCategory("VVS2WhiteBox")]
    public void HaversineRuta_SegmentDuziOdLimita_UZbirIdeSamoLimit()
    {
        double zbir = SmartPlannerController.HaversineRuta(Tacke((LatA, LonA), (LatB, LonB)), 100);

        Assert.AreEqual(100, zbir, 0.001);
    }

    // White box: put P9, MC/DC za &&. maxSegment > 0 je true, d > max je false.
    // Očekivano: puna dužina.
    [TestMethod]
    [TestCategory("VVS2WhiteBox")]
    public void HaversineRuta_SegmentKraciOdLimita_DodajePunuDuzinu()
    {
        double ocekivano = SmartPlannerController.Haversine(LatA, LonA, LatB, LonB);

        double zbir = SmartPlannerController.HaversineRuta(Tacke((LatA, LonA), (LatB, LonB)), 5000);

        Assert.AreEqual(ocekivano, zbir, 0.001);
    }

    // White box: put P10, branch else if (d > 0) je false. d je 0 i ne ulazi u zbir (data flow).
    // Očekivano: 0.
    [TestMethod]
    [TestCategory("VVS2WhiteBox")]
    public void HaversineRuta_IsteKoordinate_NeDodajeNista()
    {
        double zbir = SmartPlannerController.HaversineRuta(Tacke((43.85, 18.42), (43.85, 18.42)), 0);

        Assert.AreEqual(0, zbir, 0.001);
    }

    // White box: put P11, loop 2. Prva iteracija continue, druga dodaje d.
    // Očekivano: dužina samo drugog segmenta.
    [TestMethod]
    [TestCategory("VVS2WhiteBox")]
    public void HaversineRuta_PrviSegmentNevazeciDrugiUlaziUZbir()
    {
        var tacke = Tacke((91, LonA), (LatA, LonA), (LatB, LonB));
        double ocekivano = SmartPlannerController.Haversine(LatA, LonA, LatB, LonB);

        double zbir = SmartPlannerController.HaversineRuta(tacke, 0);

        Assert.AreEqual(ocekivano, zbir, 0.001);
    }

    // White box: loop, tipičan broj prolaza (4 segmenta, 5 tačaka).
    // Očekivano: četiri puta dužina jednog koraka od 0.01 stepena širine.
    [TestMethod]
    [TestCategory("VVS2WhiteBox")]
    public void HaversineRuta_PetTacaka_ZbirJeCetiriSegmenta()
    {
        var tacke = new List<(double Lat, double Lon)>();
        for (int i = 0; i < 5; i++)
            tacke.Add((43.85 + i * 0.01, 18.42));

        double jedan = SmartPlannerController.Haversine(43.85, 18.42, 43.86, 18.42);

        double zbir = SmartPlannerController.HaversineRuta(tacke, 0);

        Assert.AreEqual(4 * jedan, zbir, 0.01);
    }
}
