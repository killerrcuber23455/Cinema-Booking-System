// timing of our avl tree against our hash table and a sorted array, card 482 (owner: divyesh)
// the numbers go into docs/testing/timing-results.md. the times show in the test output as lines that start with "BENCH".
// they build with the normal suite but do not run in it: without CINEMA_BENCHMARK set to 1 every test here is
// skipped. no database is used, so CINEMA_TEST_DB is not needed.
// how to run (PowerShell, from the repository folder), once in Debug and once in Release:
//   $env:CINEMA_BENCHMARK = "1"
//   dotnet test tests\CinemaBooking.Tests --filter "FullyQualifiedName~AvlTreeBenchmarks" --logger "console;verbosity=detailed"
//   dotnet test tests\CinemaBooking.Tests -c Release --filter "FullyQualifiedName~AvlTreeBenchmarks" --logger "console;verbosity=detailed"
//   Remove-Item Env:CINEMA_BENCHMARK

using System.Diagnostics;
using System.Globalization;
using CinemaBooking.DataStructures;

namespace CinemaBooking.Tests;

// timing tests must not share the processor with other tests, or the numbers would be wrong
[DoNotParallelize]
[TestCategory("Benchmark")]
[TestClass]
public class AvlTreeBenchmarks
{
    // each piece of work is timed this many times and the average is used (the warm-up run is not counted)
    private const int RUNS = 5;

    // how many keys each structure holds, about the size of a busy year of bookings
    private const int KEYS = 10000;

    // the same seed every run, so every run adds the keys in the same order
    private const int SEED = 482;

    public TestContext TestContext { get; set; } = null!;

    // the numbers 0 to KEYS - 1 in a random order, made once and used by every test
    private static readonly int[] _shuffled_keys = ShuffledKeys(KEYS, new Random(SEED));

    // every test calls this first, without CINEMA_BENCHMARK set to 1 the test is skipped
    private static void RequireBenchmarkRun()
    {
        if (Environment.GetEnvironmentVariable("CINEMA_BENCHMARK") != "1")
        {
            Assert.Inconclusive("Benchmark. Set the environment variable CINEMA_BENCHMARK to 1 to run it.");
        }
    }

    // a plain sorted array of keys, the third structure we compare with.
    // find uses binary search, add and remove move the items after the place up or down by one
    private class SortedKeyArray
    {
        private int[] _keys = new int[KEYS];
        private int _count;

        // the place of the key, or the place it would go if it is not there
        private int PlaceOf(int key, out bool is_found)
        {
            int low = 0;
            int high = _count - 1;
            while (low <= high)
            {
                int middle = (low + high) / 2;
                if (_keys[middle] == key)
                {
                    is_found = true;
                    return middle;
                }
                if (_keys[middle] < key)
                {
                    low = middle + 1;
                }
                else
                {
                    high = middle - 1;
                }
            }
            is_found = false;
            return low;
        }

        public bool Add(int key)
        {
            bool is_found;
            int place = PlaceOf(key, out is_found);
            if (is_found)
            {
                return false;
            }
            for (int index = _count; index > place; index--)
            {
                _keys[index] = _keys[index - 1];
            }
            _keys[place] = key;
            _count++;
            return true;
        }

        public bool Contains(int key)
        {
            bool is_found;
            PlaceOf(key, out is_found);
            return is_found;
        }

        public bool Remove(int key)
        {
            bool is_found;
            int place = PlaceOf(key, out is_found);
            if (!is_found)
            {
                return false;
            }
            for (int index = place; index < _count - 1; index++)
            {
                _keys[index] = _keys[index + 1];
            }
            _count--;
            return true;
        }

        // already in order, so this is only a copy
        public int[] ListInOrder()
        {
            int[] copy = new int[_count];
            for (int index = 0; index < _count; index++)
            {
                copy[index] = _keys[index];
            }
            return copy;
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

    // full structures, filled with every key, for the tests that find, remove or list
    private static AvlTree<int, int> FullTree()
    {
        AvlTree<int, int> tree = new AvlTree<int, int>();
        for (int index = 0; index < KEYS; index++)
        {
            tree.Add(_shuffled_keys[index], _shuffled_keys[index]);
        }
        return tree;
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

    private static SortedKeyArray FullArray()
    {
        SortedKeyArray array = new SortedKeyArray();
        for (int index = 0; index < KEYS; index++)
        {
            array.Add(_shuffled_keys[index]);
        }
        return array;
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

    // prints one result line, the same layout as the other benchmark file so the rows can be put side by side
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

    // A-01: adding every key, starting from an empty structure each time
    [TestMethod]
    public void A01_AddEveryKey()
    {
        RequireBenchmarkRun();
        AvlTree<int, int> tree = null!;
        HashTable<int, int> table = null!;
        SortedKeyArray array = null!;

        double tree_ms = AverageMilliseconds(() => tree = new AvlTree<int, int>(), () =>
        {
            for (int index = 0; index < KEYS; index++) tree.Add(_shuffled_keys[index], _shuffled_keys[index]);
        });
        double table_ms = AverageMilliseconds(() => table = new HashTable<int, int>(), () =>
        {
            for (int index = 0; index < KEYS; index++) table.Add(_shuffled_keys[index], _shuffled_keys[index]);
        });
        double array_ms = AverageMilliseconds(() => array = new SortedKeyArray(), () =>
        {
            for (int index = 0; index < KEYS; index++) array.Add(_shuffled_keys[index]);
        });

        PrintResult("A-01", "add " + KEYS + " keys, avl tree", tree_ms);
        PrintResult("A-01", "add " + KEYS + " keys, hash table", table_ms);
        PrintResult("A-01", "add " + KEYS + " keys, sorted array", array_ms);
        Assert.AreEqual(KEYS, tree.Count);
    }

    // A-02: finding every key once, the structures are full and are not changed
    [TestMethod]
    public void A02_FindEveryKey()
    {
        RequireBenchmarkRun();
        AvlTree<int, int> tree = FullTree();
        HashTable<int, int> table = FullTable();
        SortedKeyArray array = FullArray();
        long found = 0;

        double tree_ms = AverageMilliseconds(() => { }, () =>
        {
            for (int key = 0; key < KEYS; key++) found += tree.Find(key);
        });
        double table_ms = AverageMilliseconds(() => { }, () =>
        {
            for (int key = 0; key < KEYS; key++) found += table.Find(key);
        });
        double array_ms = AverageMilliseconds(() => { }, () =>
        {
            for (int key = 0; key < KEYS; key++) if (array.Contains(key)) found++;
        });

        PrintResult("A-02", "find " + KEYS + " keys, avl tree", tree_ms);
        PrintResult("A-02", "find " + KEYS + " keys, hash table", table_ms);
        PrintResult("A-02", "find " + KEYS + " keys, sorted array", array_ms);
        Assert.IsTrue(found > 0);
    }

    // A-03: removing half of the keys, from a full structure each time
    [TestMethod]
    public void A03_RemoveHalfTheKeys()
    {
        RequireBenchmarkRun();
        AvlTree<int, int> tree = null!;
        HashTable<int, int> table = null!;
        SortedKeyArray array = null!;

        double tree_ms = AverageMilliseconds(() => tree = FullTree(), () =>
        {
            for (int index = 0; index < KEYS; index += 2) tree.Remove(_shuffled_keys[index]);
        });
        double table_ms = AverageMilliseconds(() => table = FullTable(), () =>
        {
            for (int index = 0; index < KEYS; index += 2) table.Remove(_shuffled_keys[index]);
        });
        double array_ms = AverageMilliseconds(() => array = FullArray(), () =>
        {
            for (int index = 0; index < KEYS; index += 2) array.Remove(_shuffled_keys[index]);
        });

        PrintResult("A-03", "remove " + (KEYS / 2) + " keys, avl tree", tree_ms);
        PrintResult("A-03", "remove " + (KEYS / 2) + " keys, hash table", table_ms);
        PrintResult("A-03", "remove " + (KEYS / 2) + " keys, sorted array", array_ms);
        Assert.AreEqual(KEYS / 2, tree.Count);
    }

    // A-04: getting every key in order. the hash table has no order, so its keys are sorted after listing them
    // (Array.Sort only in this test, our src code does not use it)
    [TestMethod]
    public void A04_EveryKeyInOrder()
    {
        RequireBenchmarkRun();
        AvlTree<int, int> tree = FullTree();
        HashTable<int, int> table = FullTable();
        SortedKeyArray array = FullArray();
        int[] listed = new int[0];

        double tree_ms = AverageMilliseconds(() => { }, () => listed = tree.ListInOrder());
        double table_ms = AverageMilliseconds(() => { }, () =>
        {
            listed = table.ListAll();
            Array.Sort(listed);
        });
        double array_ms = AverageMilliseconds(() => { }, () => listed = array.ListInOrder());

        PrintResult("A-04", KEYS + " keys in order, avl tree", tree_ms);
        PrintResult("A-04", KEYS + " keys in order, hash table then sort", table_ms);
        PrintResult("A-04", KEYS + " keys in order, sorted array", array_ms);
        Assert.AreEqual(KEYS, listed.Length);
    }
}
