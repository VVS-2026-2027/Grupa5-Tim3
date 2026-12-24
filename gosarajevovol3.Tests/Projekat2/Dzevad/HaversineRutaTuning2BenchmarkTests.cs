using System.Diagnostics;
using System.Threading;
using gosarajevovol3.Controllers;

namespace gosarajevovol3.Tests.Projekat2.Dzevad;

[TestClass]
public class HaversineRutaTuning2BenchmarkTests
{
    private const int WarmupCalls = 3_000;
    private const int MeasuredCalls = 5_000;
    private const int Repetitions = 3;
    private const int PointCount = 1_500;

    public TestContext TestContext { get; set; } = null!;

    // Ista ruta kao u prethodnim benchmarkovima, samo u dva niza.
    // Nizovi se prave jednom, prije mjerenja.
    private static (double[] Lat, double[] Lon) CreateRoute()
    {
        var lat = new double[PointCount];
        var lon = new double[PointCount];
        for (int i = 0; i < PointCount; i++)
        {
            lat[i] = 43.80 + (i % 80) * 0.01;
            lon[i] = 18.30 + (i % 50) * 0.01;
        }
        return (lat, lon);
    }

    [TestMethod]
    [TestCategory("VVS2Tuning2Benchmark")]
    public void Tuning2_5000Poziva_IzmjeriVrijemeIAlokacije()
    {
        var (lat, lon) = CreateRoute();
        var times = new double[Repetitions];
        var allocations = new long[Repetitions];

        for (int run = 0; run < Repetitions; run++)
        {
            double checksum = 0;

            for (int i = 0; i < WarmupCalls; i++)
                checksum += SmartPlannerController.HaversineRuta3(lat, lon, 1000);

            Thread.Sleep(1000);

            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();

            long allocatedBefore = GC.GetAllocatedBytesForCurrentThread();
            var timer = Stopwatch.StartNew();

            for (int i = 0; i < MeasuredCalls; i++)
                checksum += SmartPlannerController.HaversineRuta3(lat, lon, 1000);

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
            $"TUNING 2 MEDIJAN: {times[1]:F3} ms / {MeasuredCalls} poziva; " +
            $"{allocations[1]} B ukupno; " +
            $"{allocations[1] / (double)MeasuredCalls:F3} B/poziv.");
    }
}
