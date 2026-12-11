// tests for the agent loop: think, act, observe, with its limits and audit rows (owner: shankar)
// written before the code for card 410, so they fail first (red) and pass after (green)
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
    public class AgentLoopTests
    {
        private const string REFUSED = "this is not allowed for your role";
        private const string STEPS_MESSAGE = "I could not finish in 5 steps, please use the screens";
        private const string TOTAL_MESSAGE = "this took longer than 60 seconds, please try again";
        private const string CALL_MESSAGE = "the AI did not answer within 20 seconds, please try again";
        private const string STOPPED = "stopped";

        // far in the future, so these tests never go out of date
        private static readonly DateTime LATER = new DateTime(2099, 1, 5, 18, 0, 0);

        private readonly HashTable<int, Film> _films = new HashTable<int, Film>();
        private readonly ShowingTable _showing_table = new ShowingTable();
        private readonly FakeDatabase _database = new FakeDatabase();
        private readonly FakeUserRepository _user_repository = new FakeUserRepository();
        private readonly MemoryQueue _memory = new MemoryQueue();
        private Tools _tools = null!;

        private AgentLoop MakeLoop(IAiClient ai)
        {
            return MakeLoop(ai, 5000, 10000);
        }

        private AgentLoop MakeLoop(IAiClient ai, int api_milliseconds, int total_milliseconds)
        {
            _films.Add(3, new Film(3, "Heat", "Action", 1995, 170, 12, "a film", ""));
            _showing_table.AddShowing(new Showing(2, 3, 1, LATER, 200m, new SeatGrid(8, 12)));

            _tools = new Tools(new FilmService(_films), new ShowingService(_showing_table), new BookingService(_database, _showing_table),
                _database, _user_repository);

            return new AgentLoop(ai, _tools, _memory, _user_repository,
                TimeSpan.FromMilliseconds(api_milliseconds), TimeSpan.FromMilliseconds(total_milliseconds));
        }

        private static AgentSession GuestSession()
        {
            return new AgentSession(Role.Guest, null);
        }

        private static AiReply SearchActionFilms()
        {
            return AiReply.ArmCall("search_films", new AgentInput[] { new AgentInput("genre", "Action") });
        }

        // how many audit rows have this action
        private int CountRows(string action)
        {
            int count = 0;

            for (int index = 0; index < _user_repository.AuditRows.Count; index++)
            {
                if (_user_repository.AuditRows[index].Action == action)
                {
                    count++;
                }
            }

            return count;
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

        [TestMethod]
        public async Task RunAsync_PlainAnswer_ReturnsTheTextAndAsksOnce()
        {
            FakeAiClient ai = new FakeAiClient(AiReply.Ok("Hello, how can I help?"));
            AgentLoop loop = MakeLoop(ai);

            AgentResult result = await loop.RunAsync("hi", GuestSession(), CancellationToken.None);

            Assert.AreEqual("Hello, how can I help?", result.Text);
            Assert.IsNull(result.Proposal);
            Assert.AreEqual(1, ai.CallCount);
        }

        [TestMethod]
        public async Task RunAsync_PlainAnswer_PutsTheUserAndTheAnswerInMemory()
        {
            FakeAiClient ai = new FakeAiClient(AiReply.Ok("Hello, how can I help?"));
            AgentLoop loop = MakeLoop(ai);

            await loop.RunAsync("hi", GuestSession(), CancellationToken.None);

            AgentMessage[] remembered = _memory.ListAll();
            Assert.AreEqual(2, remembered.Length);
            Assert.AreEqual("user", remembered[0].Role);
            Assert.AreEqual("hi", remembered[0].Text);
            Assert.AreEqual("assistant", remembered[1].Role);
            Assert.AreEqual("Hello, how can I help?", remembered[1].Text);
        }

        [TestMethod]
        public async Task RunAsync_EveryCall_SendsTheArmListToTheAi()
        {
            FakeAiClient ai = new FakeAiClient(AiReply.Ok("hi"));
            AgentLoop loop = MakeLoop(ai);

            await loop.RunAsync("hi", GuestSession(), CancellationToken.None);

            Assert.IsTrue(ai.LastArms.Length > 0);
            Assert.AreEqual(_tools.ListArms().Length, ai.LastArms.Length);
        }

        // card 410: done when "find action films tonight" returns the right films
        [TestMethod]
        public async Task RunAsync_ArmThenAnswer_GivesTheFilmsToTheAi()
        {
            FakeAiClient ai = new FakeAiClient(SearchActionFilms(), AiReply.Ok("Heat is an action film"));
            AgentLoop loop = MakeLoop(ai);

            AgentResult result = await loop.RunAsync("find action films tonight", GuestSession(), CancellationToken.None);

            Assert.AreEqual("Heat is an action film", result.Text);
            Assert.AreEqual(2, ai.CallCount);
            Assert.IsTrue(SentContains(ai, "Heat"), "the second call must hold the film the arm found");
        }

        [TestMethod]
        public async Task RunAsync_ArmThenAnswer_ToolResultIsNotPutInMemory()
        {
            FakeAiClient ai = new FakeAiClient(SearchActionFilms(), AiReply.Ok("Heat is an action film"));
            AgentLoop loop = MakeLoop(ai);

            await loop.RunAsync("find action films tonight", GuestSession(), CancellationToken.None);

            Assert.AreEqual(2, _memory.Count);
        }

        // Tools already writes the row for a step, so the loop must not write a second one
        [TestMethod]
        public async Task RunAsync_OneStepThroughTools_WritesExactlyOneAuditRow()
        {
            FakeAiClient ai = new FakeAiClient(SearchActionFilms(), AiReply.Ok("Heat is an action film"));
            AgentLoop loop = MakeLoop(ai);

            await loop.RunAsync("find action films tonight", GuestSession(), CancellationToken.None);

            Assert.AreEqual(1, _user_repository.AuditRows.Count);
            Assert.AreEqual("agent_done", _user_repository.AuditRows[0].Action);
        }

        [TestMethod]
        public async Task RunAsync_RefusedArm_TellsTheAiAndGoesOn()
        {
            FakeAiClient ai = new FakeAiClient(AiReply.ArmCall("cancel_booking", new AgentInput[0]), AiReply.Ok("sorry, I cannot do that"));
            AgentLoop loop = MakeLoop(ai);

            AgentResult result = await loop.RunAsync("cancel my booking", GuestSession(), CancellationToken.None);

            Assert.AreEqual("sorry, I cannot do that", result.Text);
            Assert.IsTrue(SentContains(ai, REFUSED));
            Assert.AreEqual(1, CountRows("agent_denied"));
            Assert.AreEqual(1, _user_repository.AuditRows.Count);
        }

        [TestMethod]
        public async Task RunAsync_BadInput_TellsTheAiAndGoesOn()
        {
            AiReply bad_call = AiReply.ArmCall("list_showings", new AgentInput[] { new AgentInput("film_id", "abc") });
            FakeAiClient ai = new FakeAiClient(bad_call, AiReply.Ok("which film do you mean?"));
            AgentLoop loop = MakeLoop(ai);

            AgentResult result = await loop.RunAsync("what is on?", GuestSession(), CancellationToken.None);

            Assert.AreEqual("which film do you mean?", result.Text);
            Assert.IsTrue(SentContains(ai, "bad input"));
            Assert.AreEqual(1, CountRows("agent_bad_input"));
        }

        [TestMethod]
        public async Task RunAsync_AiKeepsAskingForArms_StopsAtFiveSteps()
        {
            // one scripted reply is repeated for ever
            FakeAiClient ai = new FakeAiClient(SearchActionFilms());
            AgentLoop loop = MakeLoop(ai);

            AgentResult result = await loop.RunAsync("find action films", GuestSession(), CancellationToken.None);

            Assert.AreEqual(STEPS_MESSAGE, result.Text);
            Assert.IsNull(result.Proposal);
            Assert.AreEqual(5, ai.CallCount);
            Assert.AreEqual(5, CountRows("agent_done"));
            Assert.AreEqual(1, CountRows("agent_max_steps"));
        }

        [TestMethod]
        public async Task RunAsync_TotalTimeRunsOut_StopsWithAnAuditRow()
        {
            FakeAiClient ai = new FakeAiClient(AiReply.Ok("too late"));
            ai.DelayMilliseconds = 2000;
            AgentLoop loop = MakeLoop(ai, 5000, 200);

            AgentResult result = await loop.RunAsync("hi", GuestSession(), CancellationToken.None);

            Assert.AreEqual(TOTAL_MESSAGE, result.Text);
            Assert.AreEqual(1, CountRows("agent_timeout"));
            Assert.AreEqual(0, CountRows("agent_api_failed"));
        }

        // one slow call is an api failure, only the whole request running out is a timeout
        [TestMethod]
        public async Task RunAsync_OneCallTooSlow_IsAnApiFailure()
        {
            FakeAiClient ai = new FakeAiClient(AiReply.Ok("too late"));
            ai.DelayMilliseconds = 2000;
            AgentLoop loop = MakeLoop(ai, 100, 10000);

            AgentResult result = await loop.RunAsync("hi", GuestSession(), CancellationToken.None);

            Assert.AreEqual(CALL_MESSAGE, result.Text);
            Assert.AreEqual(1, CountRows("agent_api_failed"));
            Assert.AreEqual(0, CountRows("agent_timeout"));
        }

        [TestMethod]
        public async Task RunAsync_CancelledBeforeTheFirstCall_StopsWithoutAskingTheAi()
        {
            FakeAiClient ai = new FakeAiClient(AiReply.Ok("hi"));
            AgentLoop loop = MakeLoop(ai);
            CancellationTokenSource source = new CancellationTokenSource();
            source.Cancel();

            AgentResult result = await loop.RunAsync("hi", GuestSession(), source.Token);

            Assert.AreEqual(STOPPED, result.Text);
            Assert.AreEqual(0, ai.CallCount);
            Assert.AreEqual(1, CountRows("agent_cancelled"));
        }

        [TestMethod]
        public async Task RunAsync_CancelledWhileWaiting_StopsAndIsNotAnApiFailure()
        {
            FakeAiClient ai = new FakeAiClient(AiReply.Ok("too late"));
            ai.DelayMilliseconds = 5000;
            AgentLoop loop = MakeLoop(ai);
            CancellationTokenSource source = new CancellationTokenSource();
            source.CancelAfter(100);

            AgentResult result = await loop.RunAsync("hi", GuestSession(), source.Token);

            Assert.AreEqual(STOPPED, result.Text);
            Assert.AreEqual(1, CountRows("agent_cancelled"));
            Assert.AreEqual(0, CountRows("agent_api_failed"));
        }

        [TestMethod]
        public async Task RunAsync_AiFails_ReturnsItsMessageAndWritesAnAuditRow()
        {
            FakeAiClient ai = new FakeAiClient(AiReply.Fail("the AI is busy, please wait a minute and try again"));
            AgentLoop loop = MakeLoop(ai);

            AgentResult result = await loop.RunAsync("hi", GuestSession(), CancellationToken.None);

            Assert.AreEqual("the AI is busy, please wait a minute and try again", result.Text);
            Assert.AreEqual(1, CountRows("agent_api_failed"));
        }

        // the loop stops at a proposal and saves nothing: only the Confirm window books
        [TestMethod]
        public async Task RunAsync_PrepareBooking_ReturnsTheProposalAndStops()
        {
            AiReply prepare = AiReply.ArmCall("prepare_booking",
                new AgentInput[] { new AgentInput("showing_id", "2"), new AgentInput("seat_codes", "A1") });
            FakeAiClient ai = new FakeAiClient(prepare, AiReply.Ok("this must never be asked"));
            AgentLoop loop = MakeLoop(ai);
            AgentSession session = new AgentSession(Role.Guest, null, null, new DateTime(1990, 1, 1));

            AgentResult result = await loop.RunAsync("book A1 for Heat", session, CancellationToken.None);

            Assert.IsNotNull(result.Proposal);
            Assert.AreEqual(2, result.Proposal.ShowingId);
            Assert.AreEqual("A1", result.Proposal.SeatCodes[0]);
            Assert.IsFalse(string.IsNullOrWhiteSpace(result.Text));
            Assert.AreEqual(1, ai.CallCount);
            Assert.AreEqual(1, _user_repository.AuditRows.Count);
        }

        // the next request must carry the call and its result with the same id (card 529)
        [TestMethod]
        public async Task RunAsync_ArmThenAnswer_SendsTheCallAndItsResultWithTheSameId()
        {
            AiReply call = AiReply.ArmCall("search_films", new AgentInput[] { new AgentInput("genre", "Action") }, "call_7");
            FakeAiClient ai = new FakeAiClient(call, AiReply.Ok("Heat is an action film"));
            AgentLoop loop = MakeLoop(ai);

            await loop.RunAsync("find action films tonight", GuestSession(), CancellationToken.None);

            AgentMessage? sent_call = null;
            AgentMessage? sent_result = null;

            for (int index = 0; index < ai.LastMessages.Length; index++)
            {
                AgentMessage message = ai.LastMessages[index];

                if (message.Role == "assistant" && message.ToolCallId == "call_7")
                {
                    sent_call = message;
                }

                if (message.Role == "tool" && message.ToolCallId == "call_7")
                {
                    sent_result = message;
                }
            }

            Assert.IsNotNull(sent_call);
            Assert.AreEqual("search_films", sent_call.ToolName);
            Assert.Contains("Action", sent_call.ToolArguments);
            Assert.IsNotNull(sent_result);
            Assert.Contains("Heat", sent_result.Text);
        }
    }
}
