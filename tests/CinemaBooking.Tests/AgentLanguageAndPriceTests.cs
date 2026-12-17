// tests for card 512: the language rule, the kind refusal and the price line (owner: shankar)
// written before the code (red). a fake ai cannot prove that a real model obeys the sentences, so the tests check
// that every role gets them in the second system line. the price line is built in C# from the proposal fields,
// so that part is tested exactly. the three guard tests pass on purpose
using System.Globalization;
using CinemaBooking.Agent;
using CinemaBooking.DataStructures;
using CinemaBooking.Models;
using CinemaBooking.Services;
using CinemaBooking.Tests.Fakes;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CinemaBooking.Tests
{
    [TestClass]
    public class AgentLanguageAndPriceTests
    {
        private const string SYSTEM_ROLE = "system";
        private const string TOOL_ROLE = "tool";
        private const string REFUSED_TEXT = "this is not allowed for your role";
        private const string KIND_ANSWER = "Only cinema staff can see that.";

        // far in the future, so these tests never go out of date
        private static readonly DateTime LATER = new DateTime(2099, 1, 5, 18, 0, 0);

        private readonly HashTable<int, Film> _films = new HashTable<int, Film>();
        private readonly ShowingTable _showing_table = new ShowingTable();
        private readonly FakeDatabase _database = new FakeDatabase();
        private readonly FakeUserRepository _user_repository = new FakeUserRepository();
        private readonly MemoryQueue _memory = new MemoryQueue();

        private AgentLoop MakeLoop(IAiClient ai)
        {
            _films.Add(3, new Film(3, "Jaws", "Thriller", 1975, 124, 12, "a film", ""));
            _showing_table.AddShowing(new Showing(2, 3, 1, LATER, 200m, new SeatGrid(8, 12)));

            Tools tools = new Tools(new FilmService(_films), new ShowingService(_showing_table),
                new BookingService(_database, _showing_table), _database, _user_repository);

            return new AgentLoop(ai, tools, _memory, _user_repository);
        }

        private static string SecondSystemLine(FakeAiClient ai)
        {
            if (ai.LastMessages.Length < 2 || ai.LastMessages[1].Role != SYSTEM_ROLE)
            {
                return "";
            }

            return ai.LastMessages[1].Text;
        }

        private static string Money(decimal amount)
        {
            return amount.ToString("0.00", CultureInfo.InvariantCulture);
        }

        // the line the loop must add: only numbers of the proposal
        private static string ExpectedPriceLine(decimal total, decimal discount, int points)
        {
            string line = "you pay Rs " + Money(total);
            line += discount > 0 ? " after a discount of Rs " + Money(discount) : " (no discount)";
            return line + ", and you earn " + points + " points";
        }

        // asks for two seats of the showing as a member of this tier
        private async Task<AgentResult> PrepareAsAMember(Tier tier)
        {
            int member_id = _database.SaveMember(new Member(0, "Ann Lee", "ann@example.com", "57123456", tier, 0, 0, new DateTime(2026, 1, 1)));
            FakeAiClient ai = new FakeAiClient(
                AiReply.ArmCall("prepare_booking", new AgentInput[] { new AgentInput("showing_id", "2"), new AgentInput("seat_codes", "A1,A2") }),
                AiReply.Ok("not used, the loop stops at a proposal"));
            AgentLoop loop = MakeLoop(ai);

            return await loop.RunAsync("two seats for Jaws please", new AgentSession(Role.Customer, member_id, 7), CancellationToken.None);
        }

        // the language sentence (red)

        [TestMethod]
        [DataRow("Quels films passent ce soir ?")]
        [DataRow("Ki film ena zordi?")]
        [DataRow("What is on tonight?")]
        public async Task RunAsync_SecondSystemLine_TellsTheModelToUseThePersonsLanguage(string text)
        {
            FakeAiClient ai = new FakeAiClient(AiReply.Ok("fine"));
            AgentLoop loop = MakeLoop(ai);

            await loop.RunAsync(text, new AgentSession(Role.Guest, null), CancellationToken.None);

            string line = SecondSystemLine(ai);
            Assert.IsTrue(line.Contains("language the person writes in (English, French or Kreol)"), line);
            Assert.IsTrue(line.Contains("exactly as the tools give them"), line);
        }

        // the kind refusal and the budget sentences, for every role (red)

        [TestMethod]
        [DataRow(Role.Guest)]
        [DataRow(Role.Customer)]
        [DataRow(Role.Staff)]
        [DataRow(Role.Admin)]
        public async Task RunAsync_SecondSystemLine_HasTheKindRefusalAndTheBudgetSentences(Role role)
        {
            FakeAiClient ai = new FakeAiClient(AiReply.Ok("fine"));
            AgentLoop loop = MakeLoop(ai);

            await loop.RunAsync("hello", new AgentSession(role, null), CancellationToken.None);

            string line = SecondSystemLine(ai);
            Assert.IsTrue(line.Contains("only cinema staff can see that"), line);
            Assert.IsTrue(line.Contains("never name the tool"), line);
            Assert.IsTrue(line.Contains("max_total"), line);
        }

        // the price line (red)

        [TestMethod]
        public async Task RunAsync_ProposalForAGoldMember_ExplainsTheDiscountWithTheProposalNumbers()
        {
            AgentResult result = await PrepareAsAMember(Tier.Gold);

            Assert.IsNotNull(result.Proposal);
            Assert.IsTrue(result.Proposal.DiscountAmount > 0, "a gold member must get a discount");
            string expected = ExpectedPriceLine(result.Proposal.TotalPrice, result.Proposal.DiscountAmount, result.Proposal.PointsEarned);
            Assert.IsTrue(result.Text.Contains(expected), "expected '" + expected + "' in: " + result.Text);
            Assert.IsTrue(result.Text.Contains(" after a discount of Rs "), result.Text);
        }

        [TestMethod]
        public async Task RunAsync_ProposalWithNoDiscount_SaysSo()
        {
            AgentResult result = await PrepareAsAMember(Tier.Standard);

            Assert.IsNotNull(result.Proposal);
            Assert.AreEqual(0m, result.Proposal.DiscountAmount);
            string expected = ExpectedPriceLine(result.Proposal.TotalPrice, 0m, result.Proposal.PointsEarned);
            Assert.IsTrue(result.Text.Contains(expected), "expected '" + expected + "' in: " + result.Text);
            Assert.IsTrue(result.Text.Contains("(no discount)"), result.Text);
        }

        [TestMethod]
        public async Task RunAsync_PriceLine_IsAddedOnceAndAfterTheToolText()
        {
            AgentResult result = await PrepareAsAMember(Tier.Silver);

            int first = result.Text.IndexOf("you pay Rs ", StringComparison.Ordinal);
            int last = result.Text.LastIndexOf("you pay Rs ", StringComparison.Ordinal);
            Assert.IsTrue(first > 0, result.Text);
            Assert.AreEqual(first, last, "the price line must be there once: " + result.Text);
            Assert.IsTrue(result.Text.IndexOf("points earned", StringComparison.Ordinal) < first, result.Text);
        }

        // what must stay as it is (guards)

        [TestMethod]
        public async Task RunAsync_Proposal_KeepsTheProposal()
        {
            AgentResult result = await PrepareAsAMember(Tier.Gold);

            // BUG-20: the raw tool text is no longer shown, the card carries the details
            Assert.AreEqual("Jaws", result.Proposal!.FilmTitle);
            Assert.IsNotNull(result.Proposal);
        }

        // an admin arm asked by a customer: the model gets the plain refusal, with no data and without the name of the arm
        [TestMethod]
        public async Task RunAsync_AdminArmAsCustomer_IsRefusedWithNoDataAndNoArmName()
        {
            FakeAiClient ai = new FakeAiClient(
                AiReply.ArmCall("prepare_showing", new AgentInput[] { new AgentInput("film_id", "3") }),
                AiReply.Ok(KIND_ANSWER));
            AgentLoop loop = MakeLoop(ai);

            AgentResult result = await loop.RunAsync("add a showing of Jaws", new AgentSession(Role.Customer, null), CancellationToken.None);

            Assert.AreEqual(KIND_ANSWER, result.Text);
            string tool_text = "";
            for (int index = 0; index < ai.LastMessages.Length; index++)
            {
                if (ai.LastMessages[index].Role == TOOL_ROLE)
                {
                    tool_text = ai.LastMessages[index].Text;
                }
            }

            Assert.AreEqual(REFUSED_TEXT, tool_text);
            Assert.IsFalse(tool_text.Contains("prepare_showing"), tool_text);
        }

        [TestMethod]
        public async Task RunAsync_SecondSystemLine_StillHasTheAskFirstSentence()
        {
            FakeAiClient ai = new FakeAiClient(AiReply.Ok("fine"));
            AgentLoop loop = MakeLoop(ai);

            await loop.RunAsync("hello", new AgentSession(Role.Customer, null), CancellationToken.None);

            Assert.IsTrue(SecondSystemLine(ai).Contains("ask one short question first"), SecondSystemLine(ai));
        }
    }
}
