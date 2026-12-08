// tests that the date of birth of a member is saved and read back, against the separate test database (owner: kushal)
// card 507: the members table gets a date_of_birth column and the member methods of Database use it
using CinemaBooking.Data;
using CinemaBooking.Models;
using Microsoft.Data.SqlClient;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;

namespace CinemaBooking.Tests
{
    [DoNotParallelize]
    [TestClass]
    public class DatabaseMemberTests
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
            Run("DELETE FROM members WHERE email LIKE 'dob-%@test.com';");
        }

        // leaves the test database as it was found
        [TestCleanup]
        public void Cleanup()
        {
            if (_connection_string == "")
            {
                return;
            }

            Run("DELETE FROM members WHERE email LIKE 'dob-%@test.com';");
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

        private static Member MakeMember(string email, DateTime? date_of_birth)
        {
            Member member = new Member(0, "Dob Test", email, "5551234567", Tier.Standard, 0, 0, DateTime.Now);
            member.DateOfBirth = date_of_birth;
            return member;
        }
        [TestMethod]
        public void SaveMember_WithDateOfBirth_GetMemberByIdReadsItBack()
        {
            int id = _database.SaveMember(MakeMember("dob-a@test.com", new DateTime(2010, 3, 15)));
            Assert.IsTrue(id > 0);
            Member? found = _database.GetMemberById(id);
            Assert.IsNotNull(found);
            Assert.AreEqual(new DateTime(2010, 3, 15), found!.DateOfBirth);
        }

        [TestMethod]
        public void SaveMember_WithoutDateOfBirth_ReadsBackEmpty()
        {
            int id = _database.SaveMember(MakeMember("dob-b@test.com", null));
            Assert.IsTrue(id > 0);
            Assert.IsNull(_database.GetMemberById(id)!.DateOfBirth);
        }

        [TestMethod]
        public void GetAllMembers_HasTheDateOfBirthOfEachMember()
        {
            _database.SaveMember(MakeMember("dob-c@test.com", new DateTime(1999, 12, 31)));
            _database.SaveMember(MakeMember("dob-d@test.com", null));
            int checked_count = 0;
            foreach (Member member in _database.GetAllMembers())
            {
                if (member.Email == "dob-c@test.com")
                {
                    Assert.AreEqual(new DateTime(1999, 12, 31), member.DateOfBirth);
                    checked_count++;
                }
                if (member.Email == "dob-d@test.com")
                {
                    Assert.IsNull(member.DateOfBirth);
                    checked_count++;
                }
            }
            Assert.AreEqual(2, checked_count);
        }
    }
}