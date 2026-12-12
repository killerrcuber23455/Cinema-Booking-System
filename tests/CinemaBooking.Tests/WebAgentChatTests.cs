// the chat panel's api on the website (cards 508, 510 and 522) (owner: divyesh)
// a fake ai client gives scripted replies, so these tests never call the real api
// who is asking comes from the sign in cookie, the agent never saves anything, and the admin controls the switch
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using CinemaBooking.Agent;
using CinemaBooking.Data;
using CinemaBooking.DataStructures;
using CinemaBooking.Models;
using CinemaBooking.Services;
using CinemaBooking.Tests.Fakes;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WebProgram = global::Program;

namespace CinemaBooking.Tests
{
    [TestClass]
    public class WebAgentChatTests
    {
        private const string DEAD_DATABASE =
            "Server=127.0.0.1,1;Database=CinemaBookingNoDb;User Id=none;Password=none;Connect Timeout=1;TrustServerCertificate=True;";

        private const string PASSWORD = "counter2026";
        private const string ADMIN_EMAIL = "admin@ilecinema.mu";
        private const string STAFF_EMAIL = "staff@ilecinema.mu";
        private const string MEMBER_EMAIL = "anya@example.mu";

        private class TestCinema
        {
            public FakeDatabase Database = new FakeDatabase();
            public FakeUserRepository Users = new FakeUserRepository();
        }

        // film 1 for all ages, showing 10 tomorrow evening, an admin, staff and a member
        private static TestCinema MakeCinema()
        {
            TestCinema cinema = new TestCinema();
            cinema.Database.SaveFilm(new Film(1, "Harbour Lights", "Drama", 2025, 100, 0, "a night at the port", "harbour.jpg"));
            cinema.Database.SaveShowing(new Showing(10, 1, 1, DateTime.Today.AddDays(1).AddHours(20), 200m, new SeatGrid(8, 12)));
            int anya_id = cinema.Database.SaveMember(new Member(0, "Anya Ramdin", MEMBER_EMAIL, "57001122", Tier.Standard, 0, 0, DateTime.Today.AddYears(-1)));
            SaveAccount(cinema.Users, ADMIN_EMAIL, Role.Admin, null);
            SaveAccount(cinema.Users, STAFF_EMAIL, Role.Staff, null);
            SaveAccount(cinema.Users, MEMBER_EMAIL, Role.Customer, anya_id);
            return cinema;
        }

        private static void SaveAccount(FakeUserRepository users, string email, Role role, int? member_id)
        {
            string salt = PasswordHasher.GenerateSalt();
            users.SaveUser(email, PasswordHasher.HashPassword(PASSWORD, salt), salt, role, member_id);
        }

        private static WebApplicationFactory<WebProgram> StartWebApp(TestCinema cinema, FakeAiClient ai, bool with_key = true)
        {
            return new WebApplicationFactory<WebProgram>().WithWebHostBuilder(builder =>
            {
                builder.ConfigureAppConfiguration((context, config) =>
                {
                    Dictionary<string, string?> settings = new Dictionary<string, string?>();
                    settings["ConnectionStrings:CinemaDb"] = DEAD_DATABASE;
                    settings["Ai:ApiKey"] = with_key ? "test-key-123" : "";
                    settings["Ai:Model"] = "test-model";
                    config.AddInMemoryCollection(settings);
                });

                builder.ConfigureTestServices(services =>
                {
                    services.AddSingleton<IDatabase>(cinema.Database);
                    services.AddSingleton<IUserRepository>(cinema.Users);
                    services.AddSingleton<IAiClient>(ai);
                });
            });
        }

        private static async Task SignIn(HttpClient client, string email)
        {
            HttpResponseMessage response = await client.PostAsJsonAsync("/api/account/signin", new { email = email, password = PASSWORD });
            Assert.AreEqual(HttpStatusCode.OK, response.StatusCode, email + " should be signed in for this test");
        }

        private static async Task<JsonElement> Ask(HttpClient client, string message, string page = "films")
        {
            HttpResponseMessage response = await client.PostAsJsonAsync("/api/agent/chat", new { message = message, page = page });
            Assert.AreEqual(HttpStatusCode.OK, response.StatusCode, "the chat should answer 200 for: " + message);
            return await ReadJson(response);
        }

        private static async Task<JsonElement> ReadJson(HttpResponseMessage response)
        {
            string body = await response.Content.ReadAsStringAsync();
            using (JsonDocument document = JsonDocument.Parse(body))
            {
                return document.RootElement.Clone();
            }
        }

        private static bool HasAuditRow(FakeUserRepository users, string action, string arm)
        {
            foreach (AuditRow row in users.AuditRows.ToArray())
            {
                if (row.Action == action && (row.Details ?? "").Contains(arm))
                {
                    return true;
                }
            }
            return false;
        }

        // ---------- chatting ----------

        [TestMethod]
        public async Task Chat_Guest_GetsTheAnswerAndQuickReplies()
        {
            FakeAiClient ai = new FakeAiClient(AiReply.Ok("Harbour Lights is on tomorrow at 20:00."));
            using (WebApplicationFactory<WebProgram> app = StartWebApp(MakeCinema(), ai))
            {
                JsonElement answer = await Ask(app.CreateClient(), "what is on tomorrow");

                Assert.IsFalse(answer.GetProperty("offline").GetBoolean());
                Assert.AreEqual("Harbour Lights is on tomorrow at 20:00.", answer.GetProperty("text").GetString());
                Assert.AreEqual(JsonValueKind.Null, answer.GetProperty("proposal").ValueKind);
                int replies = answer.GetProperty("replies").GetArrayLength();
                Assert.IsTrue(replies >= 2 && replies <= 3);
                Assert.AreEqual(1, ai.CallCount);
            }
        }

        [TestMethod]
        public async Task Chat_ABooking_ComesBackAsAProposalAndNothingIsSaved()
        {
            TestCinema cinema = MakeCinema();
            FakeAiClient ai = new FakeAiClient(
                AiReply.ArmCall("prepare_booking", new[] { new AgentInput("showing_id", "10"), new AgentInput("seat_codes", "C5,C6") }, "call_1"),
                AiReply.Ok("not used"));
            using (WebApplicationFactory<WebProgram> app = StartWebApp(cinema, ai))
            {
                JsonElement answer = await Ask(app.CreateClient(), "book C5 and C6 tomorrow", "film");

                JsonElement proposal = answer.GetProperty("proposal");
                Assert.AreEqual(10, proposal.GetProperty("showingId").GetInt32());
                Assert.AreEqual(1, proposal.GetProperty("filmId").GetInt32());
                Assert.AreEqual("Harbour Lights", proposal.GetProperty("filmTitle").GetString());
                Assert.AreEqual(1, proposal.GetProperty("screenId").GetInt32());
                Assert.AreEqual(200m, proposal.GetProperty("price").GetDecimal());
                Assert.AreEqual(2, proposal.GetProperty("seats").GetArrayLength());
                Assert.AreEqual(400m, proposal.GetProperty("total").GetDecimal());
                Assert.AreEqual(0, cinema.Database.GetTakenSeats(10).Length, "the agent never books, the person does on the details page");
            }
        }

        [TestMethod]
        public async Task Chat_Member_GetsTheMemberArmsAndAGuestDoesNot()
        {
            TestCinema cinema = MakeCinema();
            FakeAiClient ai = new FakeAiClient(AiReply.ArmCall("my_bookings", new AgentInput[0], "call_1"), AiReply.Ok("You have no upcoming bookings."));
            using (WebApplicationFactory<WebProgram> app = StartWebApp(cinema, ai))
            {
                HttpClient member = app.CreateClient();
                await SignIn(member, MEMBER_EMAIL);
                await Ask(member, "what did I book", "bookings");

                Assert.IsTrue(HasAuditRow(cinema.Users, "agent_done", "my_bookings"), "the member's session reached the member arm");
            }

            TestCinema guest_cinema = MakeCinema();
            FakeAiClient guest_ai = new FakeAiClient(AiReply.ArmCall("my_bookings", new AgentInput[0], "call_1"), AiReply.Ok("ok"));
            using (WebApplicationFactory<WebProgram> app = StartWebApp(guest_cinema, guest_ai))
            {
                await Ask(app.CreateClient(), "what did I book", "bookings");

                Assert.IsTrue(HasAuditRow(guest_cinema.Users, "agent_denied", "my_bookings"), "a guest is refused the member arm");
                Assert.IsFalse(HasAuditRow(guest_cinema.Users, "agent_done", "my_bookings"));
            }
        }

        [TestMethod]
        public async Task Chat_Staff_GetsTheStaffSession()
        {
            TestCinema cinema = MakeCinema();
            FakeAiClient ai = new FakeAiClient(AiReply.ArmCall("my_bookings", new AgentInput[0], "call_1"), AiReply.Ok("ok"));
            using (WebApplicationFactory<WebProgram> app = StartWebApp(cinema, ai))
            {
                HttpClient staff = app.CreateClient();
                await SignIn(staff, STAFF_EMAIL);
                await Ask(staff, "what did I book");

                Assert.IsTrue(HasAuditRow(cinema.Users, "agent_denied", "my_bookings"), "staff are not members, so my_bookings is refused");
            }
        }

        [TestMethod]
        public async Task Chat_EmptyOrTooLong_IsRefusedWithoutAskingTheAi()
        {
            FakeAiClient ai = new FakeAiClient(AiReply.Ok("hi"));
            using (WebApplicationFactory<WebProgram> app = StartWebApp(MakeCinema(), ai))
            {
                HttpClient client = app.CreateClient();

                HttpResponseMessage empty = await client.PostAsJsonAsync("/api/agent/chat", new { message = "   " });
                Assert.AreEqual(HttpStatusCode.BadRequest, empty.StatusCode);

                HttpResponseMessage too_long = await client.PostAsJsonAsync("/api/agent/chat", new { message = new string('a', 501) });
                Assert.AreEqual(HttpStatusCode.BadRequest, too_long.StatusCode);
                Assert.AreEqual("please keep your question under 500 characters", (await ReadJson(too_long)).GetProperty("message").GetString());

                Assert.AreEqual(0, ai.CallCount);
            }
        }

        [TestMethod]
        public async Task Chat_NoKey_SaysTheAssistantIsRestingWithoutAskingTheAi()
        {
            FakeAiClient ai = new FakeAiClient(AiReply.Ok("hi"));
            using (WebApplicationFactory<WebProgram> app = StartWebApp(MakeCinema(), ai, with_key: false))
            {
                JsonElement answer = await Ask(app.CreateClient(), "hello");

                Assert.IsTrue(answer.GetProperty("offline").GetBoolean());
                StringAssert.Contains(answer.GetProperty("text").GetString(), "resting");
                Assert.AreEqual(0, ai.CallCount);
            }
        }

        [TestMethod]
        public async Task Chat_MemoryIsKeptForTheVisitAndForgottenOnSignOut()
        {
            FakeAiClient ai = new FakeAiClient(AiReply.Ok("noted"));
            using (WebApplicationFactory<WebProgram> app = StartWebApp(MakeCinema(), ai))
            {
                HttpClient member = app.CreateClient();
                await SignIn(member, MEMBER_EMAIL);

                await Ask(member, "first question");
                Assert.AreEqual(3, ai.LastMessages.Length, "the two short system lines and the first question");

                await Ask(member, "second question");
                Assert.AreEqual(5, ai.LastMessages.Length, "the two system lines, the first question, its answer and the second question");

                await member.PostAsync("/api/account/signout", null);
                await Ask(member, "a new visit");
                Assert.AreEqual(3, ai.LastMessages.Length, "nothing of the last person's chat is sent");
            }
        }

        // ---------- starters ----------

        [TestMethod]
        public async Task Starters_Guest_GetsGuestModeAndThreeQuestions()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp(MakeCinema(), new FakeAiClient(AiReply.Ok("hi"))))
            {
                JsonElement answer = await ReadJson(await app.CreateClient().GetAsync("/api/agent/starters?page=film"));

                Assert.IsTrue(answer.GetProperty("enabled").GetBoolean());
                Assert.AreEqual("guest", answer.GetProperty("mode").GetString());
                Assert.AreEqual(3, answer.GetProperty("starters").GetArrayLength());
                Assert.AreEqual("Best seats for 2 tonight?", answer.GetProperty("starters")[0].GetString());
            }
        }

        [TestMethod]
        public async Task Starters_Admin_GetsAdminMode()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp(MakeCinema(), new FakeAiClient(AiReply.Ok("hi"))))
            {
                HttpClient admin = app.CreateClient();
                await SignIn(admin, ADMIN_EMAIL);
                JsonElement answer = await ReadJson(await admin.GetAsync("/api/agent/starters?page=admin"));

                Assert.AreEqual("admin", answer.GetProperty("mode").GetString());
                Assert.AreEqual("What does today look like?", answer.GetProperty("starters")[0].GetString());
            }
        }

        // ---------- the admin's assistant page ----------

        [TestMethod]
        public async Task Assistant_AdminTurnsItOff_TheChatRestsAndTheAiIsNotAsked()
        {
            FakeAiClient ai = new FakeAiClient(AiReply.Ok("hi"));
            using (WebApplicationFactory<WebProgram> app = StartWebApp(MakeCinema(), ai))
            {
                HttpClient admin = app.CreateClient();
                await SignIn(admin, ADMIN_EMAIL);
                HttpResponseMessage off = await admin.PostAsJsonAsync("/api/admin/assistant", new { isOn = false });
                Assert.AreEqual(HttpStatusCode.OK, off.StatusCode);

                JsonElement answer = await Ask(app.CreateClient(), "hello");
                Assert.IsTrue(answer.GetProperty("offline").GetBoolean());
                Assert.AreEqual(0, ai.CallCount);

                JsonElement starters = await ReadJson(await app.CreateClient().GetAsync("/api/agent/starters?page=films"));
                Assert.IsFalse(starters.GetProperty("enabled").GetBoolean());
            }
        }

        [TestMethod]
        public async Task Assistant_Staff_CannotSeeOrChangeIt()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp(MakeCinema(), new FakeAiClient(AiReply.Ok("hi"))))
            {
                HttpClient staff = app.CreateClient();
                await SignIn(staff, STAFF_EMAIL);

                Assert.AreEqual(HttpStatusCode.BadRequest, (await staff.GetAsync("/api/admin/assistant")).StatusCode);
                HttpResponseMessage off = await staff.PostAsJsonAsync("/api/admin/assistant", new { isOn = false });
                Assert.AreEqual(HttpStatusCode.BadRequest, off.StatusCode);
                Assert.AreEqual("only an admin can turn the assistant on or off", (await ReadJson(off)).GetProperty("message").GetString());
            }
        }

        [TestMethod]
        public async Task Assistant_Admin_SeesTheStatusAndWhatTheAgentDid()
        {
            TestCinema cinema = MakeCinema();
            FakeAiClient ai = new FakeAiClient(AiReply.ArmCall("search_films", new[] { new AgentInput("title", "harbour") }, "call_1"), AiReply.Ok("found it"));
            using (WebApplicationFactory<WebProgram> app = StartWebApp(cinema, ai))
            {
                await Ask(app.CreateClient(), "anything with harbour");

                HttpClient admin = app.CreateClient();
                await SignIn(admin, ADMIN_EMAIL);
                JsonElement status = await ReadJson(await admin.GetAsync("/api/admin/assistant"));

                Assert.IsTrue(status.GetProperty("isOn").GetBoolean());
                Assert.IsTrue(status.GetProperty("hasKey").GetBoolean());
                Assert.AreEqual("test-model", status.GetProperty("model").GetString());
                string recent = status.GetProperty("recent").ToString();
                StringAssert.Contains(recent, "agent_done");
                StringAssert.Contains(recent, "search_films");
                Assert.IsFalse(recent.Contains("test-key-123"), "the key never leaves the server");
            }
        }

        // ---------- the pages ----------

        [TestMethod]
        public async Task Pages_TheChatIsOnEveryPageButTheLandingPage()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp(MakeCinema(), new FakeAiClient(AiReply.Ok("hi"))))
            {
                HttpClient client = app.CreateClient();
                foreach (string page in new[] { "/films.html", "/film.html", "/seats.html", "/details.html", "/ticket.html", "/bookings.html", "/account.html", "/admin.html" })
                {
                    StringAssert.Contains(await (await client.GetAsync(page)).Content.ReadAsStringAsync(), "/js/chat.js", page);
                }
                Assert.IsFalse((await (await client.GetAsync("/index.html")).Content.ReadAsStringAsync()).Contains("/js/chat.js"));
            }
        }

        [TestMethod]
        public async Task Pages_ChatScriptUsesTheApiAndNeverInnerHtml()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp(MakeCinema(), new FakeAiClient(AiReply.Ok("hi"))))
            {
                HttpClient client = app.CreateClient();
                string chat = await (await client.GetAsync("/js/chat.js")).Content.ReadAsStringAsync();
                StringAssert.Contains(chat, "/api/agent/chat");
                StringAssert.Contains(chat, "/api/agent/starters");
                StringAssert.Contains(chat, "booking_draft");
                Assert.IsFalse(chat.Contains("innerHTML"));

                string admin_page = await (await client.GetAsync("/admin.html")).Content.ReadAsStringAsync();
                StringAssert.Contains(admin_page, "id=\"tab-assistant\"");
                StringAssert.Contains(await (await client.GetAsync("/js/admin.js")).Content.ReadAsStringAsync(), "/api/admin/assistant");
            }
        }
    }
}
