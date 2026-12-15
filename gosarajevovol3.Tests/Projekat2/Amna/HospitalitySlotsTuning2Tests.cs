using gosarajevovol3.Controllers;
using gosarajevovol3.ViewModels;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace gosarajevovol3.Tests.Projekat2.Amna;

[TestClass]
public class HospitalitySlotsTuning2Tests
{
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

    // Tuning 2: za svih 5^5 = 3125 dozvoljenih kombinacija
    // uporediti rezultat originalne metode i obje optimizacije.
    [TestMethod]
    [TestCategory("VVS2Tuning2")]
    public void Tuning2_SveDozvoljeneKombinacije_IstiRezultat()
    {
        int provjereno = 0;

        for (int h = 1; h <= 5; h++)
        for (int n = 1; n <= 5; n++)
        for (int c = 1; c <= 5; c++)
        for (int f = 1; f <= 5; f++)
        for (int z = 1; z <= 5; z++)
        {
            var input = Input(h, n, c, f, z);
            int baseline = _controller.CalculateHospitalitySlots(input);
            int tuning1 = _controller.CalculateHospitalitySlots1(input);
            int tuning2 = _controller.CalculateHospitalitySlots2(input);

            string opis = $"Ocjene: {h},{n},{c},{f},{z}";
            Assert.AreEqual(baseline, tuning1, $"Tuning 1 se razlikuje. {opis}");
            Assert.AreEqual(baseline, tuning2, $"Tuning 2 se razlikuje. {opis}");
            provjereno++;
        }

        Assert.AreEqual(3125, provjereno);
    }

    // Tuning 2: nula i sest na svakoj od pet pozicija trebaju biti odbijeni.
    [TestMethod]
    [TestCategory("VVS2Tuning2")]
    public void Tuning2_NeispravneOcjene_IstiTipIzuzetka()
    {
        foreach (int neispravna in new[] { 0, 6 })
        {
            for (int pozicija = 0; pozicija < 5; pozicija++)
            {
                int[] ocjene = { 3, 3, 3, 3, 3 };
                ocjene[pozicija] = neispravna;
                var input = Input(ocjene[0], ocjene[1], ocjene[2], ocjene[3], ocjene[4]);

                Assert.ThrowsException<ArgumentOutOfRangeException>(
                    () => _controller.CalculateHospitalitySlots(input));
                Assert.ThrowsException<ArgumentOutOfRangeException>(
                    () => _controller.CalculateHospitalitySlots1(input));
                Assert.ThrowsException<ArgumentOutOfRangeException>(
                    () => _controller.CalculateHospitalitySlots2(input));
            }
        }
    }

    // Tuning 2: sve tri verzije odbijaju null argument.
    [TestMethod]
    [TestCategory("VVS2Tuning2")]
    public void Tuning2_NullUlaz_IstiTipIzuzetka()
    {
        Assert.ThrowsException<ArgumentNullException>(
            () => _controller.CalculateHospitalitySlots(null!));
        Assert.ThrowsException<ArgumentNullException>(
            () => _controller.CalculateHospitalitySlots1(null!));
        Assert.ThrowsException<ArgumentNullException>(
            () => _controller.CalculateHospitalitySlots2(null!));
    }
}
