// in admin mode the context line tells the model that planning showings and prices is its job (card 510) (owner: divyesh)
// written before the code, so they fail first (red) and pass after (green)
// without it the model read "only answer about films, showings, bookings and points" as a reason to refuse "add a showing"
using CinemaBooking.Agent;
using CinemaBooking.DataStructures;
using CinemaBooking.Models;
using CinemaBooking.Services;
using CinemaBooking.Tests.Fakes;

namespace CinemaBooking.Tests
{
    [TestClass]
    public class AgentAdminContextTests
    {
        private readonly HashTable<int, Film> _films = new HashTable<int, Film>();
        private readonly ShowingTable _showing_table = new ShowingTable();
        private readonly FakeDatabase _database = new FakeDatabase();
        private readonly FakeUserRepository _user_repository = new FakeUserRepository();

        private async Task<string> ContextLineFor(Role role)
        {
            FakeAiClient ai = new FakeAiClient(AiReply.Ok("hello"));
            Tools tools = new Tools(new FilmService(_films), new ShowingService(_showing_table), new BookingService(_database, _showing_table),
                _database, _user_repository);
            AgentLoop loop = new AgentLoop(ai, tools, new MemoryQueue(), _user_repository, TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(10));

            await loop.RunAsync("add a showing", new AgentSession(role, null, 1), CancellationToken.None);

            Assert.AreEqual("system", ai.LastMessages[1].Role);
            return ai.LastMessages[1].Text;
        }

        [TestMethod]
        public async Task ContextLine_Admin_SaysAddingShowingsAndPricesIsAllowed()
        {
            string line = await ContextLineFor(Role.Admin);

            StringAssert.Contains(line, "The person is the cinema admin");
            StringAssert.Contains(line, "search_films");
            StringAssert.Contains(line, "prepare_showing");
            StringAssert.Contains(line, "suggest_price");
            StringAssert.Contains(line, "Confirm");
        }

        [TestMethod]
        [DataRow(Role.Guest)]
        [DataRow(Role.Customer)]
        [DataRow(Role.Staff)]
        public async Task ContextLine_NotAdmin_SaysNothingAboutAdminArms(Role role)
        {
            string line = await ContextLineFor(role);

            Assert.IsFalse(line.Contains("cinema admin"), role + " should not be told they are the admin");
            Assert.IsFalse(line.Contains("prepare_showing"), role + " should not hear about prepare_showing");
        }

        [TestMethod]
        public async Task SystemPrompt_Admin_StaysTheSameFirstLine()
        {
            FakeAiClient ai = new FakeAiClient(AiReply.Ok("hello"));
            Tools tools = new Tools(new FilmService(_films), new ShowingService(_showing_table), new BookingService(_database, _showing_table),
                _database, _user_repository);
            AgentLoop loop = new AgentLoop(ai, tools, new MemoryQueue(), _user_repository, TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(10));

            await loop.RunAsync("hi", new AgentSession(Role.Admin, null, 1), CancellationToken.None);

            StringAssert.StartsWith(ai.LastMessages[0].Text, "You are the Île Cinema assistant. Only answer about films, showings, bookings and points.");
        }
    }
}
