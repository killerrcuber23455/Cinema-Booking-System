// tests that GetBookingsForMember gives every booking its own seats, against the separate test database (owner: kushal)
// card 474: the seats of all the bookings are loaded in one query, these tests pin down what must stay the same
using CinemaBooking.Data;
using CinemaBooking.Models;
using Microsoft.Data.SqlClient;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Diagnostics;

namespace CinemaBooking.Tests
{
    [DoNotParallelize]
    [TestClass]
    public class DatabaseBookingSeatsTests
    {
        private const int SHOWING_ID = 1;

        private string _connection_string = "";
        private IDatabase _database = null!;

        public TestContext TestContext { get; set; } = null!;

        [TestInitialize]
        public void Setup()
        {
            string? value = Environment.GetEnvironmentVariable("CINEMA_TEST_DB");

            if (string.IsNullOrWhiteSpace(value) || !value.Contains("Test", StringComparison.OrdinalIgnoreCase))
            {
                Assert.Inconclusive("Set CINEMA_TEST_DB to a TEST database (name must contain Test).");
            }

            _connection_string = value;
            _database = TestDatabase.Create(_connection_string);

            Run("DELETE FROM booked_seats; DELETE FROM bookings; DELETE FROM showings; DELETE FROM films;");
            Run("INSERT INTO films (id, title, genre, [year], duration_minutes, age_rating, description, poster_file) VALUES (1, 'Test Film', 'Drama', 2024, 100, 12, 'x', 'x.jpg');");
            Run("INSERT INTO showings VALUES (1, 1, 1, '2030-01-01 18:00', 250.00);");
        }

        // leaves the test database as it was found, so the test classes that run after this one find no leftover seats
        [TestCleanup]
        public void Cleanup()
        {
            if (_connection_string == "")
            {
                return;
            }

            Run("DELETE FROM booked_seats; DELETE FROM bookings; DELETE FROM showings; DELETE FROM films;");
            Run("DELETE FROM members WHERE email LIKE 'seats-%@test.com';");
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

        // a new member with an email nobody else has
        private int AddMember()
        {
            string email = "seats-" + Guid.NewGuid().ToString("N").Substring(0, 8) + "@test.com";
            return _database.SaveMember(new Member(0, "Test Member", email, "5712 3456", Tier.Standard, 0, 0,
                DateTime.Now.AddMinutes(-1)));
        }

        // saves a confirmed booking of the member, minutes decides how new it is
        private int AddBooking(int member_id, int minutes, params string[] seats)
        {
            string reference = "CB-" + Guid.NewGuid().ToString("N").Substring(0, 6).ToUpper();
            Booking booking = new Booking(0, reference, SHOWING_ID, member_id, "", "", "", seats,
                250m * seats.Length, 0, 0, BookingStatus.Confirmed,
                new DateTime(2026, 11, 1, 12, 0, 0).AddMinutes(minutes));

            int new_id = _database.SaveBooking(booking);
            Assert.IsGreaterThan(0, new_id);
            return new_id;
        }

        // a different seat for each number: A1 to A12, B1 to B12 and so on
        private static string SeatFor(int number)
        {
            return ((char)('A' + number / 12)).ToString() + ((number % 12) + 1);
        }

        [TestMethod]
        public void GetBookingsForMember_SeveralBookings_EachHasItsOwnSeatsInOrder()
        {
            int member_id = AddMember();
            AddBooking(member_id, 1, "A2", "A1");
            AddBooking(member_id, 2, "B1");
            AddBooking(member_id, 3, "C3", "C1", "C2");

            Booking[] bookings = _database.GetBookingsForMember(member_id);

            // newest first, and the seats of each booking in seat code order
            Assert.HasCount(3, bookings);
            Assert.AreEqual("C1,C2,C3", string.Join(",", bookings[0].Seats));
            Assert.AreEqual("B1", string.Join(",", bookings[1].Seats));
            Assert.AreEqual("A1,A2", string.Join(",", bookings[2].Seats));
        }

        [TestMethod]
        public void GetBookingsForMember_CancelledBooking_HasNoSeats()
        {
            int member_id = AddMember();
            int first_id = AddBooking(member_id, 1, "A1", "A2");
            AddBooking(member_id, 2, "B1");
            Assert.IsTrue(_database.CancelBooking(first_id));

            Booking[] bookings = _database.GetBookingsForMember(member_id);

            Assert.HasCount(2, bookings);
            Assert.AreEqual("B1", string.Join(",", bookings[0].Seats));
            Assert.AreEqual(BookingStatus.Cancelled, bookings[1].Status);
            Assert.IsEmpty(bookings[1].Seats);
        }
        [TestMethod]
        public void GetBookingsForMember_OtherMembersSeats_AreNotMixedIn()
        {
            int member_id = AddMember();
            int other_id = AddMember();
            AddBooking(member_id, 1, "A1");
            AddBooking(other_id, 2, "D1", "D2");

            Booking[] bookings = _database.GetBookingsForMember(member_id);

            Assert.HasCount(1, bookings);
            Assert.AreEqual("A1", string.Join(",", bookings[0].Seats));
        }

        [TestMethod]
        public void GetBookingsForMember_MemberWithNoBookings_ReturnsNothing()
        {
            Assert.IsEmpty(_database.GetBookingsForMember(AddMember()));
        }

        // also prints how long the call took, so the time before and after the change can be compared
        [TestMethod]
        public void GetBookingsForMember_FiftyBookings_EachHasItsOwnSeat()
        {
            int member_id = AddMember();
            for (int number = 0; number < 50; number++)
            {
                AddBooking(member_id, number, SeatFor(number));
            }

            // one call first so the connection is already warm when the time is taken
            _database.GetBookingsForMember(member_id);

            Stopwatch watch = Stopwatch.StartNew();
            Booking[] bookings = _database.GetBookingsForMember(member_id);
            watch.Stop();
            TestContext.WriteLine("GetBookingsForMember with 50 bookings took " + watch.Elapsed.TotalMilliseconds + " ms");

            Assert.HasCount(50, bookings);
            for (int index = 0; index < 50; index++)
            {
                // newest first, so the last one saved comes first
                Assert.AreEqual(SeatFor(49 - index), string.Join(",", bookings[index].Seats));
            }
        }
    }
}