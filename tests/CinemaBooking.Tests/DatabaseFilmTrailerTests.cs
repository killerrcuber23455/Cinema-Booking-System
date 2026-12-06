// tests that the trailer link of a film is saved and read back, against the separate test database (owner: kushal)
// card 485: the films table gets a trailer_url column and the film methods of Database use it
using CinemaBooking.Data;
using CinemaBooking.DataStructures;
using CinemaBooking.Models;
using Microsoft.Data.SqlClient;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;

namespace CinemaBooking.Tests
{
    [DoNotParallelize]
    [TestClass]
    public class DatabaseFilmTrailerTests
    {
        private const string LINK_A = "https://www.youtube.com/watch?v=sw7RElt-SvE";
        private const string LINK_B = "https://www.youtube.com/watch?v=2QKg5SZ_35I";

        private string _connection_string = "";
        private Database _database = null!;

        [TestInitialize]
        public void Setup()
        {
            string? value = Environment.GetEnvironmentVariable("CINEMA_TEST_DB");

            if (string.IsNullOrWhiteSpace(value) || !value.Contains("Test", StringComparison.OrdinalIgnoreCase))
            {
                Assert.Inconclusive("Set CINEMA_TEST_DB to a TEST database (name must contain Test).");
            }

            _connection_string = value;
            _database = new Database(_connection_string);

            Run("DELETE FROM booked_seats; DELETE FROM bookings; DELETE FROM showings; DELETE FROM films;");
        }

        // leaves the test database as it was found, so the test classes that run after this one find it clean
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

        private Film MakeFilm(int id, string trailer_url)
        {
            Film film = new Film(id, "Test Film " + id, "Drama", 2024, 100, 12, "a test film", "test.jpg");
            film.TrailerUrl = trailer_url;

            return film;
        }

        // reads the film back from the database the way the program does at start-up
        private Film LoadFilm(int id)
        {
            HashTable<int, Film> films = new HashTable<int, Film>();
            _database.LoadFilms(films);

            return films.Find(id)!;
        }
        [TestMethod]
        public void SaveFilm_WithATrailerLink_ReadsBackTheSameLink()
        {
            _database.SaveFilm(MakeFilm(1, LINK_A));

            Assert.AreEqual(LINK_A, LoadFilm(1).TrailerUrl);
        }

        [TestMethod]
        public void SaveFilm_WithoutATrailerLink_ReadsBackAnEmptyLink()
        {
            _database.SaveFilm(MakeFilm(1, ""));

            Assert.AreEqual("", LoadFilm(1).TrailerUrl);
        }

        [TestMethod]
        public void UpdateFilm_ChangesTheTrailerLink()
        {
            _database.SaveFilm(MakeFilm(1, LINK_A));

            Assert.IsTrue(_database.UpdateFilm(MakeFilm(1, LINK_B)));

            Assert.AreEqual(LINK_B, LoadFilm(1).TrailerUrl);
        }

        [TestMethod]
        public void UpdateFilm_WithAnEmptyLink_ClearsTheTrailerLink()
        {
            _database.SaveFilm(MakeFilm(1, LINK_A));

            Assert.IsTrue(_database.UpdateFilm(MakeFilm(1, "")));

            Assert.AreEqual("", LoadFilm(1).TrailerUrl);
        }
    }
}