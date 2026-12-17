// BUG-20: the person sees a plain sentence above the booking card, never the raw text of prepare_booking (owner: divyesh)
// the card already shows the film, time, seats and price, so the chat bubble only gives the price line and any warning
using CinemaBooking.Agent;
using CinemaBooking.DataStructures;
using CinemaBooking.Models;
using CinemaBooking.Services;
using CinemaBooking.Tests.Fakes;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CinemaBooking.Tests
{
    [TestClass]
    public class AgentProposalTextTests
    {
        // far in the future, so these tests never go out of date
        private static readonly DateTime LATER = new DateTime(2099, 1, 5, 18, 0, 0);

        private readonly HashTable<int, Film> _films = new HashTable<int, Film>();
        private readonly ShowingTable _showing_table = new ShowingTable();
        private readonly FakeDatabase _database = new FakeDatabase();
        private readonly FakeUserRepository _user_repository = new FakeUserRepository();

        private async Task<AgentResult> PrepareAsAGuest()
        {
            _films.Add(3, new Film(3, "Jaws", "Thriller", 1975, 124, 0, "a film", ""));
            _showing_table.AddShowing(new Showing(2, 3, 1, LATER, 200m, new SeatGrid(8, 12)));
            Tools tools = new Tools(new FilmService(_films), new ShowingService(_showing_table),
                new BookingService(_database, _showing_table), _database, _user_repository);
            FakeAiClient ai = new FakeAiClient(
                AiReply.ArmCall("prepare_booking", new AgentInput[] { new AgentInput("showing_id", "2"), new AgentInput("seat_codes", "D6,D7") }),
                AiReply.Ok("not used, the loop stops at a proposal"));
            AgentLoop loop = new AgentLoop(ai, tools, new MemoryQueue(), _user_repository);

            return await loop.RunAsync("two seats please", new AgentSession(Role.Guest, null), CancellationToken.None);
        }

        [TestMethod]
        public async Task RunAsync_Proposal_HasNoRawToolText()
        {
            AgentResult result = await PrepareAsAGuest();

            Assert.IsNotNull(result.Proposal);
            Assert.IsFalse(result.Text.Contains("proposal, not booked yet"), result.Text);
            Assert.IsFalse(result.Text.Contains(" | "), result.Text);
        }

        [TestMethod]
        public async Task RunAsync_Proposal_SaysNothingIsBookedUntilConfirm()
        {
            AgentResult result = await PrepareAsAGuest();

            StringAssert.Contains(result.Text, "nothing is booked until you press Confirm");
        }

        [TestMethod]
        public async Task RunAsync_Proposal_StillGivesThePriceLine()
        {
            AgentResult result = await PrepareAsAGuest();

            StringAssert.Contains(result.Text, "you pay Rs 400.00 (no discount)");
        }

        // guards, they pass before and after the fix

        [TestMethod]
        public async Task RunAsync_Proposal_CardStillHasTheDetails()
        {
            AgentResult result = await PrepareAsAGuest();

            Assert.AreEqual("Jaws", result.Proposal!.FilmTitle);
            Assert.AreEqual(400m, result.Proposal.TotalPrice);
            Assert.AreEqual(2, result.Proposal.SeatCodes.Length);
        }

        [TestMethod]
        public void Run_PrepareBooking_ToolTextIsUnchangedForTheModel()
        {
            _films.Add(3, new Film(3, "Jaws", "Thriller", 1975, 124, 0, "a film", ""));
            _showing_table.AddShowing(new Showing(2, 3, 1, LATER, 200m, new SeatGrid(8, 12)));
            Tools tools = new Tools(new FilmService(_films), new ShowingService(_showing_table),
                new BookingService(_database, _showing_table), _database, _user_repository);

            string result = tools.Run("prepare_booking",
                new AgentInput[] { new AgentInput("showing_id", "2"), new AgentInput("seat_codes", "D6,D7") },
                new AgentSession(Role.Guest, null));

            StringAssert.StartsWith(result, "proposal, not booked yet: Jaws");
        }
    }
}
