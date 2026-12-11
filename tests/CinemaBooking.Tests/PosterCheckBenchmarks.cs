// timing of the poster checks one by one against Parallel.ForEach, card 500 (owner: irwin)
// the times show in the test output as lines that start with "BENCH" and go into docs/testing/timing-results.md
// they build with the normal suite but only run when CINEMA_BENCHMARK is 1, like the other benchmarks:
//   $env:CINEMA_BENCHMARK = "1"
//   dotnet test tests\CinemaBooking.Tests --filter "FullyQualifiedName~PosterCheckBenchmarks" --logger "console;verbosity=detailed"
//   Remove-Item Env:CINEMA_BENCHMARK
using System.Diagnostics;
using CinemaBooking.Services;

namespace CinemaBooking.Tests;

// timing tests must not share the processor with other tests, or the numbers would be wrong
[DoNotParallelize]
[TestCategory("Benchmark")]
[TestClass]
public class PosterCheckBenchmarks
{
    // each way is timed this many times and the average is used (the warm-up run is not counted)
    private const int RUNS = 5;

    // about the size of a real poster picture
    private const int POSTER_BYTES = 200 * 1024;

    private string _work = "";

    [TestInitialize]
    public void MakeFolder()
    {
        _work = Path.Combine(Path.GetTempPath(), "poster_bench_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_work);
    }

    [TestCleanup]
    public void DeleteFolder()
    {
        if (Directory.Exists(_work))
        {
            Directory.Delete(_work, true);
        }
    }

    // how_many real JPG files of about poster size
    private string[] MakePosters(int how_many)
    {
        string[] paths = new string[how_many];
        byte[] content = new byte[POSTER_BYTES];
        content[0] = 0xFF;
        content[1] = 0xD8;
        content[2] = 0xFF;

        for (int index = 0; index < how_many; index++)
        {
            paths[index] = Path.Combine(_work, "poster" + index + ".jpg");
            File.WriteAllBytes(paths[index], content);
        }

        return paths;
    }

    // runs the work once to warm up, then RUNS times, and gives back the average in milliseconds
    private static double AverageMilliseconds(Action work)
    {
        work();
        Stopwatch stopwatch = Stopwatch.StartNew();

        for (int run = 0; run < RUNS; run++)
        {
            work();
        }

        stopwatch.Stop();
        return stopwatch.Elapsed.TotalMilliseconds / RUNS;
    }

    // B-POSTER: 18 posters (the size of our film file) and 500 posters, one by one and with Parallel.ForEach
    [TestMethod]
    [DataRow(18)]
    [DataRow(500)]
    public void CheckPosters_OneByOneAgainstParallel(int how_many)
    {
        if (Environment.GetEnvironmentVariable("CINEMA_BENCHMARK") != "1")
        {
            Assert.Inconclusive("Benchmark. Set the environment variable CINEMA_BENCHMARK to 1 to run it.");
        }

        string[] paths = MakePosters(how_many);
        string[] one_by_one = new string[0];
        string[] parallel = new string[0];

        double one_by_one_ms = AverageMilliseconds(() => one_by_one = PosterCheck.CheckAllOneByOne(paths));
        double parallel_ms = AverageMilliseconds(() => parallel = PosterCheck.CheckAllParallel(paths));

#if DEBUG
        string build = "Debug";
#else
        string build = "Release";
#endif
        Console.WriteLine("BENCH | " + how_many + " posters, one by one | " + build + " | " + one_by_one_ms.ToString("0.0000") + " ms");
        Console.WriteLine("BENCH | " + how_many + " posters, Parallel.ForEach | " + build + " | " + parallel_ms.ToString("0.0000") + " ms");
        Console.WriteLine("BENCH | cores: " + Environment.ProcessorCount);

        // the answers must be the same both ways, the times are only printed
        for (int index = 0; index < how_many; index++)
        {
            Assert.AreEqual("", one_by_one[index]);
            Assert.AreEqual("", parallel[index]);
        }
    }
}
