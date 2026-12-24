using System.Diagnostics;
using System.Threading;
using gosarajevovol3.Controllers;

namespace gosarajevovol3.Tests.Projekat2.Dzevad;

[TestClass]
public class HaversineRutaBaselineBenchmarkTests
{
    // Formula je teza od sabiranja pet ocjena, pa je manje poziva nego kod Amne,
    // a svaki poziv ide preko 1500 tacaka. Tri ponavljanja, u tabelu ide medijan.
    private const int WarmupCalls = 3_000;
    private const int MeasuredCalls = 5_000;
    private const int Repetitions = 3;
    private const int PointCount = 1_500;

    public TestContext TestContext { get; set; } = null!;

    private static List<(double Lat, double Lon)> CreateRoute()
    {
        var tacke = new List<(double Lat, double Lon)>(PointCount);
        for (int i = 0; i < PointCount; i++)
            tacke.Add((43.80 + (i % 80) * 0.01, 18.30 + (i % 50) * 0.01));
        return tacke;
    }

    [TestMethod]
    [TestCategory("VVS2BaselineBenchmark")]
    public void Baseline_5000Poziva_IzmjeriVrijemeIAlokacije()
    {
        var tacke = CreateRoute();
        var times = new double[Repetitions];
        var allocations = new long[Repetitions];

        for (int run = 0; run < Repetitions; run++)
        {
            double checksum = 0;

            for (int i = 0; i < WarmupCalls; i++)
                checksum += SmartPlannerController.HaversineRuta(tacke, 1000);

            Thread.Sleep(1000);

            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();

            long allocatedBefore = GC.GetAllocatedBytesForCurrentThread();
            var timer = Stopwatch.StartNew();

            for (int i = 0; i < MeasuredCalls; i++)
                checksum += SmartPlannerController.HaversineRuta(tacke, 1000);

            timer.Stop();
            long allocatedAfter = GC.GetAllocatedBytesForCurrentThread();

            times[run] = timer.Elapsed.TotalMilliseconds;
            allocations[run] = allocatedAfter - allocatedBefore;

            TestContext.WriteLine(
                $"Ponavljanje {run + 1}: {times[run]:F3} ms / {MeasuredCalls} poziva; " +
                $"{allocations[run]} B ukupno; " +
                $"{allocations[run] / (double)MeasuredCalls:F3} B/poziv; " +
                $"kontrolni_zbir={checksum}");

            Assert.IsTrue(checksum > 0, "Mjereni pozivi moraju vratiti pozitivan zbir.");
        }

        Array.Sort(times);
        Array.Sort(allocations);
        TestContext.WriteLine(
            $"BASELINE MEDIJAN: {times[1]:F3} ms / {MeasuredCalls} poziva; " +
            $"{allocations[1]} B ukupno; " +
            $"{allocations[1] / (double)MeasuredCalls:F3} B/poziv.");
    }
}
