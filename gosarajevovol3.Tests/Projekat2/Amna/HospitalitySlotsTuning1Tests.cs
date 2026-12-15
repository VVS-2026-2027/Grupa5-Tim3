using System;
using gosarajevovol3.Controllers;
using gosarajevovol3.ViewModels;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace gosarajevovol3.Tests.Projekat2.Amna;

[TestClass]
public class HospitalitySlotsTuning1Tests
{
    private readonly SmartPlannerController _controller = new(null!, null!);

    private static SmartPlannerInputViewModel Input(int h, int n, int c, int f, int z) => new()
    {
        HistoryQ1 = h, HistoryQ2 = h,
        NatureQ1 = n, NatureQ2 = n,
        CultureQ1 = c, CultureQ2 = c,
        FoodQ1 = f, FoodQ2 = f,
        NightlifeQ1 = z, NightlifeQ2 = z
    };

    // Ekvivalencija: svih 5^5 = 3125 dozvoljenih kombinacija ocjena.
    [TestMethod]
    [TestCategory("VVS2Tuning1")]
    public void Tuning1_SveDozvoljeneKombinacije_IstiRezultatKaoBaseline()
    {
        int checkedCases = 0;

        for (int h = 1; h <= 5; h++)
        for (int n = 1; n <= 5; n++)
        for (int c = 1; c <= 5; c++)
        for (int f = 1; f <= 5; f++)
        for (int z = 1; z <= 5; z++)
        {
            var input = Input(h, n, c, f, z);
            int original = _controller.CalculateHospitalitySlots(input);
            int optimized = _controller.CalculateHospitalitySlots1(input);
            Assert.AreEqual(original, optimized,
                $"Razlicito za ocjene ({h}, {n}, {c}, {f}, {z}).");
            checkedCases++;
        }

        Assert.AreEqual(3125, checkedCases);
    }

    // Ekvivalencija na neispravnim ulazima (ispod/iznad granice).
    [TestMethod]
    [TestCategory("VVS2Tuning1")]
    public void Tuning1_NeispravneOcjene_IstiTipIzuzetkaKaoBaseline()
    {
        var invalidInputs = new[]
        {
            Input(0, 3, 3, 3, 3),
            Input(3, 3, 3, 6, 3),
            Input(3, 3, 3, 3, 0),
            Input(6, 3, 3, 3, 3)
        };

        foreach (var input in invalidInputs)
        {
            Assert.ThrowsException<ArgumentOutOfRangeException>(
                () => _controller.CalculateHospitalitySlots(input));
            Assert.ThrowsException<ArgumentOutOfRangeException>(
                () => _controller.CalculateHospitalitySlots1(input));
        }
    }

    // Ekvivalencija za null argument.
    [TestMethod]
    [TestCategory("VVS2Tuning1")]
    public void Tuning1_NullUlaz_IstiTipIzuzetkaKaoBaseline()
    {
        Assert.ThrowsException<ArgumentNullException>(
            () => _controller.CalculateHospitalitySlots(null!));
        Assert.ThrowsException<ArgumentNullException>(
            () => _controller.CalculateHospitalitySlots1(null!));
    }
}
