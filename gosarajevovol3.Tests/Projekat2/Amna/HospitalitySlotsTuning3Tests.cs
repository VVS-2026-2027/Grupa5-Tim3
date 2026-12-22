using System;
using gosarajevovol3.Controllers;
using gosarajevovol3.ViewModels;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace gosarajevovol3.Tests.Projekat2.Amna;

[TestClass]
public class HospitalitySlotsTuning3Tests
{
    private readonly SmartPlannerController _controller = new(null!, null!);

    private static SmartPlannerInputViewModel CreateInput(int history, int nature, int culture, int food, int nightlife)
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

    // Tuning 3: poredi sve cetiri verzije za svih 5^5 = 3125 dozvoljenih kombinacija.
    [TestMethod]
    [TestCategory("VVS2Tuning3")]
    public void Tuning3_SveDozvoljeneKombinacije_IstiRezultatKaoPrethodneVerzije()
    {
        for (int h = 1; h <= 5; h++)
        for (int n = 1; n <= 5; n++)
        for (int c = 1; c <= 5; c++)
        for (int f = 1; f <= 5; f++)
        for (int z = 1; z <= 5; z++)
        {
            var input = CreateInput(h, n, c, f, z);
            int original = _controller.CalculateHospitalitySlots(input);
            int tuning1 = _controller.CalculateHospitalitySlots1(input);
            int tuning2 = _controller.CalculateHospitalitySlots2(input);
            int tuning3 = _controller.CalculateHospitalitySlots3(input);

            string caseInfo = $"Ocjene: {h},{n},{c},{f},{z}";
            Assert.AreEqual(original, tuning1, $"Tuning 1: {caseInfo}");
            Assert.AreEqual(original, tuning2, $"Tuning 2: {caseInfo}");
            Assert.AreEqual(original, tuning3, $"Tuning 3: {caseInfo}");
        }
    }

    // Tuning 3: svaka nevalidna ocjena (0 ili 6), na svakoj od pet pozicija,
    // mora izazvati isti tip izuzetka u sve cetiri verzije.
    [TestMethod]
    [TestCategory("VVS2Tuning3")]
    public void Tuning3_NeispravneOcjene_IstiTipIzuzetka()
    {
        foreach (int invalid in new[] { 0, 6 })
        {
            for (int index = 0; index < 5; index++)
            {
                int[] values = { 3, 3, 3, 3, 3 };
                values[index] = invalid;
                var input = CreateInput(values[0], values[1], values[2], values[3], values[4]);

                Assert.ThrowsException<ArgumentOutOfRangeException>(
                    () => _controller.CalculateHospitalitySlots(input));
                Assert.ThrowsException<ArgumentOutOfRangeException>(
                    () => _controller.CalculateHospitalitySlots1(input));
                Assert.ThrowsException<ArgumentOutOfRangeException>(
                    () => _controller.CalculateHospitalitySlots2(input));
                Assert.ThrowsException<ArgumentOutOfRangeException>(
                    () => _controller.CalculateHospitalitySlots3(input));
            }
        }
    }

    // Tuning 3: sve cetiri metode odbijaju null ulaz.
    [TestMethod]
    [TestCategory("VVS2Tuning3")]
    public void Tuning3_NullUlaz_IstiTipIzuzetka()
    {
        Assert.ThrowsException<ArgumentNullException>(
            () => _controller.CalculateHospitalitySlots(null!));
        Assert.ThrowsException<ArgumentNullException>(
            () => _controller.CalculateHospitalitySlots1(null!));
        Assert.ThrowsException<ArgumentNullException>(
            () => _controller.CalculateHospitalitySlots2(null!));
        Assert.ThrowsException<ArgumentNullException>(
            () => _controller.CalculateHospitalitySlots3(null!));
    }
}
