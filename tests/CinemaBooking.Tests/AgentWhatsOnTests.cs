// the whats_on arm and the chat context that let the website chat answer in one step (card 522) (owner: divyesh)
// they use the fakes and never call the real api
using System.Globalization;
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
    public class AgentWhatsOnTests
    {
        private static readonly DateTime TOMORROW = DateTime.Today.AddDays(1);

        private readonly HashTable<int, Film> _films = new HashTable<int, Film>();
        private readonly ShowingTable _showing_table = new ShowingTable();
        private readonly FakeDatabase _database = new FakeDatabase();
        private readonly FakeUserRepository _user_repository = new FakeUserRepository();

        // two films and three showings tomorrow, added out of time order on purpose
        private Tools MakeTools()
        {
            _films.Add(1, new Film(1, "Harbour Lights", "Drama", 2025, 100, 0, "a film", ""));
            _films.Add(2, new Film(2, "Cane Fire", "Action", 2024, 110, 12, "a film", ""));

            SeatGrid busy = new SeatGrid(8, 12);
            busy.BookSeats(new string[] { "A1", "A2", "A3", "A4" });
            _showing_table.AddShowing(new Showing(10, 1, 1, TOMORROW.AddHours(21), 250m, new SeatGrid(8, 12)));
            _showing_table.AddShowing(new Showing(11, 2, 2, TOMORROW.AddHours(18), 200m, busy));
            _showing_table.AddShowing(new Showing(12, 1, 1, TOMORROW.AddHours(19).AddMinutes(30), 250m, new SeatGrid(8, 12)));
            _showing_table.AddShowing(new Showing(13, 2, 2, TOMORROW.AddDays(1).AddHours(18), 200m, new SeatGrid(8, 12)));

            return new Tools(new FilmService(_films), new ShowingService(_showing_table), new BookingService(_database, _showing_table),
                _database, _user_repository);
        }

        private static AgentInput[] DateInput(string date)
        {
            return new AgentInput[] { new AgentInput("date", date) };
        }

        private static string Day(DateTime day)
        {
            return day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        }

        private static AgentSession Guest()
        {
            return new AgentSession(Role.Guest, null);
        }

        private bool HasAuditRow(string action, string text)
        {
            foreach (AuditRow row in _user_repository.AuditRows.ToArray())
            {
                if (row.Action == action && (row.Details ?? "").Contains(text))
                {
                    return true;
                }
            }
            return false;
        }

        // ---------- the whats_on arm ----------

        [TestMethod]
        public void WhatsOn_ADay_ListsEveryFilmInTimeOrderWithFreeSeats()
        {
            string result = MakeTools().Run("whats_on", DateInput(Day(TOMORROW)), Guest());

            string[] lines = result.Split('\n');
            Assert.AreEqual(4, lines.Length, result);
            StringAssert.StartsWith(lines[1], "11 | Cane Fire | 18:00 | screen 2 | Rs 200.00 | 92 of 96 seats free");
            StringAssert.StartsWith(lines[2], "12 | Harbour Lights | 19:30");
            StringAssert.StartsWith(lines[3], "10 | Harbour Lights | 21:00");
            Assert.IsFalse(result.Contains("13 |"), "a showing of another day is left out");
            Assert.IsTrue(HasAuditRow("agent_done", "whats_on"));
        }

        [TestMethod]
        public void WhatsOn_NoDate_MeansToday()
        {
            MakeTools().Run("whats_on", new AgentInput[0], Guest());

            Assert.IsTrue(HasAuditRow("agent_done", Day(DateTime.Today)), "the empty date is read as today");
        }

        [TestMethod]
        public void WhatsOn_ADayWithNothingLeft_SaysSo()
        {
            string result = MakeTools().Run("whats_on", DateInput(Day(TOMORROW.AddDays(5))), Guest());

            StringAssert.StartsWith(result, "no showings left on this day");
        }

        [TestMethod]
        [DataRow("tomorrow")]
        [DataRow("2020-01-01")]
        [DataRow("31/12/2026")]
        public void WhatsOn_BadOrPastDate_IsBadInput(string date)
        {
            string result = MakeTools().Run("whats_on", DateInput(date), Guest());

            StringAssert.StartsWith(result, "bad input");
            Assert.IsTrue(HasAuditRow("agent_bad_input", "whats_on"));
        }

        [TestMethod]
        public void WhatsOn_MoreThanTwoWeeksAhead_IsBadInput()
        {
            string result = MakeTools().Run("whats_on", DateInput(Day(DateTime.Today.AddDays(20))), Guest());

            StringAssert.StartsWith(result, "bad input");
        }

        [TestMethod]
        public void ListArms_HasWhatsOnWithADateInput()
        {
            ArmInfo? found = null;
            foreach (ArmInfo arm in MakeTools().ListArms())
            {
                if (arm.Name == "whats_on")
                {
                    found = arm;
                }
            }

            Assert.IsNotNull(found);
            CollectionAssert.AreEqual(new[] { "date", "days" }, found.InputNames);
        }

        [TestMethod]
        public void WhatsOn_NothingInTheRange_SaysWhenTheNextShowingIs()
        {
            string result = MakeTools().Run("whats_on",
                new AgentInput[] { new AgentInput("date", Day(DateTime.Today)), new AgentInput("days", "1") }, Guest());

            StringAssert.StartsWith(result, "no showings left on this day, the next showing is 11 | Cane Fire | 18:00");
            StringAssert.Contains(result, Day(TOMORROW));
        }

        [TestMethod]
        public void WhatsOn_NothingAtAllLater_SaysNoneArePlanned()
        {
            string result = MakeTools().Run("whats_on", DateInput(Day(TOMORROW.AddDays(5))), Guest());

            Assert.AreEqual("no showings left on this day, and none are planned after that", result);
        }

        // ---------- the context line of the loop ----------

        private AgentLoop MakeLoop(FakeAiClient ai)
        {
            return new AgentLoop(ai, MakeTools(), new MemoryQueue(), _user_repository,
                TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(10));
        }

        [TestMethod]
        public async Task RunAsync_SecondSystemLine_GivesTodaysDateAndPointsToWhatsOn()
        {
            FakeAiClient ai = new FakeAiClient(AiReply.Ok("hello"));

            await MakeLoop(ai).RunAsync("what is on tonight", Guest(), CancellationToken.None);

            Assert.AreEqual("system", ai.LastMessages[1].Role);
            StringAssert.Contains(ai.LastMessages[1].Text, Day(DateTime.Today));
            StringAssert.Contains(ai.LastMessages[1].Text, "whats_on");
            Assert.AreEqual("what is on tonight", ai.LastMessages[ai.LastMessages.Length - 1].Text);
        }

        // the arms stay on the last call, groq refuses a model that calls an arm it was not given
        [TestMethod]
        public async Task RunAsync_LastStep_KeepsTheArmsAndAsksForAnAnswerNow()
        {
            FakeAiClient ai = new FakeAiClient(AiReply.ArmCall("search_films", new AgentInput[] { new AgentInput("genre", "Drama") }));
            AgentLoop loop = MakeLoop(ai);

            await loop.RunAsync("find dramas", Guest(), CancellationToken.None);

            Assert.AreEqual(AgentLoop.MAX_STEPS, ai.CallCount);
            Assert.IsTrue(ai.LastArms.Length > 0, "the last call still has the arms");
            StringAssert.Contains(ai.LastMessages[1].Text, "last step");
        }

        [TestMethod]
        public async Task RunAsync_ContextLine_AsksForPlainTextAndSeatCodesAsText()
        {
            FakeAiClient ai = new FakeAiClient(AiReply.Ok("hello"));

            await MakeLoop(ai).RunAsync("hello", Guest(), CancellationToken.None);

            StringAssert.Contains(ai.LastMessages[1].Text, "no markdown");
            StringAssert.Contains(ai.LastMessages[1].Text, "D6,D7");
        }

        // ---------- whats_on for several days ----------

        [TestMethod]
        public void WhatsOn_SevenDays_ListsEachDayWithShowingsUnderItsOwnLine()
        {
            string result = MakeTools().Run("whats_on",
                new AgentInput[] { new AgentInput("date", Day(TOMORROW)), new AgentInput("days", "7") }, Guest());

            StringAssert.Contains(result, TOMORROW.ToString("dddd yyyy-MM-dd", CultureInfo.InvariantCulture));
            StringAssert.Contains(result, TOMORROW.AddDays(1).ToString("dddd yyyy-MM-dd", CultureInfo.InvariantCulture));
            StringAssert.Contains(result, "13 | Cane Fire | 18:00");
            Assert.IsTrue(result.IndexOf("10 | Harbour Lights") < result.IndexOf("13 | Cane Fire"), "days come in order");
        }

        [TestMethod]
        [DataRow("0")]
        [DataRow("8")]
        [DataRow("week")]
        public void WhatsOn_DaysOutsideOneToSeven_IsBadInput(string days)
        {
            string result = MakeTools().Run("whats_on", new AgentInput[] { new AgentInput("days", days) }, Guest());

            StringAssert.StartsWith(result, "bad input");
        }

        // ---------- seat codes as a list ----------

        [TestMethod]
        public async Task AiClient_SeatCodesAsAList_ArriveAsCommaText()
        {
            string call = """{"choices":[{"message":{"role":"assistant","content":null,"tool_calls":[{"id":"c1","type":"function","function":{"name":"prepare_booking","arguments":"{\"showing_id\":\"1\",\"seat_codes\":[\"D6\",\"D7\"]}"}}]}}]}""";
            AiClient client = new AiClient("https://example.com/ai", "test-model", "test-key-123", new FakeHttpHandler(HttpStatusCode.OK, call));

            AiReply reply = await client.AskAsync(new AgentMessage[] { new AgentMessage("user", "book them") }, new ArmInfo[0], CancellationToken.None);

            Assert.IsTrue(reply.IsArmCall);
            Assert.AreEqual("D6,D7", ArmInput(reply, "seat_codes"));
        }

        [TestMethod]
        public async Task AiClient_ToolList_LetsSeatCodesBeTextOrAList()
        {
            FakeHttpHandler handler = new FakeHttpHandler(HttpStatusCode.OK, """{"choices":[{"message":{"content":"ok"}}]}""");
            AiClient client = new AiClient("https://example.com/ai", "test-model", "test-key-123", handler);
            ArmInfo[] arms = { new ArmInfo("prepare_booking", "price seats", new string[] { "showing_id", "seat_codes" }) };

            await client.AskAsync(new AgentMessage[] { new AgentMessage("user", "hi") }, arms, CancellationToken.None);

            string sent = handler.LastBody;
            StringAssert.Contains(sent, "\"seat_codes\":{\"type\":[\"string\",\"array\"]");
            StringAssert.Contains(sent, "\"showing_id\":{\"type\":\"string\"}");
        }

        private static string ArmInput(AiReply reply, string name)
        {
            foreach (AgentInput input in reply.ArmInputs)
            {
                if (input.Name == name)
                {
                    return input.Value;
                }
            }
            return "";
        }

        [TestMethod]
        public async Task RunAsync_FirstStep_StillSendsEveryArm()
        {
            FakeAiClient ai = new FakeAiClient(AiReply.Ok("hello"));
            AgentLoop loop = MakeLoop(ai);

            await loop.RunAsync("hello", Guest(), CancellationToken.None);

            Assert.IsTrue(ai.LastArms.Length > 0);
            Assert.IsFalse(ai.LastMessages[1].Text.Contains("last step"));
        }

        // ---------- the reason of a refused call goes to the audit ----------

        [TestMethod]
        public async Task AiClient_Refused_KeepsTheShortMessageAndReadsTheReason()
        {
            FakeHttpHandler handler = new FakeHttpHandler(HttpStatusCode.BadRequest,
                "{\"error\":{\"message\":\"tool call validation failed\",\"type\":\"invalid_request_error\"}}");
            AiClient client = new AiClient("https://example.com/ai", "test-model", "test-key-123", handler);

            AiReply reply = await client.AskAsync(new AgentMessage[] { new AgentMessage("user", "hi") }, new ArmInfo[0], CancellationToken.None);

            Assert.IsFalse(reply.IsOk);
            Assert.AreEqual("the AI service returned an error (status 400)", reply.ErrorMessage);
            Assert.AreEqual("tool call validation failed", reply.Detail);
        }

        [TestMethod]
        public async Task RunAsync_RefusedCall_PutsTheReasonInTheAuditNotOnTheScreen()
        {
            FakeAiClient ai = new FakeAiClient(AiReply.Fail("the AI service returned an error (status 400)", AiFailureKind.Other, "tool call validation failed"));

            AgentResult result = await MakeLoop(ai).RunAsync("hello", Guest(), CancellationToken.None);

            Assert.IsTrue(HasAuditRow("agent_api_failed", "tool call validation failed"));
            Assert.IsFalse(result.Text.Contains("validation"), result.Text);
        }
    }
}
