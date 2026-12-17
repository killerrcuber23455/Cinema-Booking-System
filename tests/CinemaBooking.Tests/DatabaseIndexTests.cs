// checks that the database script made the three indexes, against the separate test database (owner: kushal)
// card 473: the indexes speed up the bookings of a member, the seats of a booking and the showings of a film
using Microsoft.Data.SqlClient;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;

namespace CinemaBooking.Tests
{
    [DoNotParallelize]
    [TestClass]
    public class DatabaseIndexTests
    {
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
        }

        // the columns of one index in order, with DESC after a column sorted from the newest, "" if there is no such index
        private string IndexColumns(string table_name, string index_name)
        {
            string columns = "";

            using (SqlConnection connection = new SqlConnection(_connection_string))
            using (SqlCommand command = new SqlCommand(
                "SELECT c.name, ic.is_descending_key " +
                "FROM sys.indexes i " +
                "JOIN sys.index_columns ic ON ic.object_id = i.object_id AND ic.index_id = i.index_id " +
                "JOIN sys.columns c ON c.object_id = ic.object_id AND c.column_id = ic.column_id " +
                "WHERE i.object_id = OBJECT_ID(@table_name) AND i.name = @index_name " +
                "ORDER BY ic.key_ordinal",
                connection))
            {
                command.Parameters.AddWithValue("@table_name", table_name);
                command.Parameters.AddWithValue("@index_name", index_name);
                connection.Open();

                using (SqlDataReader reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        if (columns != "")
                        {
                            columns = columns + ",";
                        }
                        columns = columns + reader.GetString(0);
                        if (reader.GetBoolean(1))
                        {
                            columns = columns + " DESC";
                        }
                    }
                }
            }

            return columns;
        }

        [TestMethod]
        public void Bookings_HasAnIndexOnMemberThenNewestFirst()
        {
            Assert.AreEqual("member_id,created_at DESC", IndexColumns("bookings", "ix_bookings_member_created"));
        }

        [TestMethod]
        public void BookedSeats_HasAnIndexOnBooking()
        {
            Assert.AreEqual("booking_id", IndexColumns("booked_seats", "ix_booked_seats_booking"));
        }

        [TestMethod]
        public void Showings_HasAnIndexOnFilm()
        {
            Assert.AreEqual("film_id", IndexColumns("showings", "ix_showings_film"));
        }
    }
}