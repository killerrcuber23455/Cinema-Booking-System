// card 493: time add and find on an int array, our ChainList and the .NET List
// the .NET List is only used here in the tests, never in the program (it is a baseline to compare with)
// like the other benchmarks, these only run when CINEMA_BENCHMARK is 1, and they print lines that start with BENCH.
//
//   $env:CINEMA_BENCHMARK = "1"
//   dotnet test --filter "FullyQualifiedName~ArrayListTimingTests" --logger "console;verbosity=detailed"
//   dotnet test -c Release --filter "FullyQualifiedName~ArrayListTimingTests" --logger "console;verbosity=detailed"

using System.Diagnostics;
using System.Globalization;
using CinemaBooking.DataStructures;

namespace CinemaBooking.Tests;

// timing tests must not share the processor with other tests
[DoNotParallelize]
[TestCategory("Benchmark")]
[TestClass]
public class ArrayListTimingTests
{
    // each piece of work is timed this many times after one warm-up run, and the average is used
    private const int RUNS = 5;

    // one find is too quick to measure, so each find time is for this many finds together
    private const int FINDS = 100;

    public TestContext TestContext { get; set; } = null!;

    private static void RequireBenchmarkRun()
    {
        if (Environment.GetEnvironmentVariable("CINEMA_BENCHMARK") != "1")
        {
            Assert.Inconclusive("Benchmark. Set the environment variable CINEMA_BENCHMARK to 1 to run it.");
        }
    }

    // one warm-up run (not counted), then RUNS runs, and the average time of work in milliseconds
    // prepare is not timed, it gives work a fresh start
    private static double AverageMilliseconds(Action prepare, Action work)
    {
        prepare();
        work();

        double total_milliseconds = 0;
        for (int run = 1; run <= RUNS; run++)
        {
            prepare();

            Stopwatch timer = Stopwatch.StartNew();
            work();
            timer.Stop();

            total_milliseconds += timer.Elapsed.TotalMilliseconds;
        }

        return total_milliseconds / RUNS;
    }

    private void PrintResult(string what, int how_many, double average_milliseconds)
    {
#if DEBUG
        string build = "Debug";
#else
        string build = "Release";
#endif
        TestContext.WriteLine("BENCH | " + what + " | n = " + how_many + " | " + build + " | "
            + average_milliseconds.ToString("F4", CultureInfo.InvariantCulture) + " ms");
    }

    [TestMethod]
    [DataRow(1000)]
    [DataRow(10000)]
    [DataRow(100000)]
    public void AddAndFind_ArrayChainListAndList(int how_many)
    {
        RequireBenchmarkRun();

        // the item we look for is the last one in every structure, so every find goes through all n items
        int wanted = how_many - 1;

        // ---------- add ----------

        int[] numbers = new int[how_many];
        double array_add = AverageMilliseconds(
            () => { numbers = new int[how_many]; },
            () =>
            {
                for (int index = 0; index < how_many; index++)
                {
                    numbers[index] = index;
                }
            });

        // ChainList adds at the front, so we add from the biggest to 0 and the last item in the chain is the biggest
        ChainList<int> chain = new ChainList<int>();
        double chain_add = AverageMilliseconds(
            () => { chain = new ChainList<int>(); },
            () =>
            {
                for (int value = how_many - 1; value >= 0; value--)
                {
                    chain.Add(value);
                }
            });

        List<int> list = new List<int>();
        double list_add = AverageMilliseconds(
            () => { list = new List<int>(); },
            () =>
            {
                for (int value = 0; value < how_many; value++)
                {
                    list.Add(value);
                }
            });

        PrintResult("Add, int array", how_many, array_add);
        PrintResult("Add, ChainList", how_many, chain_add);
        PrintResult("Add, .NET List", how_many, list_add);

        Assert.AreEqual(how_many, chain.Count);
        Assert.HasCount(how_many, list);

        // ---------- find (the structures are full from the add step) ----------

        int found_in_array = -1;
        double array_find = AverageMilliseconds(
            () => { },
            () =>
            {
                for (int call = 0; call < FINDS; call++)
                {
                    for (int index = 0; index < numbers.Length; index++)
                    {
                        if (numbers[index] == wanted)
                        {
                            found_in_array = numbers[index];
                            break;
                        }
                    }
                }
            });

        int found_in_chain = -1;
        double chain_find = AverageMilliseconds(
            () => { },
            () =>
            {
                for (int call = 0; call < FINDS; call++)
                {
                    found_in_chain = chain.FindWith(wanted, (value, target) => value == target);
                }
            });

        int found_in_list = -1;
        double list_find = AverageMilliseconds(
            () => { },
            () =>
            {
                for (int call = 0; call < FINDS; call++)
                {
                    found_in_list = list.Find(value => value == wanted);
                }
            });

        PrintResult("Find, int array, " + FINDS + " finds", how_many, array_find);
        PrintResult("Find, ChainList, " + FINDS + " finds", how_many, chain_find);
        PrintResult("Find, .NET List, " + FINDS + " finds", how_many, list_find);

        // the tests check the answers are right, not that they are fast
        Assert.AreEqual(wanted, found_in_array);
        Assert.AreEqual(wanted, found_in_chain);
        Assert.AreEqual(wanted, found_in_list);
    }
}
