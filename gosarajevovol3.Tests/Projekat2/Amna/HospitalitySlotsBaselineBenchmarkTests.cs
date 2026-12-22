using System.Diagnostics;
using gosarajevovol3.Controllers;
using gosarajevovol3.ViewModels;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace gosarajevovol3.Tests.Projekat2.Amna;

[TestClass]
public class HospitalitySlotsBaselineBenchmarkTests
{
    private const int WarmupCalls = 10_000;
    private const int MeasuredCalls = 250_000;
    private const int Repetitions = 3;

    private readonly SmartPlannerController _controller = new(null!, null!);

    public TestContext TestContext { get; set; } = null!;

    private static SmartPlannerInputViewModel CreateInput() => new()
    {
        HistoryQ1 = 5,
        HistoryQ2 = 4,
        NatureQ1 = 3,
        NatureQ2 = 4,
        CultureQ1 = 3,
        CultureQ2 = 3,
        FoodQ1 = 5,
        FoodQ2 = 5,
        NightlifeQ1 = 4,
        NightlifeQ2 = 3
    };

    [TestMethod]
    [TestCategory("VVS2BaselineBenchmark")]
    public void Baseline_250000Poziva_IzmjeriVrijemeIAlokacije()
    {
        // Isti objekat ulaza se koristi u svim ponavljanjima.
        // Njegovo kreiranje se ne racuna u vrijeme i alokacije metode.
        var input = CreateInput();
        var times = new double[Repetitions];
        var allocations = new long[Repetitions];

        for (int run = 0; run < Repetitions; run++)
        {
            long checksum = 0;

            // Zagrijavanje: JIT i inicijalizacija izvrsavaju se prije mjerenja.
            for (int i = 0; i < WarmupCalls; i++)
                checksum += _controller.CalculateHospitalitySlots(input);

            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();

            long allocatedBefore = GC.GetAllocatedBytesForCurrentThread();
            var timer = Stopwatch.StartNew();

            for (int i = 0; i < MeasuredCalls; i++)
                checksum += _controller.CalculateHospitalitySlots(input);

            timer.Stop();
            long allocatedAfter = GC.GetAllocatedBytesForCurrentThread();

            times[run] = timer.Elapsed.TotalMilliseconds;
            allocations[run] = allocatedAfter - allocatedBefore;

            TestContext.WriteLine(
                $"Ponavljanje {run + 1}: {times[run]:F3} ms / {MeasuredCalls} poziva; " +
                $"{allocations[run]} B ukupno; " +
                $"{allocations[run] / (double)MeasuredCalls:F3} B/poziv; " +
                $"kontrolni_zbir={checksum}");

            Assert.IsTrue(checksum > 0, "Mjereni pozivi moraju vratiti pozitivne rezultate.");
        }

        // Medijan je otporniji na povremene prekide rada racunara od jednog mjerenja.
        Array.Sort(times);
        Array.Sort(allocations);
        TestContext.WriteLine(
            $"BASELINE MEDIJAN: {times[1]:F3} ms / {MeasuredCalls} poziva; " +
            $"{allocations[1]} B ukupno; " +
            $"{allocations[1] / (double)MeasuredCalls:F3} B/poziv.");
    }
}
