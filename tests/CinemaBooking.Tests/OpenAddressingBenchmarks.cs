// timing of the open addressing table against our chained hash table, card 483 (owner: akilesh)
// the numbers go into docs/testing/timing-results.md. the times show in the test output as lines that start with "BENCH".
// they build with the normal suite but do not run in it: without CINEMA_BENCHMARK set to 1 every test here is
// skipped. no database is used, so CINEMA_TEST_DB is not needed.
// how to run (PowerShell, from the repository folder), once in Debug and once in Release:
//   $env:CINEMA_BENCHMARK = "1"
//   dotnet test tests\CinemaBooking.Tests --filter "FullyQualifiedName~OpenAddressingBenchmarks" --logger "console;verbosity=detailed"
//   dotnet test tests\CinemaBooking.Tests -c Release --filter "FullyQualifiedName~OpenAddressingBenchmarks" --logger "console;verbosity=detailed"
//   Remove-Item Env:CINEMA_BENCHMARK

using System.Diagnostics;
using System.Globalization;
using CinemaBooking.DataStructures;

namespace CinemaBooking.Tests;

// timing tests must not share the processor with other tests, or the numbers would be wrong
[DoNotParallelize]
[TestCategory("Benchmark")]
[TestClass]
public class OpenAddressingBenchmarks
{
    // each piece of work is timed this many times and the average is used (the warm-up run is not counted)
    private const int RUNS = 5;

    // how many keys each table holds, the same size as the avl benchmarks so the numbers can be compared
    private const int KEYS = 10000;

    // the same seed every run, so every run adds the keys in the same order
    private const int SEED = 483;

    public TestContext TestContext { get; set; } = null!;

    private static readonly int[] _shuffled_keys = ShuffledKeys(KEYS, new Random(SEED));

    private static void RequireBenchmarkRun()
    {
        if (Environment.GetEnvironmentVariable("CINEMA_BENCHMARK") != "1")
        {
            Assert.Inconclusive("Benchmark. Set the environment variable CINEMA_BENCHMARK to 1 to run it.");
        }
    }

    // the numbers 0 to count - 1 in a random order
    private static int[] ShuffledKeys(int count, Random random)
    {
        int[] keys = new int[count];
        for (int index = 0; index < count; index++)
        {
            keys[index] = index;
        }
        for (int index = count - 1; index > 0; index--)
        {
            int other = random.Next(index + 1);
            int kept = keys[index];
            keys[index] = keys[other];
            keys[other] = kept;
        }
        return keys;
    }

    private static OpenAddressingTable<int, int> FullOpenTable()
    {
        OpenAddressingTable<int, int> open_table = new OpenAddressingTable<int, int>();
        for (int index = 0; index < KEYS; index++)
        {
            open_table.Add(_shuffled_keys[index], _shuffled_keys[index]);
        }
        return open_table;
    }

    private static HashTable<int, int> FullTable()
    {
        HashTable<int, int> table = new HashTable<int, int>();
        for (int index = 0; index < KEYS; index++)
        {
            table.Add(_shuffled_keys[index], _shuffled_keys[index]);
        }
        return table;
    }

    // runs prepare and then work once to warm up (not counted), then RUNS more times, and gives back the average
    // time of work in milliseconds. prepare is not timed, it puts the data back to the start before each run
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

    // prints one result line, the same layout as the other benchmark files so the rows can be put side by side
    private void PrintResult(string name, string what_is_timed, double average_milliseconds)
    {
#if DEBUG
        string build = "Debug";
#else
        string build = "Release";
#endif
        TestContext.WriteLine("BENCH | " + name + " | " + what_is_timed + " | " + build + " | "
            + average_milliseconds.ToString("F4", CultureInfo.InvariantCulture) + " ms");
    }

    // O-01: adding every key, starting from an empty table each time
    [TestMethod]
    public void O01_AddEveryKey()
    {
        RequireBenchmarkRun();
        OpenAddressingTable<int, int> open_table = null!;
        HashTable<int, int> table = null!;

        double open_ms = AverageMilliseconds(() => open_table = new OpenAddressingTable<int, int>(), () =>
        {
            for (int index = 0; index < KEYS; index++) open_table.Add(_shuffled_keys[index], _shuffled_keys[index]);
        });
        double table_ms = AverageMilliseconds(() => table = new HashTable<int, int>(), () =>
        {
            for (int index = 0; index < KEYS; index++) table.Add(_shuffled_keys[index], _shuffled_keys[index]);
        });

        PrintResult("O-01", "add " + KEYS + " keys, open addressing", open_ms);
        PrintResult("O-01", "add " + KEYS + " keys, chained hash table", table_ms);
        Assert.AreEqual(KEYS, open_table.Count);
    }

    // O-02: finding every key once, the tables are full and are not changed
    [TestMethod]
    public void O02_FindEveryKey()
    {
        RequireBenchmarkRun();
        OpenAddressingTable<int, int> open_table = FullOpenTable();
        HashTable<int, int> table = FullTable();
        long found = 0;

        double open_ms = AverageMilliseconds(() => { }, () =>
        {
            for (int key = 0; key < KEYS; key++) found += open_table.Find(key);
        });
        double table_ms = AverageMilliseconds(() => { }, () =>
        {
            for (int key = 0; key < KEYS; key++) found += table.Find(key);
        });

        PrintResult("O-02", "find " + KEYS + " keys, open addressing", open_ms);
        PrintResult("O-02", "find " + KEYS + " keys, chained hash table", table_ms);
        Assert.IsTrue(found > 0);
    }

    // O-03: looking for keys that are not there, the case where linear probing can be slow
    [TestMethod]
    public void O03_FindKeysThatAreNotThere()
    {
        RequireBenchmarkRun();
        OpenAddressingTable<int, int> open_table = FullOpenTable();
        HashTable<int, int> table = FullTable();
        long found = 0;

        double open_ms = AverageMilliseconds(() => { }, () =>
        {
            for (int key = KEYS; key < 2 * KEYS; key++) found += open_table.Find(key);
        });
        double table_ms = AverageMilliseconds(() => { }, () =>
        {
            for (int key = KEYS; key < 2 * KEYS; key++) found += table.Find(key);
        });

        PrintResult("O-03", "find " + KEYS + " missing keys, open addressing", open_ms);
        PrintResult("O-03", "find " + KEYS + " missing keys, chained hash table", table_ms);
        Assert.AreEqual(0, found);
    }

    // O-04: removing half of the keys, from a full table each time
    [TestMethod]
    public void O04_RemoveHalfTheKeys()
    {
        RequireBenchmarkRun();
        OpenAddressingTable<int, int> open_table = null!;
        HashTable<int, int> table = null!;

        double open_ms = AverageMilliseconds(() => open_table = FullOpenTable(), () =>
        {
            for (int index = 0; index < KEYS; index += 2) open_table.Remove(_shuffled_keys[index]);
        });
        double table_ms = AverageMilliseconds(() => table = FullTable(), () =>
        {
            for (int index = 0; index < KEYS; index += 2) table.Remove(_shuffled_keys[index]);
        });

        PrintResult("O-04", "remove " + KEYS / 2 + " keys, open addressing", open_ms);
        PrintResult("O-04", "remove " + KEYS / 2 + " keys, chained hash table", table_ms);
        Assert.AreEqual(KEYS / 2, open_table.Count);
        Assert.AreEqual(KEYS / 2, table.Count);
    }

    // O-05: listing every value, the tables are full and are not changed
    [TestMethod]
    public void O05_ListEveryValue()
    {
        RequireBenchmarkRun();
        OpenAddressingTable<int, int> open_table = FullOpenTable();
        HashTable<int, int> table = FullTable();
        int listed = 0;

        double open_ms = AverageMilliseconds(() => { }, () => listed += open_table.ListAll().Length);
        double table_ms = AverageMilliseconds(() => { }, () => listed += table.ListAll().Length);

        PrintResult("O-05", "list " + KEYS + " values, open addressing", open_ms);
        PrintResult("O-05", "list " + KEYS + " values, chained hash table", table_ms);
        Assert.IsTrue(listed > 0);
    }
}
