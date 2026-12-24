using gosarajevovol3.Controllers;

namespace gosarajevovol3.Tests.Projekat2.Dzevad;

[TestClass]
public class HaversineRutaRefactoringTests
{
    private const double LatA = 43.8568075;
    private const double LonA = 18.4207024;
    private const double LatB = 43.8668075;
    private const double LonB = 18.4207024;

    private static List<(double Lat, double Lon)> Tacke(params (double Lat, double Lon)[] tacke)
        => new(tacke);

    private static (double[] Lat, double[] Lon) UNizove(List<(double Lat, double Lon)> tacke)
    {
        var lat = new double[tacke.Count];
        var lon = new double[tacke.Count];
        for (int i = 0; i < tacke.Count; i++)
        {
            lat[i] = tacke[i].Lat;
            lon[i] = tacke[i].Lon;
        }
        return (lat, lon);
    }

    // Regresija: refaktorisana metoda mora dati isti rezultat kao HaversineRuta4.
    [TestMethod]
    [TestCategory("VVS2Refactoring")]
    public void HaversineRutaRefactored_IstiUlazi_IstiRezultatKaoRuta4()
    {
        var slucajevi = new List<(List<(double Lat, double Lon)> Tacke, double Limit)>
        {
            (Tacke((43.85, 18.42)), 0),
            (Tacke((LatA, LonA), (LatB, LonB)), 0),
            (Tacke((91, 18), (43, 18)), 0),
            (Tacke((43, 18), (-91, 18)), 0),
            (Tacke((43, 181), (43.01, 18)), 0),
            (Tacke((43, 18), (43.01, -181)), 0),
            (Tacke((LatA, LonA), (LatB, LonB)), 100),
            (Tacke((LatA, LonA), (LatB, LonB)), 5000),
            (Tacke((43.85, 18.42), (43.85, 18.42)), 0),
            (Tacke((91, LonA), (LatA, LonA), (LatB, LonB)), 0)
        };

        foreach (var slucaj in slucajevi)
        {
            var (lat, lon) = UNizove(slucaj.Tacke);
            double ruta4 = SmartPlannerController.HaversineRuta4(lat, lon, slucaj.Limit);
            double refaktorisana = SmartPlannerController.HaversineRutaRefactored(lat, lon, slucaj.Limit);
            Assert.AreEqual(ruta4, refaktorisana, 0.001);
        }
    }

    // Regresija: null niz i razlicite duzine i dalje vracaju 0.
    [TestMethod]
    [TestCategory("VVS2Refactoring")]
    public void HaversineRutaRefactored_NullIliRazliciteDuzine_Vraca0()
    {
        Assert.AreEqual(0, SmartPlannerController.HaversineRutaRefactored(null!, new double[] { 18 }, 0), 0.001);
        Assert.AreEqual(0, SmartPlannerController.HaversineRutaRefactored(new double[] { 43, 44 }, new double[] { 18 }, 0), 0.001);
    }

    // Regresija: ruta duza od 2048 tacaka i dalje daje isti zbir kao HaversineRuta4.
    [TestMethod]
    [TestCategory("VVS2Refactoring")]
    public void HaversineRutaRefactored_DugaRuta_IstiRezultatKaoRuta4()
    {
        const int n = 2050;
        var lat = new double[n];
        var lon = new double[n];
        for (int i = 0; i < n; i++)
        {
            lat[i] = 43.80 + (i % 80) * 0.01;
            lon[i] = 18.30 + (i % 50) * 0.01;
        }

        double ruta4 = SmartPlannerController.HaversineRuta4(lat, lon, 1000);
        double refaktorisana = SmartPlannerController.HaversineRutaRefactored(lat, lon, 1000);
        Assert.AreEqual(ruta4, refaktorisana, 0.001);
    }
}
