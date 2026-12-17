// tests for card 518: the agent asks one short question before it guesses a booking (owner: shankar)
// written before the code (red). a fake ai cannot prove that a real model obeys the sentence, so the tests check
// that every role gets the sentence in the second system line, and that a vague request answered with a question
// ends there: no proposal and one model call. the three guard tests pass on purpose
using CinemaBooking.Agent;
using CinemaBooking.DataStructures;
using CinemaBooking.Models;
using CinemaBooking.Services;
using CinemaBooking.Tests.Fakes;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CinemaBooking.Tests
{
    [TestClass]
    public class AgentAskFirstTests
    {
        private const string SYSTEM_ROLE = "system";
        private const string QUESTION = "Which day, and for how many people?";
        private const string VAGUE_REQUEST = "book me something tonight";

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

        // the second system line of the last chat sent to the ai, or "" when there is none
        private static string SecondSystemLine(FakeAiClient ai)
        {
            if (ai.LastMessages.Length < 2 || ai.LastMessages[1].Role != SYSTEM_ROLE)
            {
                return "";
            }

            return ai.LastMessages[1].Text;
        }

        // the sentence is in the second system line for every role (red)

        [TestMethod]
        [DataRow(Role.Guest)]
        [DataRow(Role.Customer)]
        [DataRow(Role.Staff)]
        [DataRow(Role.Admin)]
        public async Task RunAsync_SecondSystemLine_TellsTheModelToAskFirst(Role role)
        {
            FakeAiClient ai = new FakeAiClient(AiReply.Ok(QUESTION));
            AgentLoop loop = MakeLoop(ai);

            await loop.RunAsync(VAGUE_REQUEST, new AgentSession(role, null), CancellationToken.None);

            string line = SecondSystemLine(ai);
            Assert.IsTrue(line.Contains("the day, the number of people or the kind of film"), line);
            Assert.IsTrue(line.Contains("ask one short question first"), line);
            Assert.IsTrue(line.Contains("do not use prepare_booking"), line);
        }

        // what must stay as it is (guards)

        [TestMethod]
        public async Task RunAsync_VagueRequestAnsweredWithAQuestion_EndsThereWithNoProposal()
        {
            FakeAiClient ai = new FakeAiClient(AiReply.Ok(QUESTION));
            AgentLoop loop = MakeLoop(ai);

            AgentResult result = await loop.RunAsync(VAGUE_REQUEST, GuestSession(), CancellationToken.None);

            Assert.AreEqual(QUESTION, result.Text);
            Assert.IsNull(result.Proposal);
            Assert.AreEqual(1, ai.CallCount);
        }

        [TestMethod]
        public async Task RunAsync_AdminSecondLine_KeepsTheAdminSentence()
        {
            FakeAiClient ai = new FakeAiClient(AiReply.Ok(QUESTION));
            AgentLoop loop = MakeLoop(ai);

            await loop.RunAsync(VAGUE_REQUEST, new AgentSession(Role.Admin, null), CancellationToken.None);

            Assert.IsTrue(SecondSystemLine(ai).Contains("The person is the cinema admin"), SecondSystemLine(ai));
        }

        [TestMethod]
        public async Task RunAsync_CustomerSecondLine_HasNoAdminSentence()
        {
            FakeAiClient ai = new FakeAiClient(AiReply.Ok(QUESTION));
            AgentLoop loop = MakeLoop(ai);

            await loop.RunAsync(VAGUE_REQUEST, new AgentSession(Role.Customer, null), CancellationToken.None);

            Assert.IsFalse(SecondSystemLine(ai).Contains("cinema admin"), SecondSystemLine(ai));
        }

        private static AgentSession GuestSession()
        {
            return new AgentSession(Role.Guest, null);
        }
    }
}
