// tests for card 469: fewer and lighter model calls (owner: shankar)
// written before the code, so they fail first (red) and pass after (green)
// they use the fakes and never call the real api
using CinemaBooking.Agent;
using CinemaBooking.DataStructures;
using CinemaBooking.Models;
using CinemaBooking.Services;
using CinemaBooking.Tests.Fakes;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CinemaBooking.Tests
{
    [TestClass]
    public class AgentLoopEconomyTests
    {
        private const string USER_ROLE = "user";
        private const string ASSISTANT_ROLE = "assistant";
        private const string SYSTEM_ROLE = "system";
        private const string TOOL_ROLE = "tool";
        private const string MODEL_ANSWER = "the model answered";
        private const int MAX_PROMPT_LENGTH = 300;
        private const int MAX_REMEMBERED = 6;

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
            _films.Add(4, new Film(4, "Heat", "Action", 1995, 170, 12, "a film", ""));
            _showing_table.AddShowing(new Showing(2, 3, 1, LATER, 200m, new SeatGrid(8, 12)));

            Tools tools = new Tools(new FilmService(_films), new ShowingService(_showing_table),
                new BookingService(_database, _showing_table), _database, _user_repository);

            return new AgentLoop(ai, tools, _memory, _user_repository);
        }

        private static AgentSession GuestSession()
        {
            return new AgentSession(Role.Guest, null);
        }

        // true if one message of the last chat sent to the ai holds this text
        private static bool SentContains(FakeAiClient ai, string text)
        {
            for (int index = 0; index < ai.LastMessages.Length; index++)
            {
                if (ai.LastMessages[index].Text.Contains(text))
                {
                    return true;
                }
            }

            return false;
        }

        // how many messages of the last chat are not the system prompt
        private static int CountWithoutPrompt(FakeAiClient ai)
        {
            int count = 0;

            for (int index = 0; index < ai.LastMessages.Length; index++)
            {
                if (ai.LastMessages[index].Role != SYSTEM_ROLE)
                {
                    count++;
                }
            }

            return count;
        }

        [TestMethod]
        public async Task RunAsync_FirstMessageSent_IsTheShortSystemPrompt()
        {
            FakeAiClient ai = new FakeAiClient(AiReply.Ok("hello"));
            AgentLoop loop = MakeLoop(ai);

            await loop.RunAsync("what is on tonight", GuestSession(), CancellationToken.None);

            Assert.IsTrue(ai.LastMessages.Length > 0);
            AgentMessage first = ai.LastMessages[0];
            Assert.AreEqual(SYSTEM_ROLE, first.Role);
            Assert.IsTrue(first.Text.Length > 0 && first.Text.Length <= MAX_PROMPT_LENGTH, "length " + first.Text.Length);

            string lower = first.Text.ToLowerInvariant();
            Assert.IsTrue(lower.Contains("cinema"), first.Text);
            Assert.IsTrue(lower.Contains("rs"), first.Text);
            Assert.IsTrue(lower.Contains("never invent"), first.Text);
            Assert.IsTrue(lower.Contains("never reveal"), first.Text);
        }

        // guard: the prompt is added when the chat is built, it is never kept in the memory of the chat
        [TestMethod]
        public async Task RunAsync_SystemPrompt_IsNotKeptInMemory()
        {
            FakeAiClient ai = new FakeAiClient(AiReply.Ok("hello"));
            AgentLoop loop = MakeLoop(ai);

            await loop.RunAsync("what is on tonight", GuestSession(), CancellationToken.None);

            AgentMessage[] remembered = _memory.ListAll();
            for (int index = 0; index < remembered.Length; index++)
            {
                Assert.AreNotEqual(SYSTEM_ROLE, remembered[index].Role);
            }
        }

        [TestMethod]
        public async Task RunAsync_LongChat_SendsOnlyTheNewestSixMessages()
        {
            for (int index = 0; index < MemoryQueue.MEMORY_SIZE; index++)
            {
                _memory.Add(index % 2 == 0 ? USER_ROLE : ASSISTANT_ROLE, "old message " + index);
            }

            FakeAiClient ai = new FakeAiClient(AiReply.Ok("fine"));
            AgentLoop loop = MakeLoop(ai);

            await loop.RunAsync("newest question", GuestSession(), CancellationToken.None);

            Assert.AreEqual(MAX_REMEMBERED, CountWithoutPrompt(ai));
            Assert.AreEqual("newest question", ai.LastMessages[ai.LastMessages.Length - 1].Text);
            Assert.IsTrue(SentContains(ai, "old message 5"), "the newest old message must still be sent");
            Assert.IsFalse(SentContains(ai, "old message 4"), "an older message must not be sent");
        }

        // guard: cutting the memory must never cut the tool results of this request
        [TestMethod]
        public async Task RunAsync_ToolResult_IsStillSentInFullOnTheNextCall()
        {
            FakeAiClient ai = new FakeAiClient(
                AiReply.ArmCall("search_films", new AgentInput[] { new AgentInput("genre", "Action") }),
                AiReply.Ok("done"));
            AgentLoop loop = MakeLoop(ai);

            await loop.RunAsync("which action films do you have", GuestSession(), CancellationToken.None);

            bool found_tool_result = false;
            for (int index = 0; index < ai.LastMessages.Length; index++)
            {
                if (ai.LastMessages[index].Role == TOOL_ROLE && ai.LastMessages[index].Text.Contains("Heat"))
                {
                    found_tool_result = true;
                }
            }

            Assert.IsTrue(found_tool_result, "the tool result with Heat must be in the chat");
        }

        [TestMethod]
        [DataRow("Jaws")]
        [DataRow("  jaws  ")]
        [DataRow("JAWS")]
        public async Task RunAsync_ExactFilmTitle_NeedsNoModelCall(string text)
        {
            FakeAiClient ai = new FakeAiClient(AiReply.Ok(MODEL_ANSWER));
            AgentLoop loop = MakeLoop(ai);

            AgentResult result = await loop.RunAsync(text, GuestSession(), CancellationToken.None);

            Assert.AreEqual(0, ai.CallCount, "the model must not be called for an exact title");
            StringAssert.Contains(result.Text, "Jaws");
            Assert.IsFalse(result.Text.Contains(MODEL_ANSWER), result.Text);
            Assert.IsNull(result.Proposal);

            // the normal audit row of the search_films arm
            Assert.IsTrue(_user_repository.AuditRows.Count > 0, "no audit row was written");
            Assert.AreEqual("agent_done", _user_repository.AuditRows[_user_repository.AuditRows.Count - 1].Action);
            StringAssert.StartsWith(_user_repository.AuditRows[_user_repository.AuditRows.Count - 1].Details, "search_films");
        }

        // guard: only a whole title is a shortcut, a genre or a part of a title still goes to the model
        [TestMethod]
        [DataRow("Thriller")]
        [DataRow("Jaw")]
        [DataRow("what is on tonight")]
        public async Task RunAsync_GenreOrPartOfATitle_StillAsksTheModel(string text)
        {
            FakeAiClient ai = new FakeAiClient(AiReply.Ok(MODEL_ANSWER));
            AgentLoop loop = MakeLoop(ai);

            AgentResult result = await loop.RunAsync(text, GuestSession(), CancellationToken.None);

            Assert.AreEqual(1, ai.CallCount);
            Assert.AreEqual(MODEL_ANSWER, result.Text);
        }

        // a typical request: the model picks one arm, then answers. that is two calls and no more
        [TestMethod]
        public async Task RunAsync_OneArmThenAnAnswer_NeedsTwoModelCalls()
        {
            FakeAiClient ai = new FakeAiClient(
                AiReply.ArmCall("search_films", new AgentInput[] { new AgentInput("genre", "Action") }),
                AiReply.Ok("there is Heat"));
            AgentLoop loop = MakeLoop(ai);

            AgentResult result = await loop.RunAsync("which action films do you have", GuestSession(), CancellationToken.None);

            Assert.AreEqual(2, ai.CallCount);
            Assert.AreEqual("there is Heat", result.Text);
        }
    }
}
