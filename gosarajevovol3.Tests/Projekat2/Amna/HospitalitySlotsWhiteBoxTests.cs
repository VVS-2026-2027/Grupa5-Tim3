using gosarajevovol3.Controllers;
using gosarajevovol3.ViewModels;

namespace gosarajevovol3.Tests.Projekat2.Amna;

[TestClass]
public class HospitalitySlotsWhiteBoxTests
{
    // Logika metode ne koristi bazu ni konfiguraciju: ovdje nisu potrebni mock objekti.
    private readonly SmartPlannerController _controller = new(null!, null!);

    private static SmartPlannerInputViewModel Input(int history, int nature, int culture, int food, int nightlife)
    {
        return new SmartPlannerInputViewModel
        {
            HistoryQ1 = history, HistoryQ2 = history,
            NatureQ1 = nature, NatureQ2 = nature,
            CultureQ1 = culture, CultureQ2 = culture,
            FoodQ1 = food, FoodQ2 = food,
            NightlifeQ1 = nightlife, NightlifeQ2 = nightlife
        };
    }

    // White box: statement + branch coverage; validni podaci, rezultat u sredini opsega (2).
    [TestMethod]
    [TestCategory("VVS2WhiteBox")]
    public void CalculateHospitalitySlots_SveOcjeneTri_VracaDvaMjesta()
    {
        var input = Input(3, 3, 3, 3, 3);
        Assert.AreEqual(2, _controller.CalculateHospitalitySlots(input));
    }

    // White box: branch / boundary coverage; visok udio ugostiteljstva aktivira gornju granicu (3).
    [TestMethod]
    [TestCategory("VVS2WhiteBox")]
    public void CalculateHospitalitySlots_HranaINocniZivotPet_VracaMaksimalnoTri()
    {
        var input = Input(1, 1, 1, 5, 5);
        Assert.AreEqual(3, _controller.CalculateHospitalitySlots(input));
    }

    // White box: boundary / data-flow; nizak udio ugostiteljstva daje minimum (1).
    [TestMethod]
    [TestCategory("VVS2WhiteBox")]
    public void CalculateHospitalitySlots_HranaINocniZivotJedan_VracaMinimalnoJedan()
    {
        var input = Input(5, 5, 5, 1, 1);
        Assert.AreEqual(1, _controller.CalculateHospitalitySlots(input));
    }

    // White box: condition coverage i MC/DC; score < 1 je true, score > 5 je false.
    [TestMethod]
    [TestCategory("VVS2WhiteBox")]
    public void CalculateHospitalitySlots_OcjenaNula_BacaArgumentOutOfRange()
    {
        var input = Input(0, 3, 3, 3, 3);
        Assert.ThrowsException<ArgumentOutOfRangeException>(
            () => _controller.CalculateHospitalitySlots(input));
    }

    // White box: condition coverage i MC/DC; score < 1 je false, score > 5 je true.
    [TestMethod]
    [TestCategory("VVS2WhiteBox")]
    public void CalculateHospitalitySlots_OcjenaSest_BacaArgumentOutOfRange()
    {
        var input = Input(3, 3, 3, 6, 3);
        Assert.ThrowsException<ArgumentOutOfRangeException>(
            () => _controller.CalculateHospitalitySlots(input));
    }

    // White box: MC/DC bazni par za prethodna dva testa; oba atomska uslova su false.
    [TestMethod]
    [TestCategory("VVS2WhiteBox")]
    public void CalculateHospitalitySlots_OcjeneUNormalnomRasponu_NeBacaIzuzetak()
    {
        var input = Input(3, 3, 3, 3, 3);
        int result = _controller.CalculateHospitalitySlots(input);
        Assert.AreEqual(2, result);
    }

    // White box: branch / loop / path; validacija pada na kasnoj iteraciji (peti element).
    [TestMethod]
    [TestCategory("VVS2WhiteBox")]
    public void CalculateHospitalitySlots_PetaOcjenaNevalidna_ValidacijaStizeDoKrajaPetlje()
    {
        var input = Input(3, 3, 3, 3, 0);
        Assert.ThrowsException<ArgumentOutOfRangeException>(
            () => _controller.CalculateHospitalitySlots(input));
    }

    // White box: branch / loop / path; validacija pada u prvoj iteraciji.
    [TestMethod]
    [TestCategory("VVS2WhiteBox")]
    public void CalculateHospitalitySlots_PrvaOcjenaNevalidna_ValidacijaOdmahPrestaje()
    {
        var input = Input(6, 3, 3, 3, 3);
        Assert.ThrowsException<ArgumentOutOfRangeException>(
            () => _controller.CalculateHospitalitySlots(input));
    }

    // White box: path / statement coverage; null argument se odbija prije petlje.
    [TestMethod]
    [TestCategory("VVS2WhiteBox")]
    public void CalculateHospitalitySlots_NullUlaz_BacaArgumentNullException()
    {
        Assert.ThrowsException<ArgumentNullException>(
            () => _controller.CalculateHospitalitySlots(null!));
    }

    // White box: path / boundary; testira razlicite kombinacije i odgovarajuce putanje.
    [DataTestMethod]
    [TestCategory("VVS2WhiteBox")]
    [DataRow(1, 1, 1, 1, 1, 2)]
    [DataRow(5, 5, 5, 1, 1, 1)]
    [DataRow(1, 1, 1, 5, 5, 3)]
    [DataRow(3, 3, 3, 3, 3, 2)]
    [DataRow(5, 4, 3, 4, 2, 2)]
    public void CalculateHospitalitySlots_Kombinacije_OcekivaniRezultat(
        int h, int n, int c, int f, int z, int expected)
    {
        var input = Input(h, n, c, f, z);
        Assert.AreEqual(expected, _controller.CalculateHospitalitySlots(input));
    }
}
