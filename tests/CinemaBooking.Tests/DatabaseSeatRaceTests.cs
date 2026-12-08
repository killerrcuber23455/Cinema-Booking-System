// card 466: two real connections book the same seat at the same moment, against the separate test database (owner: akilesh)
// BookingConcurrencyTests uses a fake database, so there only the lock in BookingService can stop a double booking.
// here nothing is faked: the UNIQUE rule on booked_seats is what must refuse the second booking.
using CinemaBooking.Data;
using CinemaBooking.Models;
using Microsoft.Data.SqlClient;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Threading;

namespace CinemaBooking.Tests
{
    [DoNotParallelize]
    [TestClass]
    public class DatabaseSeatRaceTests
    {
        private const int SHOWING_ID = 1;

        // a race only shows up now and then, so each test repeats it
        private const int ROUNDS = 20;
        private const int MANY_CONNECTIONS = 6;
        private const int JOIN_TIMEOUT_MS = 30000;

        private string _connection_string = "";

        [TestInitialize]
        public void Setup()
        {
            string? value = Environment.GetEnvironmentVariable("CINEMA_TEST_DB");

            if (string.IsNullOrWhiteSpace(value) || !value.Contains("Test", StringComparison.OrdinalIgnoreCase))
            {
                Assert.Inconclusive("Set CINEMA_TEST_DB to a TEST database (name must contain Test).");
            }

            _connection_string = value;

            Run("DELETE FROM booked_seats; DELETE FROM bookings; DELETE FROM showings; DELETE FROM films;");
            Run("INSERT INTO films (id, title, genre, [year], duration_minutes, age_rating, description, poster_file) VALUES (1, 'Test Film', 'Drama', 2024, 100, 12, 'x', 'x.jpg');");
            Run("INSERT INTO showings VALUES (1, 1, 1, '2030-01-01 18:00', 250.00);");
        }

        [TestCleanup]
        public void Cleanup()
        {
            if (_connection_string == "")
            {
                return;
            }

            Run("DELETE FROM booked_seats; DELETE FROM bookings; DELETE FROM showings; DELETE FROM films;");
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

        private int Count(string sql)
        {
            using (SqlConnection connection = new SqlConnection(_connection_string))
            using (SqlCommand command = new SqlCommand(sql, connection))
            {
                connection.Open();
                return Convert.ToInt32(command.ExecuteScalar());
            }
        }

        private static Booking GuestBooking(string seat)
        {
            string reference = "CB-" + Guid.NewGuid().ToString("N").Substring(0, 6).ToUpper();

            return new Booking(0, reference, SHOWING_ID, null, "Kevin", "kevin@mail.com", "5712 3456",
                new string[] { seat }, 250m, 0, 0, BookingStatus.Confirmed, new DateTime(2026, 11, 1, 12, 0, 0));
        }

        // every thread has its own Database object, so each one opens its own connection.
        // the barrier is the start line: nobody saves until every thread is ready.
        // the result of each thread is its SaveBooking return value, or -100 if it crashed
        private int[] SaveTogether(string[] seat_per_thread)
        {
            int thread_count = seat_per_thread.Length;
            int[] results = new int[thread_count];
            Exception?[] crashes = new Exception?[thread_count];
            Thread[] threads = new Thread[thread_count];

            using (Barrier start_line = new Barrier(thread_count))
            {
                for (int index = 0; index < thread_count; index++)
                {
                    int thread_number = index;

                    threads[thread_number] = new Thread(() =>
                    {
                        try
                        {
                            Database database = new Database(_connection_string);
                            Booking booking = GuestBooking(seat_per_thread[thread_number]);

                            start_line.SignalAndWait();
                            results[thread_number] = database.SaveBooking(booking);
                        }
                        catch (Exception error)
                        {
                            results[thread_number] = -100;
                            crashes[thread_number] = error;
                        }
                    });
                    threads[thread_number].Start();
                }

                for (int index = 0; index < thread_count; index++)
                {
                    if (!threads[index].Join(JOIN_TIMEOUT_MS))
                    {
                        Assert.Fail("thread " + index + " did not finish, is it stuck?");
                    }
                }
            }

            for (int index = 0; index < thread_count; index++)
            {
                if (crashes[index] != null)
                {
                    Assert.Fail("thread " + index + " crashed: " + crashes[index]);
                }
            }

            return results;
        }

        private static int CountSaved(int[] results)
        {
            int saved = 0;
            for (int index = 0; index < results.Length; index++)
            {
                if (results[index] > 0)
                {
                    saved++;
                }
            }
            return saved;
        }

        private static int CountRefused(int[] results)
        {
            int refused = 0;
            for (int index = 0; index < results.Length; index++)
            {
                if (results[index] == -1)
                {
                    refused++;
                }
            }
            return refused;
        }

        [TestMethod]
        public void SaveBooking_TwoConnectionsSameSeat_OneSavedOneRefused()
        {
            for (int round = 0; round < ROUNDS; round++)
            {
                Run("DELETE FROM booked_seats; DELETE FROM bookings;");

                int[] results = SaveTogether(new string[] { "C5", "C5" });

                Assert.AreEqual(1, CountSaved(results), "round " + round + ": wrong number of saved bookings");
                Assert.AreEqual(1, CountRefused(results), "round " + round + ": the other one must get -1");

                // the refused booking was rolled back, so only one booking and one seat are in the database
                Assert.AreEqual(1, Count("SELECT COUNT(*) FROM bookings"), "round " + round);
                Assert.AreEqual(1, Count("SELECT COUNT(*) FROM booked_seats WHERE seat_code = 'C5'"), "round " + round);
            }
        }

        [TestMethod]
        public void SaveBooking_ManyConnectionsSameSeat_OnlyOneSaved()
        {
            for (int round = 0; round < ROUNDS; round++)
            {
                Run("DELETE FROM booked_seats; DELETE FROM bookings;");

                string[] wanted = new string[MANY_CONNECTIONS];
                for (int index = 0; index < MANY_CONNECTIONS; index++)
                {
                    wanted[index] = "C5";
                }

                int[] results = SaveTogether(wanted);

                Assert.AreEqual(1, CountSaved(results), "round " + round);
                Assert.AreEqual(MANY_CONNECTIONS - 1, CountRefused(results), "round " + round);
                Assert.AreEqual(1, Count("SELECT COUNT(*) FROM bookings"), "round " + round);
                Assert.AreEqual(1, Count("SELECT COUNT(*) FROM booked_seats"), "round " + round);
            }
        }

        [TestMethod]
        public void SaveBooking_TwoConnectionsDifferentSeats_BothSaved()
        {
            // the unique rule must not refuse people who want different seats
            for (int round = 0; round < ROUNDS; round++)
            {
                Run("DELETE FROM booked_seats; DELETE FROM bookings;");

                int[] results = SaveTogether(new string[] { "C5", "C6" });

                Assert.AreEqual(2, CountSaved(results), "round " + round);
                Assert.AreEqual(2, Count("SELECT COUNT(*) FROM bookings"), "round " + round);
                Assert.AreEqual(2, Count("SELECT COUNT(*) FROM booked_seats"), "round " + round);
            }
        }

        [TestMethod]
        public void SaveBooking_SameSeatAfterCancel_CanBeBookedAgain()
        {
            // a cancelled booking gives its seat back, so the next connection can take it
            Database first = new Database(_connection_string);
            int first_id = first.SaveBooking(GuestBooking("C5"));
            Assert.IsGreaterThan(0, first_id);
            Assert.IsTrue(first.CancelBooking(first_id));

            Database second = new Database(_connection_string);
            int second_id = second.SaveBooking(GuestBooking("C5"));

            Assert.IsGreaterThan(0, second_id);
            Assert.AreEqual(1, Count("SELECT COUNT(*) FROM booked_seats WHERE seat_code = 'C5'"));
        }
    }
}
