// tests the date of birth update and the film age rating lookup against the separate test database (owner: kushal)
// card 507: Database.UpdateMemberDateOfBirth and Database.GetFilmAgeRating
using CinemaBooking.Data;
using CinemaBooking.Models;
using Microsoft.Data.SqlClient;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;

namespace CinemaBooking.Tests
{
    [DoNotParallelize]
    [TestClass]
    public class DatabaseAgeRuleTests
    {
        private const string CLEAN_SQL = "DELETE FROM members WHERE email LIKE 'age-%@test.com'; DELETE FROM films WHERE id IN (9001, 9002);";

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
            Run(CLEAN_SQL);
        }

        // leaves the test database as it was found
        [TestCleanup]
        public void Cleanup()
        {
            if (_connection_string == "")
            {
                return;
            }

            Run(CLEAN_SQL);
        }

        private void Run(string sql)
        {
            using (SqlConnection connection = new SqlConnection(_connection_string))
            {
                connection.Open();
                using (SqlCommand command = new SqlCommand(sql, connection))
                {
                    command.ExecuteNonQuery();
                }
            }
        }

        private int SaveMemberWith(string email, DateTime? date_of_birth)
        {
            Member member = new Member(0, "Age Test", email, "5551234567", Tier.Standard, 0, 0, DateTime.Now);
            member.DateOfBirth = date_of_birth;
            return _database.SaveMember(member);
        }
        [TestMethod]
        public void UpdateMemberDateOfBirth_SetsTheDate()
        {
            int id = SaveMemberWith("age-a@test.com", null);
            Assert.IsTrue(_database.UpdateMemberDateOfBirth(id, new DateTime(2005, 6, 1)));
            Assert.AreEqual(new DateTime(2005, 6, 1), _database.GetMemberById(id)!.DateOfBirth);
        }

        [TestMethod]
        public void UpdateMemberDateOfBirth_Null_ClearsTheDate()
        {
            int id = SaveMemberWith("age-b@test.com", new DateTime(2005, 6, 1));
            Assert.IsTrue(_database.UpdateMemberDateOfBirth(id, null));
            Assert.IsNull(_database.GetMemberById(id)!.DateOfBirth);
        }

        [TestMethod]
        public void UpdateMemberDateOfBirth_UnknownMember_ReturnsFalse()
        {
            Assert.IsFalse(_database.UpdateMemberDateOfBirth(-5, new DateTime(2005, 6, 1)));
        }

        [TestMethod]
        public void GetFilmAgeRating_ReturnsTheRatingOfTheFilm()
        {
            Assert.IsTrue(_database.SaveFilm(new Film(9001, "Age Test Film", "Drama", 2024, 100, 15, "A film for the age tests.", "x.jpg")));
            Assert.AreEqual(15, _database.GetFilmAgeRating(9001));
        }

        [TestMethod]
        public void GetFilmAgeRating_UnknownFilm_ReturnsMinusOne()
        {
            Assert.AreEqual(-1, _database.GetFilmAgeRating(9002));
        }
    }
}