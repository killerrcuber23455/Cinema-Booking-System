// tests that the TMDB id of a film is saved and read back by ADO.NET and by EF Core, against the separate test database (owner: kushal)
// card 485: the films table gets a nullable tmdb_id column with a unique index on the ids that are filled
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
    public class DatabaseFilmTmdbIdTests
    {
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

        private Film MakeFilm(int id, int? tmdb_id)
        {
            Film film = new Film(id, "Test Film " + id, "Drama", 2024, 100, 12, "a test film", "test.jpg");
            film.TmdbId = tmdb_id;

            return film;
        }

        // reads the film back from the given database the way the program does at start-up
        private static Film LoadFilm(IDatabase database, int id)
        {
            HashTable<int, Film> films = new HashTable<int, Film>();
            database.LoadFilms(films);

            return films.Find(id)!;
        }

        [TestMethod]
        public void SaveFilm_WithATmdbId_ReadsBackTheSameId()
        {
            _database.SaveFilm(MakeFilm(1, 603));

            Assert.AreEqual(603, LoadFilm(_database, 1).TmdbId);
        }

        [TestMethod]
        public void SaveFilm_WithoutATmdbId_ReadsBackNull()
        {
            _database.SaveFilm(MakeFilm(1, null));

            Assert.IsNull(LoadFilm(_database, 1).TmdbId);
        }

        [TestMethod]
        public void UpdateFilm_ChangesTheTmdbId()
        {
            _database.SaveFilm(MakeFilm(1, null));

            _database.UpdateFilm(MakeFilm(1, 77));

            Assert.AreEqual(77, LoadFilm(_database, 1).TmdbId);
        }

        [TestMethod]
        public void UpdateFilm_WithNull_ClearsTheTmdbId()
        {
            _database.SaveFilm(MakeFilm(1, 77));

            _database.UpdateFilm(MakeFilm(1, null));

            Assert.IsNull(LoadFilm(_database, 1).TmdbId);
        }

        [TestMethod]
        public void SaveFilm_SameTmdbIdOnAnotherFilm_IsRefused()
        {
            Assert.IsTrue(_database.SaveFilm(MakeFilm(1, 603)));

            Assert.IsFalse(_database.SaveFilm(MakeFilm(2, 603)));
        }

        [TestMethod]
        public void LoadFilms_WithEf_ReadsTheSameTmdbIds()
        {
            _database.SaveFilm(MakeFilm(1, 603));
            _database.SaveFilm(MakeFilm(2, null));
            IDatabase ef_database = DatabaseFactory.Create(DataAccessKind.Ef, _connection_string);

            Assert.AreEqual(603, LoadFilm(ef_database, 1).TmdbId);
            Assert.IsNull(LoadFilm(ef_database, 2).TmdbId);
        }
    }
}