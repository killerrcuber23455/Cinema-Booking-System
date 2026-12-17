// benchmark B4: prefix search with binary search against a linear prefix search, card 477 (owner: shankar)
using System.Diagnostics;
using System.Globalization;
using CinemaBooking.DataStructures;
using CinemaBooking.Models;
using CinemaBooking.Services;

namespace CinemaBooking.Tests;

// timing tests must not share the processor with other tests, or the numbers would be wrong
[DoNotParallelize]
[TestCategory("Benchmark")]
[TestClass]
public class PrefixSearchBenchmarks
{
    // each piece of work is timed this many times and the average is used (the warm-up run is not counted)
    private const int RUNS = 5;

    // one search is too quick to measure, so each timing is for this many searches together
    private const int SEARCHES = 100;

    // the same seed every run, so every run uses the same films
    private const int SEED = 477;

    // letters in each random title, and letters in the prefix we search for
    private const int TITLE_LENGTH = 8;
    private const int PREFIX_LENGTH = 4;

    public TestContext TestContext { get; set; } = null!;

    // every test calls this first, without CINEMA_BENCHMARK set to 1 the test is skipped
    private static void RequireBenchmarkRun()
    {
        if (Environment.GetEnvironmentVariable("CINEMA_BENCHMARK") != "1")
        {
            Assert.Inconclusive("Benchmark. Set the environment variable CINEMA_BENCHMARK to 1 to run it.");
        }
    }

    // n films with random lowercase titles of TITLE_LENGTH letters
    private static Film[] MakeRandomFilms(int how_many)
    {
        Random random = new Random(SEED);
        Film[] films = new Film[how_many];

        for (int index = 0; index < how_many; index++)
        {
            char[] letters = new char[TITLE_LENGTH];

            for (int letter = 0; letter < TITLE_LENGTH; letter++)
            {
                letters[letter] = (char)('a' + random.Next(26));
            }

            films[index] = new Film(index + 1, new string(letters), "Drama", 2020, 100, 12, "a test film", "");
        }

        return films;
    }

    // the simple way: look at every film. it only counts the matches, which is a little kinder to the linear search
    // than the binary search, because the binary search also copies its matches into a new array
    private static int LinearPrefixCount(Film[] films, string prefix)
    {
        int match_count = 0;

        for (int index = 0; index < films.Length; index++)
        {
            if (films[index].Title.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            {
                match_count++;
            }
        }

        return match_count;
    }

    // runs the work once to warm up (not counted), then RUNS more times, and gives back the average in milliseconds
    private static double AverageMilliseconds(Action work)
    {
        work();

        double total_milliseconds = 0;

        for (int run = 1; run <= RUNS; run++)
        {
            Stopwatch timer = Stopwatch.StartNew();
            work();
            timer.Stop();
            total_milliseconds += timer.Elapsed.TotalMilliseconds;
        }

        return total_milliseconds / RUNS;
    }

    // prints one result line, the same layout as AvlTreeBenchmarks so the rows can be put side by side
    private void PrintResult(string what_is_timed, string result)
    {
#if DEBUG
        string build = "Debug";
#else
        string build = "Release";
#endif
        TestContext.WriteLine("BENCH | B4 | " + what_is_timed + " | " + build + " | " + result);
    }

    // B4: 100 prefix searches, linear against binary search, at 1,000, 10,000 and 100,000 films
    [TestMethod]
    [DataRow(1000)]
    [DataRow(10000)]
    [DataRow(100000)]
    public void B4_PrefixSearchVersusLinearSearch(int how_many)
    {
        RequireBenchmarkRun();
        Film[] films = MakeRandomFilms(how_many);
        HashTable<int, Film> table = new HashTable<int, Film>();

        for (int index = 0; index < films.Length; index++)
        {
            table.Add(films[index].Id, films[index]);
        }

        // 100 prefixes of 4 letters, each taken from a title that exists, so every search finds at least one film
        string[] prefixes = new string[SEARCHES];

        for (int search = 0; search < SEARCHES; search++)
        {
            prefixes[search] = films[search * how_many / SEARCHES].Title.Substring(0, PREFIX_LENGTH);
        }

        // the first search on a new service builds the sorted copy (a merge sort), so it is timed once on its own
        FilmService first_service = new FilmService(table);
        Stopwatch first_timer = Stopwatch.StartNew();
        first_service.SearchByTitlePrefix(prefixes[0]);
        first_timer.Stop();

        FilmService service = new FilmService(table);
        long linear_found = 0;
        long binary_found = 0;

        // the linear search lists every film and checks each one, as FilmService did before this card
        double linear_ms = AverageMilliseconds(() =>
        {
            linear_found = 0;

            for (int search = 0; search < SEARCHES; search++)
            {
                linear_found += LinearPrefixCount(table.ListAll(), prefixes[search]);
            }
        });

        // the warm-up run builds the sorted copy, so the timed runs are only searches
        double binary_ms = AverageMilliseconds(() =>
        {
            binary_found = 0;

            for (int search = 0; search < SEARCHES; search++)
            {
                binary_found += service.SearchByTitlePrefix(prefixes[search]).Length;
            }
        });

        // not timed: how many titles the binary search compared in each search, on average
        long compared_total = 0;

        for (int search = 0; search < SEARCHES; search++)
        {
            service.SearchByTitlePrefix(prefixes[search]);
            compared_total += service.LastPrefixComparisons;
        }

        double compared_average = (double)compared_total / SEARCHES;

        PrintResult("n = " + how_many + ", linear prefix search x" + SEARCHES, linear_ms.ToString("F4", CultureInfo.InvariantCulture) + " ms");
        PrintResult("n = " + how_many + ", binary prefix search x" + SEARCHES, binary_ms.ToString("F4", CultureInfo.InvariantCulture) + " ms");
        PrintResult("n = " + how_many + ", titles compared per search, linear", how_many + " titles");
        PrintResult("n = " + how_many + ", titles compared per search, binary", compared_average.ToString("F1", CultureInfo.InvariantCulture) + " titles");
        PrintResult("n = " + how_many + ", first binary search with the sort, once", first_timer.Elapsed.TotalMilliseconds.ToString("F4", CultureInfo.InvariantCulture) + " ms");

        // both searches must find the same number of films
        Assert.AreEqual(linear_found, binary_found);
    }
}