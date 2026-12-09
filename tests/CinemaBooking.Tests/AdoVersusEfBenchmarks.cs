// compares the time of the ADO.NET and the EF Core database class when 1,000 films are read (owner: kushal)
// it does not run by default. to run it, set the environment variable CINEMA_BENCHMARK to 1 and run:
//   dotnet test --filter "FullyQualifiedName~AdoVersusEfBenchmarks" --logger "console;verbosity=detailed"
using System.Diagnostics;
using CinemaBooking.Data;
using CinemaBooking.Data.Ef;
using CinemaBooking.DataStructures;
using CinemaBooking.Models;

namespace CinemaBooking.Tests;

// this test shares the TEST database with the other database tests, so it must not run beside them
[DoNotParallelize]
[TestCategory("Benchmark")]
[TestClass]
public class AdoVersusEfBenchmarks
{
    private const int FIRST_FILM_ID = 30000;
    private const int FILM_COUNT = 1000;
    private const int RUNS = 5;

    [TestMethod]
    public void LoadFilms_1000Films_AdoVersusEf()
    {
        if (Environment.GetEnvironmentVariable("CINEMA_BENCHMARK") != "1")
        {
            Assert.Inconclusive("Benchmark. Set the environment variable CINEMA_BENCHMARK to 1 to run it.");
        }
        string? connection_string = Environment.GetEnvironmentVariable("CINEMA_TEST_DB");
        if (string.IsNullOrWhiteSpace(connection_string) || !connection_string.Contains("Test", StringComparison.OrdinalIgnoreCase))
        {
            Assert.Inconclusive("CINEMA_TEST_DB is not set to the TEST database, nothing was run");
        }

        Database ado = new Database(connection_string);
        EfDatabase ef = new EfDatabase(connection_string);
        try
        {
            AddFilms(ado);
            double ado_ms = AverageMilliseconds(ado);
            double ef_ms = AverageMilliseconds(ef);
            Console.WriteLine("ADO.NET: " + ado_ms.ToString("F1") + " ms, EF Core: " + ef_ms.ToString("F1") + " ms (average of " + RUNS + " runs, at least " + FILM_COUNT + " films)");
        }
        finally
        {
            RemoveFilms(ado);
        }
    }

    private static void AddFilms(Database ado)
    {
        for (int i = 0; i < FILM_COUNT; i++)
        {
            int id = FIRST_FILM_ID + i;
            if (ado.GetFilmAgeRating(id) == -1)
            {
                ado.SaveFilm(new Film(id, "Bench Film " + i, "Drama", 2020, 90, 12, "a description for the benchmark film", "bench.jpg"));
            }
        }
    }

    private static void RemoveFilms(Database ado)
    {
        for (int i = 0; i < FILM_COUNT; i++)
        {
            ado.DeleteFilm(FIRST_FILM_ID + i);
        }
    }

    // one load first to warm up, then the average of the timed loads
    private static double AverageMilliseconds(IDatabase database)
    {
        database.LoadFilms(new HashTable<int, Film>());
        double total_ms = 0;
        for (int run = 0; run < RUNS; run++)
        {
            HashTable<int, Film> table = new HashTable<int, Film>();
            Stopwatch watch = Stopwatch.StartNew();
            int count = database.LoadFilms(table);
            watch.Stop();
            Assert.IsGreaterThanOrEqualTo(FILM_COUNT, count);
            total_ms += watch.Elapsed.TotalMilliseconds;
        }
        return total_ms / RUNS;
    }
}
