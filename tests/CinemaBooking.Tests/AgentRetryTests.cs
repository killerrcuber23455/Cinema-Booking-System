// a quicker model step, one more try for a slow or empty answer, and a friendlier context line (card 522) (owner: divyesh)
// they use the fakes and never call the real api
using System.Net;
using CinemaBooking.Agent;
using CinemaBooking.DataStructures;
using CinemaBooking.Models;
using CinemaBooking.Services;
using CinemaBooking.Tests.Fakes;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CinemaBooking.Tests
{
    [TestClass]
    public class AgentRetryTests
    {
        private const string UNREADABLE = "the answer was empty or could not be read";
        private const string GOOD_JSON = """{"choices":[{"message":{"content":"ok"}}]}""";
        private const string EMPTY_JSON = """{"choices":[{"message":{"content":""}}]}""";

        private readonly HashTable<int, Film> _films = new HashTable<int, Film>();
        private readonly ShowingTable _showing_table = new ShowingTable();
        private readonly FakeDatabase _database = new FakeDatabase();
        private readonly FakeUserRepository _user_repository = new FakeUserRepository();

        private AgentLoop MakeLoop(FakeAiClient ai)
        {
            Tools tools = new Tools(new FilmService(_films), new ShowingService(_showing_table), new BookingService(_database, _showing_table),
                _database, _user_repository);
            return new AgentLoop(ai, tools, new MemoryQueue(), _user_repository, TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(10));
        }

        private static AgentSession Guest()
        {
            return new AgentSession(Role.Guest, null);
        }

        private int CountRows(string action)
        {
            int count = 0;
            foreach (AuditRow row in _user_repository.AuditRows.ToArray())
            {
                if (row.Action == action)
                {
                    count++;
                }
            }
            return count;
        }

        private static async Task<string> SentBody(string model)
        {
            FakeHttpHandler handler = new FakeHttpHandler(HttpStatusCode.OK, GOOD_JSON);
            AiClient client = new AiClient("https://example.com/ai", model, "test-key-123", handler);
            await client.AskAsync(new AgentMessage[] { new AgentMessage("user", "hi") }, new ArmInfo[0], CancellationToken.None);
            return handler.LastBody;
        }

        // ---------- a quicker step for the thinking models ----------

        [TestMethod]
        public async Task AiClient_GptOssModel_AsksForLowReasoningEffort()
        {
            StringAssert.Contains(await SentBody("openai/gpt-oss-120b"), "\"reasoning_effort\":\"low\"");
        }

        [TestMethod]
        public async Task AiClient_OtherModel_SendsNoReasoningEffort()
        {
            Assert.IsFalse((await SentBody("some-other-model")).Contains("reasoning_effort"));
        }

        [TestMethod]
        public async Task AiClient_EmptyAnswer_KeepsTheMessageAndMarksItUnreadable()
        {
            AiClient client = new AiClient("https://example.com/ai", "test-model", "test-key-123", new FakeHttpHandler(HttpStatusCode.OK, EMPTY_JSON));

            AiReply reply = await client.AskAsync(new AgentMessage[] { new AgentMessage("user", "hi") }, new ArmInfo[0], CancellationToken.None);

            Assert.AreEqual("the AI sent an answer we could not read", reply.ErrorMessage);
            Assert.AreEqual(AiFailureKind.Other, reply.Kind);
            Assert.AreEqual(UNREADABLE, reply.Detail);
        }

        // ---------- one more try ----------

        [TestMethod]
        public async Task RunAsync_EmptyAnswerThenGood_TriesOnceMoreAndAnswers()
        {
            FakeAiClient ai = new FakeAiClient(AiReply.Fail("the AI sent an answer we could not read", AiFailureKind.Other, UNREADABLE), AiReply.Ok("hello"));

            AgentResult result = await MakeLoop(ai).RunAsync("hi", Guest(), CancellationToken.None);

            Assert.AreEqual("hello", result.Text);
            Assert.AreEqual(2, ai.CallCount);
            Assert.AreEqual(1, CountRows("agent_retry"));
            Assert.AreEqual(0, CountRows("agent_api_failed"));
        }

        [TestMethod]
        public async Task RunAsync_RefusedToolCallThenGood_TriesOnceMoreAndAnswers()
        {
            FakeAiClient ai = new FakeAiClient(
                AiReply.Fail("the AI service returned an error (status 400)", AiFailureKind.Other, "Tool call validation failed: parameters did not match schema"),
                AiReply.Ok("hello"));

            AgentResult result = await MakeLoop(ai).RunAsync("hi", Guest(), CancellationToken.None);

            Assert.AreEqual("hello", result.Text);
            Assert.AreEqual(1, CountRows("agent_retry"));
        }

        [TestMethod]
        public async Task RunAsync_EmptyAnswerTwice_TriesOnlyOnceMore()
        {
            FakeAiClient ai = new FakeAiClient(AiReply.Fail("the AI sent an answer we could not read", AiFailureKind.Other, UNREADABLE));

            AgentResult result = await MakeLoop(ai).RunAsync("hi", Guest(), CancellationToken.None);

            Assert.AreEqual("the AI sent an answer we could not read", result.Text);
            Assert.AreEqual(2, ai.CallCount);
            Assert.AreEqual(1, CountRows("agent_retry"));
            Assert.AreEqual(1, CountRows("agent_api_failed"));
        }

        [TestMethod]
        public async Task RunAsync_Busy_DoesNotTryAgain()
        {
            FakeAiClient ai = new FakeAiClient(AiReply.Fail("the AI is busy, please wait a minute and try again", AiFailureKind.Busy));

            await MakeLoop(ai).RunAsync("hi", Guest(), CancellationToken.None);

            Assert.AreEqual(1, ai.CallCount);
            Assert.AreEqual(0, CountRows("agent_retry"));
        }

        // ---------- a friendlier context line ----------

        [TestMethod]
        public async Task RunAsync_ContextLine_GreetsBackAndOffersOnlyWhatTheToolsDo()
        {
            FakeAiClient ai = new FakeAiClient(AiReply.Ok("hello"));

            await MakeLoop(ai).RunAsync("hi", Guest(), CancellationToken.None);

            StringAssert.Contains(ai.LastMessages[1].Text, "Only when the person greets you");
            StringAssert.Contains(ai.LastMessages[1].Text, "never start other answers with a greeting");
            StringAssert.Contains(ai.LastMessages[1].Text, "Never offer anything the tools cannot do");
        }
    }
}
