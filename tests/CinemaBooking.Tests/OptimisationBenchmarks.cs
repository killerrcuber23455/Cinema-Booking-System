// timing tests for the booking path: they only measure and print, they never fail because a time is slow (owner: divyesh)
// card 471 (F22a). Irwin runs them before and after each optimisation card (card 472) and copies the numbers
// into docs/testing/timing-results.md. the times show in the test output as lines that start with "BENCH".
//
// they build with the normal suite but do not run in it: without CINEMA_BENCHMARK set to 1 every test here is
// reported as skipped. the tests that use SQL Server also need CINEMA_TEST_DB (a TEST database), like the other
// database tests.
//
// how to run (PowerShell, from the repository folder), once in Debug and once in Release:
//   $env:CINEMA_BENCHMARK = "1"
//   dotnet test --filter "TestCategory=Benchmark" --logger "console;verbosity=detailed"
//   dotnet test -c Release --filter "TestCategory=Benchmark" --logger "console;verbosity=detailed"

using System.Diagnostics;
using System.Globalization;
using CinemaBooking.Data;
using CinemaBooking.DataStructures;
using CinemaBooking.Models;
using CinemaBooking.Services;
using CinemaBooking.Tests.Fakes;
using Microsoft.Data.SqlClient;

namespace CinemaBooking.Tests;

// timing tests must not share the processor with other tests, or the numbers would be wrong
[DoNotParallelize]
[TestCategory("Benchmark")]
[TestClass]
public class OptimisationBenchmarks
{
    // each piece of work is timed this many times and the average is used (the warm-up run is not counted)
    private const int RUNS = 5;

    // one call is too quick to measure, so each test times this many calls together
    private const int CALLS = 20;

    // the one showing that the SQL tests book seats for, its grid is 8 rows by 12 seats (A1 to H12)
    private const int SHOWING_ID = 1;
    private const int SEATS_ON_SHOWING = 96;

    private const string PHONE = "07123456789";

    // members made by these tests have an email that starts with this, so they can be cleaned away
    private const string MEMBER_EMAIL_START = "bench-";

    public TestContext TestContext { get; set; } = null!;

    private string _connection_string = "";
    private Database _database = null!;

    // ---------- gates ----------

    // every test calls this first, without CINEMA_BENCHMARK set to 1 the test is skipped
    private static void RequireBenchmarkRun()
    {
        if (Environment.GetEnvironmentVariable("CINEMA_BENCHMARK") != "1")
        {
            Assert.Inconclusive("Benchmark. Set the environment variable CINEMA_BENCHMARK to 1 to run it.");
        }
    }

    // the tests that use SQL Server call this too, same rule as the other database tests
    private void RequireTestDatabase()
    {
        string? value = Environment.GetEnvironmentVariable("CINEMA_TEST_DB");

        if (string.IsNullOrWhiteSpace(value) || !value.Contains("Test", StringComparison.OrdinalIgnoreCase))
        {
            Assert.Inconclusive("Set CINEMA_TEST_DB to a TEST database (name must contain Test).");
        }

        _connection_string = value;
        _database = new Database(_connection_string);

        // a clean start: no bookings, one film and one showing, and none of the members of an earlier run
        RunSql("DELETE FROM booked_seats; DELETE FROM bookings; DELETE FROM showings; DELETE FROM films;");
        RunSql("DELETE FROM members WHERE email LIKE '" + MEMBER_EMAIL_START + "%';");
        RunSql("INSERT INTO films (id, title, genre, [year], duration_minutes, age_rating, description, poster_file) VALUES (1, 'Bench Film', 'Drama', 2024, 100, 12, 'x', 'x.jpg');");
        RunSql("INSERT INTO showings VALUES (1, 1, 1, '2030-01-01 18:00', 250.00);");
    }

    // after every test the benchmark's own data is removed, so the other database tests find the test database
    // the way they expect it. _connection_string is empty when the test was skipped, then there is nothing to clean
    [TestCleanup]
    public void CleanUp()
    {
        if (_connection_string != "")
        {
            RunSql("DELETE FROM booked_seats; DELETE FROM bookings; DELETE FROM showings; DELETE FROM films;");
            RunSql("DELETE FROM members WHERE email LIKE '" + MEMBER_EMAIL_START + "%';");
        }
    }

    // ---------- helpers ----------

    // runs one SQL text against the test database
    private void RunSql(string sql)
    {
        using (SqlConnection connection = new SqlConnection(_connection_string))
        using (SqlCommand command = new SqlCommand(sql, connection))
        {
            connection.Open();
            command.ExecuteNonQuery();
        }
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

    // prints one result line, always in the same layout so the before and after rows can be compared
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

    // a different seat for each number: A1 to A12, B1 to B12 and so on up to H12
    private static string SeatFor(int number)
    {
        return ((char)('A' + (number / 12))).ToString() + ((number % 12) + 1);
    }

    // saves a member with an email nobody else has and gives back the new id and the email
    private int AddMember(int number, out string email)
    {
        email = MEMBER_EMAIL_START + number + "-" + Guid.NewGuid().ToString("N").Substring(0, 8) + "@test.com";
        int new_id = _database.SaveMember(new Member(0, "Bench Member", email, "5712 3456", Tier.Standard, 0, 0,
            DateTime.Now.AddMinutes(-1)));
        Assert.IsGreaterThan(0, new_id);
        return new_id;
    }

    // the same, when the email is not needed
    private int AddMember(int number)
    {
        return AddMember(number, out string _);
    }

    // a confirmed booking of one seat, the time of the booking is the same every run
    private static Booking MakeBooking(int member_id, int number)
    {
        string reference = "CB-" + Guid.NewGuid().ToString("N").Substring(0, 6).ToUpper();
        return new Booking(0, reference, SHOWING_ID, member_id, "", "", "", new string[] { SeatFor(number) },
            250m, 0, 0, BookingStatus.Confirmed, new DateTime(2026, 11, 1, 12, 0, 0).AddMinutes(number));
    }

    // a booking service on the fake database with one showing, the clock is fixed so the showing is never in the past
    private static BookingService MakeFakeBookingService()
    {
        FakeDatabase fake_database = new FakeDatabase();
        fake_database.SaveShowing(new Showing(1, 1, 1, new DateTime(2026, 12, 1, 20, 30, 0), 250m, new SeatGrid(8, 12)));
        ShowingTable showing_table = new ShowingTable();
        fake_database.LoadShowings(showing_table);
        return new BookingService(fake_database, showing_table, () => new DateTime(2026, 11, 22, 12, 0, 0));
    }

    // ---------- without SQL Server (the fake database) ----------

    // B-01: BookSeats for guests, 48 bookings of 2 seats each fill the 96 seats of the showing
    [TestMethod]
    public void BookSeats_FiftyGuestBookings_Fake()
    {
        RequireBenchmarkRun();

        BookingService service = MakeFakeBookingService();
        int booked_count = 0;

        double average = AverageMilliseconds(
            () =>
            {
                // a new service each run, so the seats are free again
                service = MakeFakeBookingService();
                booked_count = 0;
            },
            () =>
            {
                for (int booking_number = 0; booking_number < 48; booking_number++)
                {
                    string[] seats = new string[] { SeatFor(booking_number * 2), SeatFor((booking_number * 2) + 1) };
                    bool is_booked = service.BookSeats(Role.Guest, null, "Bench Guest", "guest@bench.com", "5712 3456",
                        1, seats, 0, out Booking? booking, out string error_message);

                    if (is_booked)
                    {
                        booked_count++;
                    }
                }
            });

        PrintResult("B-01 BookSeats (fake database)", "48 bookings of 2 seats", average);
        Assert.AreEqual(48, booked_count);
    }

    // B-02 and B-03: FindMember by email, the member is the last one made, so the search has to go through all of them
    [TestMethod]
    public void FindMember_HundredMembers_Fake()
    {
        RunFindMemberFake(100, "B-02 FindMember (fake database)");
    }

    [TestMethod]
    public void FindMember_ThousandMembers_Fake()
    {
        RunFindMemberFake(1000, "B-03 FindMember (fake database)");
    }

    private void RunFindMemberFake(int member_count, string name)
    {
        RequireBenchmarkRun();

        MemberService service = new MemberService(new FakeDatabase());
        string last_email = "";

        for (int number = 1; number <= member_count; number++)
        {
            last_email = MEMBER_EMAIL_START + number + "@bench.com";
            Assert.IsGreaterThan(0, service.RegisterMember("Bench Member", last_email, PHONE, out string error_message), error_message);
        }

        Member? found = null;

        double average = AverageMilliseconds(
            () => { },
            () =>
            {
                for (int call = 0; call < CALLS; call++)
                {
                    found = service.FindMember(Role.Admin, last_email, out string error_message);
                }
            });

        PrintResult(name, CALLS + " lookups among " + member_count + " members", average);
        Assert.IsNotNull(found);
        Assert.AreEqual(last_email, found.Email);
    }

    // ---------- with SQL Server (the test database) ----------

    // S-01 and S-02: GetBookingsForMember, one seat in each booking (cards 473 and 474)
    [TestMethod]
    public void GetBookingsForMember_FiftyBookings_Sql()
    {
        RunGetBookingsSql(50, "S-01 GetBookingsForMember");
    }

    [TestMethod]
    public void GetBookingsForMember_NinetySixBookings_Sql()
    {
        RunGetBookingsSql(SEATS_ON_SHOWING, "S-02 GetBookingsForMember");
    }

    private void RunGetBookingsSql(int booking_count, string name)
    {
        RequireBenchmarkRun();
        RequireTestDatabase();

        int member_id = AddMember(1);
        for (int number = 0; number < booking_count; number++)
        {
            Assert.IsGreaterThan(0, _database.SaveBooking(MakeBooking(member_id, number)));
        }

        Booking[] bookings = new Booking[0];

        double average = AverageMilliseconds(
            () => { },
            () =>
            {
                for (int call = 0; call < CALLS; call++)
                {
                    bookings = _database.GetBookingsForMember(member_id);
                }
            });

        PrintResult(name, CALLS + " calls with " + booking_count + " bookings", average);
        Assert.HasCount(booking_count, bookings);
    }

    // S-03: FindMember by email through the service on the real database, 200 members (card 463)
    [TestMethod]
    public void FindMember_TwoHundredMembers_Sql()
    {
        RequireBenchmarkRun();
        RequireTestDatabase();

        string last_email = "";
        for (int number = 1; number <= 200; number++)
        {
            AddMember(number, out last_email);
        }

        MemberService service = new MemberService(_database);
        Member? found = null;

        double average = AverageMilliseconds(
            () => { },
            () =>
            {
                for (int call = 0; call < CALLS; call++)
                {
                    found = service.FindMember(Role.Admin, last_email, out string error_message);
                }
            });

        PrintResult("S-03 FindMember (SQL Server)", CALLS + " lookups among 200 members", average);
        Assert.IsNotNull(found);
        Assert.AreEqual(last_email, found.Email);
    }

    // S-04: SaveBooking, 50 bookings of one seat each (card 464, the points move in the same step)
    [TestMethod]
    public void SaveBooking_FiftyBookings_Sql()
    {
        RequireBenchmarkRun();
        RequireTestDatabase();

        int member_id = AddMember(1);
        int saved_count = 0;

        double average = AverageMilliseconds(
            () =>
            {
                // no bookings left from the run before, so the seats are free again
                RunSql("DELETE FROM booked_seats; DELETE FROM bookings;");
                saved_count = 0;
            },
            () =>
            {
                for (int number = 0; number < 50; number++)
                {
                    if (_database.SaveBooking(MakeBooking(member_id, number)) > 0)
                    {
                        saved_count++;
                    }
                }
            });

        PrintResult("S-04 SaveBooking", "50 bookings of 1 seat", average);
        Assert.AreEqual(50, saved_count);
    }

    // S-05: CancelBooking, 50 bookings cancelled one after the other (card 464)
    [TestMethod]
    public void CancelBooking_FiftyBookings_Sql()
    {
        RequireBenchmarkRun();
        RequireTestDatabase();

        int member_id = AddMember(1);
        int[] booking_ids = new int[50];
        int cancelled_count = 0;

        double average = AverageMilliseconds(
            () =>
            {
                RunSql("DELETE FROM booked_seats; DELETE FROM bookings;");
                for (int number = 0; number < 50; number++)
                {
                    booking_ids[number] = _database.SaveBooking(MakeBooking(member_id, number));
                }
                cancelled_count = 0;
            },
            () =>
            {
                for (int number = 0; number < 50; number++)
                {
                    if (_database.CancelBooking(booking_ids[number]))
                    {
                        cancelled_count++;
                    }
                }
            });

        PrintResult("S-05 CancelBooking", "50 cancels", average);
        Assert.AreEqual(50, cancelled_count);
    }

    // S-06: GetTakenSeats of a showing with 96 seats booked, the call the seat map makes
    [TestMethod]
    public void GetTakenSeats_FullShowing_Sql()
    {
        RequireBenchmarkRun();
        RequireTestDatabase();

        int member_id = AddMember(1);
        for (int number = 0; number < SEATS_ON_SHOWING; number++)
        {
            Assert.IsGreaterThan(0, _database.SaveBooking(MakeBooking(member_id, number)));
        }

        string[] taken = new string[0];

        double average = AverageMilliseconds(
            () => { },
            () =>
            {
                for (int call = 0; call < CALLS; call++)
                {
                    taken = _database.GetTakenSeats(SHOWING_ID);
                }
            });

        PrintResult("S-06 GetTakenSeats", CALLS + " calls with 96 seats taken", average);
        Assert.HasCount(SEATS_ON_SHOWING, taken);
    }
}
