// tests that loading future showings skips old ones and still marks taken seats, against the separate test database (owner: shankar)
using CinemaBooking.Data;
using CinemaBooking.DataStructures;
using CinemaBooking.Models;
using Microsoft.Data.SqlClient;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Diagnostics;

namespace CinemaBooking.Tests
{
    [DoNotParallelize]
    [TestClass]
    public class DatabaseFutureShowingsTests
    {
        // how many old and how many coming showings the test database gets, so the cost shows as a number
        private const int PAST_COUNT = 1000;
        private const int FUTURE_COUNT = 5;

        private string _connection_string = "";

        // held as IDatabase the services use it what way
        private IDatabase _database = null!;
        public TestContext TestContext { get; set; } = null!;

        [TestInitialize]
        public void SetUp()
        {
            string? value = Environment.GetEnvironmentVariable("CINEMA_TEST_DB");
            if (string.IsNullOrWhiteSpace(value) || !value.Contains("Test", StringComparison.OrdinalIgnoreCase))
            {
                Assert.Inconclusive("Set CINEMA_TEST_DB to a TEST database (name must contain Test).");
            }
            _connection_string = value;
            _database = new Database(_connection_string);

            Run("DELETE FROM booked_seats; DELETE FROM bookings; DELETE FROM showings; DELETE FROM films;");

            // saved through the database class, which names its columns, so a new column in the films table cannot break the test
            bool is_film_saved = _database.SaveFilm(new Film(1, "Test Film", "Drama", 2024, 100, 12, "x", "x.jpg"));
            Assert.IsTrue(is_film_saved, "the test film could not be saved");
        }

        private void Run(string sql)
        {
            using (SqlConnection connection = new SqlConnection(_connection_string))
            using (SqlCommand command = new SqlCommand(sql, connection))
            {
                connection.Open();
                command.ExecuteNonQuery();
            }
        }
        // a showing that cannot be saved would make a test pass or fail for the wrong reason, so it stops the test
        private void SaveShowingOrFail(int id, int screen_id, DateTime starts_at)
        {
            bool is_saved = _database.SaveShowing(new Showing(id, 1, screen_id, starts_at, 8.50m, new SeatGrid(8, 12)));
            Assert.IsTrue(is_saved, "the test showing " + id + " could not be saved");
        }

        private void SaveConfirmedBooking(string reference, int showing_id, string seat)
        {
            Booking booking = new Booking(0, reference, showing_id, null, "Guest", "g@x.com", "5712345",
                new string[] { seat }, 8.50m, 0, 0, BookingStatus.Confirmed, DateTime.Now.AddMinutes(-1));
            int new_id = _database.SaveBooking(booking);
            Assert.AreNotEqual(-1, new_id, "the test booking " + reference + " could not be saved");
        }

        private void SavePastAndFutureShowings()
        {
            DateTime now = DateTime.Now;
            for (int i = 0; i < PAST_COUNT; i++)
            {
                //one hour apart on the same screen, so the screen is never used twice in the same time
                SaveShowingOrFail(100 + i, 1, now.AddHours(-(i + 1)));
            }
            for (int i = 0; i < FUTURE_COUNT; i++)
            {
                SaveShowingOrFail(1 + i, 1, now.AddHours(i + 1));
            }
        }

        // the "before" number: the old method keeps loading everything, and other code and tests still use it
        [TestMethod]
        public void LoadShowings_ManyPastShowings_StillLoadsEveryShowing()
        {
            SavePastAndFutureShowings();
            ShowingTable table = new ShowingTable();

            Stopwatch timer = Stopwatch.StartNew();
            int loaded = _database.LoadShowings(table);
            timer.Stop();

            TestContext.WriteLine("LoadShowings: " + loaded + " showings loaded in " + timer.ElapsedMilliseconds + " ms");
            Assert.AreEqual(PAST_COUNT + FUTURE_COUNT, loaded);
        }

        [TestMethod]
        public void LoadFutureShowings_ManyPastShowings_LoadsOnlyTheFutureOnes()
        {
            SavePastAndFutureShowings();
            ShowingTable table = new ShowingTable();

            Stopwatch timer = Stopwatch.StartNew();
            int loaded = _database.LoadFutureShowings(table, DateTime.Now);
            timer.Stop();

            TestContext.WriteLine("LoadFutureShowings: " + loaded + " showings loaded in " + timer.ElapsedMilliseconds + " ms");
            Assert.AreEqual(FUTURE_COUNT, loaded, "showings loaded: " + loaded + " (old showings in the database: " + PAST_COUNT + ")");
        }

        [TestMethod]
        public void LoadFutureShowings_ShowingStartsExactlyAtFromTime_IsNotLoaded()
        {
            DateTime from_time = new DateTime(2030, 1, 1, 12, 0, 0);
            SaveShowingOrFail(1, 1, from_time.AddSeconds(-1));
            SaveShowingOrFail(2, 1, from_time);
            SaveShowingOrFail(3, 1, from_time.AddSeconds(1));
            ShowingTable table = new ShowingTable();

            int loaded = _database.LoadFutureShowings(table, from_time);

            Assert.AreEqual(1, loaded, "showings loaded: " + loaded + ", only the one a second after from_time should load");
            Assert.IsNull(table.FindShowing(2), "a showing that starts exactly at from_time counts as started");
        }

        [TestMethod]
        public void LoadFutureShowings_FutureShowingWithBooking_MarksTheTakenSeat()
        {
            SaveShowingOrFail(1, 1, DateTime.Now.AddHours(2));
            SaveConfirmedBooking("T-0011", 1, "D4");
            ShowingTable table = new ShowingTable();

            int loaded = _database.LoadFutureShowings(table, DateTime.Now);

            Assert.AreEqual(1, loaded);
            SeatGrid? grid = table.GetGrid(1);
            Assert.IsNotNull(grid);
            Assert.IsFalse(grid.IsSeatFree("D4"));
            Assert.IsTrue(grid.IsSeatFree("D5"));
        }

        [TestMethod]
        public void LoadFutureShowings_PastShowingWithBooking_ShowingIsNotLoadedButBookingIsKept()
        {
            SaveShowingOrFail(1, 1, DateTime.Now.AddHours(-5));
            SaveConfirmedBooking("T-0010", 1, "C5");
            ShowingTable table = new ShowingTable();

            int loaded = _database.LoadFutureShowings(table, DateTime.Now);

            Assert.AreEqual(0, loaded, "showings loaded: " + loaded);
            Booking? booking = _database.FindBooking("T-0010");
            Assert.IsNotNull(booking);
            Assert.AreEqual(1, booking.ShowingId);
            Assert.AreEqual("C5", booking.Seats[0]);
        }

        [TestMethod]
        public void FindShowingForDisplay_PastShowing_GivesFilmAndTimeEvenThoughItIsNotLoaded()
        {
            DateTime starts_at = new DateTime(2020, 5, 1, 18, 0, 0);
            SaveShowingOrFail(1, 1, starts_at);

            Showing? found = _database.FindShowingForDisplay(1);

            Assert.IsNotNull(found, "a past showing must still be found one at a time");
            Assert.AreEqual(1, found.FilmId);
            Assert.AreEqual(starts_at, found.StartsAt);
        }

        [TestMethod]
        public void FindShowingForDisplay_IdThatExistsNowhere_GivesNull()
        {
            Assert.IsNull(_database.FindShowingForDisplay(999));
        }
    }
}
