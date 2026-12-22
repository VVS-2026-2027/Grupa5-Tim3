using System;
using gosarajevovol3.Controllers;
using gosarajevovol3.ViewModels;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace gosarajevovol3.Tests.Projekat2.Amna;

[TestClass]
public class HospitalitySlotsRefactoringTests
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

    // Regresijsko / data-flow / path testiranje: svih 5^5 = 3125 kombinacija
    // dozvoljenih ocjena mora dati isti rezultat u baseline, Tuning 3 i refaktorisanoj metodi.
    [TestMethod]
    [TestCategory("VVS2Refactoring")]
    public void Refactoring_SveDozvoljeneKombinacije_IstiRezultatKaoOriginal()
    {
        int checkedCombinations = 0;
        for (int h = 1; h <= 5; h++)
        for (int n = 1; n <= 5; n++)
        for (int c = 1; c <= 5; c++)
        for (int f = 1; f <= 5; f++)
        for (int z = 1; z <= 5; z++)
        {
            var input = Input(h, n, c, f, z);
            int expected = _controller.CalculateHospitalitySlots(input);
            Assert.AreEqual(expected, _controller.CalculateHospitalitySlots3(input),
                $"Tuning 3: H={h}, N={n}, C={c}, F={f}, Z={z}");
            Assert.AreEqual(expected, _controller.CalculateHospitalitySlotsRefactored(input),
                $"Refaktoring: H={h}, N={n}, C={c}, F={f}, Z={z}");
            checkedCombinations++;
        }
        Assert.AreEqual(3125, checkedCombinations);
    }

    // Branch / condition / loop testiranje: nevalidna ocjena 0 ili 6 na bilo kojoj
    // od pet pozicija mora izazvati ArgumentOutOfRangeException kao u originalnoj metodi.
    [TestMethod]
    [TestCategory("VVS2Refactoring")]
    public void Refactoring_NeispravneOcjene_IstiTipIzuzetka()
    {
        for (int position = 0; position < 5; position++)
        {
            foreach (int invalidScore in new[] { 0, 6 })
            {
                int[] scores = { 3, 3, 3, 3, 3 };
                scores[position] = invalidScore;
                var input = Input(scores[0], scores[1], scores[2], scores[3], scores[4]);

                Assert.ThrowsException<ArgumentOutOfRangeException>(
                    () => _controller.CalculateHospitalitySlots(input));
                Assert.ThrowsException<ArgumentOutOfRangeException>(
                    () => _controller.CalculateHospitalitySlots3(input));
                Assert.ThrowsException<ArgumentOutOfRangeException>(
                    () => _controller.CalculateHospitalitySlotsRefactored(input));
            }
        }
    }

    // Statement / exceptional path testiranje: null ulaz mora izazvati
    // ArgumentNullException u sve tri verzije, prije validacije ocjena.
    [TestMethod]
    [TestCategory("VVS2Refactoring")]
    public void Refactoring_NullUlaz_IstiTipIzuzetka()
    {
        Assert.ThrowsException<ArgumentNullException>(
            () => _controller.CalculateHospitalitySlots(null!));
        Assert.ThrowsException<ArgumentNullException>(
            () => _controller.CalculateHospitalitySlots3(null!));
        Assert.ThrowsException<ArgumentNullException>(
            () => _controller.CalculateHospitalitySlotsRefactored(null!));
    }
}
