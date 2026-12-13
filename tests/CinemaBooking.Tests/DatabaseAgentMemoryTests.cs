// tests that the agent facts are saved and read back, against the separate test database (owner: shankar)
// card 501: the agent_memory table and the two data methods
using CinemaBooking.Data;
using CinemaBooking.Models;
using Microsoft.Data.SqlClient;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;

namespace CinemaBooking.Tests
{
    [DoNotParallelize]
    [TestClass]
    public class DatabaseAgentMemoryTests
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
            Clean();
        }

        [TestCleanup]
        public void Cleanup()
        {
            Clean();
        }

        // leaves the test database as it was found
        private void Clean()
        {
            if (_connection_string == "")
            {
                return;
            }

            Run("DELETE FROM agent_memory WHERE member_id IN (SELECT id FROM members WHERE email LIKE 'mem-%@test.com');");
            Run("DELETE FROM members WHERE email LIKE 'mem-%@test.com';");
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

        private int SaveMember(string email)
        {
            return _database.SaveMember(new Member(0, "Mem Test", email, "5551234567", Tier.Standard, 0, 0, DateTime.Now));
        }

        [TestMethod]
        public void GetLastAgentFacts_ReturnsTheNewestFiveFirst()
        {
            int member_id = SaveMember("mem-a@test.com");
            for (int index = 1; index <= 7; index++)
            {
                _database.SaveAgentFact(member_id, "fact " + index, DateTime.Now.AddSeconds(index));
            }

            string[] facts = _database.GetLastAgentFacts(member_id, 5);

            Assert.AreEqual(5, facts.Length);
            Assert.AreEqual("fact 7", facts[0]);
            Assert.AreEqual("fact 3", facts[4]);
        }

        [TestMethod]
        public void GetLastAgentFacts_AnotherMember_GetsOnlyTheirOwn()
        {
            int ann_id = SaveMember("mem-b@test.com");
            int ben_id = SaveMember("mem-c@test.com");
            _database.SaveAgentFact(ann_id, "likes genre Drama", DateTime.Now);
            _database.SaveAgentFact(ben_id, "usual screen 2", DateTime.Now);

            string[] facts = _database.GetLastAgentFacts(ann_id, 5);

            Assert.AreEqual(1, facts.Length);
            Assert.AreEqual("likes genre Drama", facts[0]);
        }

        [TestMethod]
        public void GetLastAgentFacts_NoFacts_GivesAnEmptyArray()
        {
            int member_id = SaveMember("mem-d@test.com");

            Assert.AreEqual(0, _database.GetLastAgentFacts(member_id, 5).Length);
        }
    }
}
