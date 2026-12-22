using System;
using System.Diagnostics;
using gosarajevovol3.Controllers;
using gosarajevovol3.ViewModels;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace gosarajevovol3.Tests.Projekat2.Amna;

[TestClass]
public class HospitalitySlotsTuning1BenchmarkTests
{
    private const int WarmupCalls = 10_000;
    private const int MeasuredCalls = 250_000;
    private const int Repetitions = 3;

    private readonly SmartPlannerController _controller = new(null!, null!);

    public TestContext TestContext { get; set; } = null!;

    // Isti ulaz kao u HospitalitySlotsBaselineBenchmarkTests.
    private static SmartPlannerInputViewModel CreateInput() => new()
    {
        HistoryQ1 = 5, HistoryQ2 = 4,
        NatureQ1 = 3, NatureQ2 = 4,
        CultureQ1 = 3, CultureQ2 = 3,
        FoodQ1 = 5, FoodQ2 = 5,
        NightlifeQ1 = 4, NightlifeQ2 = 3
    };

    [TestMethod]
    [TestCategory("VVS2Tuning1Benchmark")]
    public void Tuning1_250000Poziva_IzmjeriVrijemeIAlokacije()
    {
        var input = CreateInput();
        var times = new double[Repetitions];
        var allocations = new long[Repetitions];

        for (int run = 0; run < Repetitions; run++)
        {
            long checksum = 0;

            for (int i = 0; i < WarmupCalls; i++)
                checksum += _controller.CalculateHospitalitySlots1(input);

            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();

            long allocatedBefore = GC.GetAllocatedBytesForCurrentThread();
            var timer = Stopwatch.StartNew();

            for (int i = 0; i < MeasuredCalls; i++)
                checksum += _controller.CalculateHospitalitySlots1(input);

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

        Array.Sort(times);
        Array.Sort(allocations);
        TestContext.WriteLine(
            $"TUNING 1 MEDIJAN: {times[1]:F3} ms / {MeasuredCalls} poziva; " +
            $"{allocations[1]} B ukupno; " +
            $"{allocations[1] / (double)MeasuredCalls:F3} B/poziv.");
    }
}
