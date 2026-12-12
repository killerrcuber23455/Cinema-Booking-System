// BUG-18: GetHighestShowingId reads the highest showing id, past showings included, against the separate test database (owner: divyesh)
using CinemaBooking.Data;
using Microsoft.Data.SqlClient;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;

namespace CinemaBooking.Tests
{
    [DoNotParallelize]
    [TestClass]
    public class DatabaseHighestShowingIdTests
    {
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

        [TestMethod]
        public void GetHighestShowingId_PastShowings_AreCounted()
        {
            Run("INSERT INTO showings VALUES (3, 1, 1, '2020-01-01 18:00', 250.00);");
            Run("INSERT INTO showings VALUES (7, 1, 1, '2020-01-02 18:00', 250.00);");
            Run("INSERT INTO showings VALUES (5, 1, 1, '2030-01-01 18:00', 250.00);");

            Assert.AreEqual(7, _database.GetHighestShowingId());
        }

        [TestMethod]
        public void GetHighestShowingId_NoShowings_IsZero()
        {
            Assert.AreEqual(0, _database.GetHighestShowingId());
        }
    }
}
