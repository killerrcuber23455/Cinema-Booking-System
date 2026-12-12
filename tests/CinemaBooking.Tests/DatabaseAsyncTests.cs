// tests for the async database methods the website awaits (card 479), against the separate test database (owner: divyesh)
// each async method must give the same answer as the plain method it sits beside
using CinemaBooking.Data;
using CinemaBooking.Models;
using Microsoft.Data.SqlClient;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Threading.Tasks;

namespace CinemaBooking.Tests
{
    [DoNotParallelize]
    [TestClass]
    public class DatabaseAsyncTests
    {
        private const int SHOWING_ID = 1;

        private string _connection_string = "";
        private IDatabase _database = null!;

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

        // leaves the test database as it was found
        [TestCleanup]
        public void Cleanup()
        {
            if (_connection_string == "")
            {
                return;
            }

            Run("DELETE FROM booked_seats; DELETE FROM bookings; DELETE FROM showings; DELETE FROM films;");
            Run("DELETE FROM members WHERE email LIKE 'async-%@test.com';");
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

        private int AddMember()
        {
            string email = "async-" + Guid.NewGuid().ToString("N").Substring(0, 8) + "@test.com";
            return _database.SaveMember(new Member(0, "Async Member", email, "5712 3456", Tier.Standard, 0, 0,
                DateTime.Now.AddMinutes(-1)));
        }

        private static Booking NewBooking(int? member_id, int minutes, int points_earned, params string[] seats)
        {
            string reference = "CB-" + Guid.NewGuid().ToString("N").Substring(0, 6).ToUpper();
            string guest_name = member_id.HasValue ? "" : "Guest Person";
            string guest_email = member_id.HasValue ? "" : "guest@example.com";
            string guest_phone = member_id.HasValue ? "" : "5700 0000";
            return new Booking(0, reference, SHOWING_ID, member_id, guest_name, guest_email, guest_phone, seats,
                250m * seats.Length, points_earned, 0, BookingStatus.Confirmed,
                new DateTime(2026, 11, 1, 12, 0, 0).AddMinutes(minutes));
        }

        [TestMethod]
        public async Task SaveBookingAsync_GuestBooking_SavesTheBookingAndItsSeats()
        {
            int new_id = await _database.SaveBookingAsync(NewBooking(null, 1, 0, "C6", "C5"));

            Assert.IsGreaterThan(0, new_id);
            Assert.AreEqual("C5,C6", string.Join(",", _database.GetTakenSeats(SHOWING_ID)));
        }

        [TestMethod]
        public async Task SaveBookingAsync_SeatAlreadyTaken_ReturnsMinusOneAndSavesNothing()
        {
            Assert.IsGreaterThan(0, _database.SaveBooking(NewBooking(null, 1, 0, "D1")));

            int new_id = await _database.SaveBookingAsync(NewBooking(null, 2, 0, "D2", "D1"));

            Assert.AreEqual(-1, new_id);
            Assert.AreEqual("D1", string.Join(",", _database.GetTakenSeats(SHOWING_ID)));
        }

        [TestMethod]
        public async Task SaveBookingAsync_MemberBooking_AddsThePointsInTheSameTransaction()
        {
            int member_id = AddMember();

            int new_id = await _database.SaveBookingAsync(NewBooking(member_id, 1, 25, "E1"));

            Assert.IsGreaterThan(0, new_id);
            Member? member = _database.GetMemberById(member_id);
            Assert.IsNotNull(member);
            Assert.AreEqual(25, member.Points);
            Assert.AreEqual(25, member.LifetimePoints);
        }

        [TestMethod]
        public async Task GetTakenSeatsAsync_GivesTheSameSeatsAsTheSyncVersion()
        {
            _database.SaveBooking(NewBooking(null, 1, 0, "A2", "A1"));
            int cancelled_id = _database.SaveBooking(NewBooking(null, 2, 0, "B1"));
            Assert.IsTrue(_database.CancelBooking(cancelled_id));

            string[] seats = await _database.GetTakenSeatsAsync(SHOWING_ID);

            Assert.AreEqual("A1,A2", string.Join(",", seats));
            Assert.AreEqual(string.Join(",", _database.GetTakenSeats(SHOWING_ID)), string.Join(",", seats));
        }

        [TestMethod]
        public async Task GetTakenSeatsAsync_ShowingWithNoBookings_ReturnsNothing()
        {
            Assert.IsEmpty(await _database.GetTakenSeatsAsync(SHOWING_ID));
        }

        [TestMethod]
        public async Task GetBookingsForMemberAsync_NewestFirstEachWithItsOwnSeats()
        {
            int member_id = AddMember();
            _database.SaveBooking(NewBooking(member_id, 1, 0, "A2", "A1"));
            _database.SaveBooking(NewBooking(member_id, 2, 0, "B1"));

            Booking[] bookings = await _database.GetBookingsForMemberAsync(member_id);

            Assert.HasCount(2, bookings);
            Assert.AreEqual("B1", string.Join(",", bookings[0].Seats));
            Assert.AreEqual("A1,A2", string.Join(",", bookings[1].Seats));
        }

        [TestMethod]
        public async Task GetBookingsForMemberAsync_MemberWithNoBookings_ReturnsNothing()
        {
            Assert.IsEmpty(await _database.GetBookingsForMemberAsync(AddMember()));
        }

        [TestMethod]
        public async Task AsyncMethods_DatabaseDown_GiveTheSameClearMessage()
        {
            IDatabase down = new Database(
                "Server=127.0.0.1,1;Database=CinemaBookingNoDb;User Id=none;Password=none;Connect Timeout=1;TrustServerCertificate=True;");

            InvalidOperationException error = await Assert.ThrowsExactlyAsync<InvalidOperationException>(
                () => down.GetTakenSeatsAsync(SHOWING_ID));

            StringAssert.Contains(error.Message, "could not be reached");
        }
    }
}
