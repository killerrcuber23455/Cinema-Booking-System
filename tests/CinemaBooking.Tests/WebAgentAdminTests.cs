// admin mode in the chat: a new showing or a new price comes back as a card, and only Confirm saves it (card 510) (owner: divyesh)
// written before the code, so they fail first (red) and pass after (green)
// a fake ai client gives scripted replies, so these tests never call the real api
using System.Globalization;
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
    public class WebAgentAdminTests
    {
        private const string DEAD_DATABASE =
            "Server=127.0.0.1,1;Database=CinemaBookingNoDb;User Id=none;Password=none;Connect Timeout=1;TrustServerCertificate=True;";

        private const string PASSWORD = "counter2026";
        private const string ADMIN_EMAIL = "admin@ilecinema.mu";
        private const string STAFF_EMAIL = "staff@ilecinema.mu";
        private const string MEMBER_EMAIL = "anya@example.mu";
        private const string CONFIRMED = "agent_confirmed";

        // the occupancy rows come from the test, so suggest_price has a quiet film to find
        private class OccupancyFakeDatabase : FakeDatabase, IDatabase
        {
            public ShowingOccupancy[] OccupancyRows = new ShowingOccupancy[0];

            public ShowingOccupancy[] GetShowingOccupancy(DateTime from_time, DateTime to_time)
            {
                return OccupancyRows;
            }
        }

        private class TestCinema
        {
            public OccupancyFakeDatabase Database = new OccupancyFakeDatabase();
            public FakeUserRepository Users = new FakeUserRepository();
        }

        private static readonly DateTime TOMORROW_EIGHT = DateTime.Today.AddDays(1).AddHours(20);
        private static readonly DateTime TOMORROW_TWO = DateTime.Today.AddDays(1).AddHours(14);

        // film 1, showing 10 tomorrow at 20:00 on screen 1 for Rs 200, an admin, staff and a member
        private static TestCinema MakeCinema()
        {
            TestCinema cinema = new TestCinema();
            cinema.Database.SaveFilm(new Film(1, "Harbour Lights", "Drama", 2025, 100, 0, "a night at the port", "harbour.jpg"));
            cinema.Database.SaveShowing(new Showing(10, 1, 1, TOMORROW_EIGHT, 200m, new SeatGrid(8, 12)));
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

        private static WebApplicationFactory<WebProgram> StartWebApp(TestCinema cinema, FakeAiClient ai)
        {
            return new WebApplicationFactory<WebProgram>().WithWebHostBuilder(builder =>
            {
                builder.ConfigureAppConfiguration((context, config) =>
                {
                    Dictionary<string, string?> settings = new Dictionary<string, string?>();
                    settings["ConnectionStrings:CinemaDb"] = DEAD_DATABASE;
                    settings["Ai:ApiKey"] = "test-key-123";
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

        private static async Task<HttpClient> SignedIn(WebApplicationFactory<WebProgram> app, string? email)
        {
            HttpClient client = app.CreateClient();
            if (email != null)
            {
                HttpResponseMessage response = await client.PostAsJsonAsync("/api/account/signin", new { email = email, password = PASSWORD });
                Assert.AreEqual(HttpStatusCode.OK, response.StatusCode, email + " should be signed in for this test");
            }
            return client;
        }

        private static async Task<JsonElement> ReadJson(HttpResponseMessage response)
        {
            string body = await response.Content.ReadAsStringAsync();
            using (JsonDocument document = JsonDocument.Parse(body))
            {
                return document.RootElement.Clone();
            }
        }

        private static async Task<JsonElement> Ask(HttpClient client, string message)
        {
            HttpResponseMessage response = await client.PostAsJsonAsync("/api/agent/chat", new { message = message, page = "admin" });
            Assert.AreEqual(HttpStatusCode.OK, response.StatusCode, "the chat should answer 200 for: " + message);
            return await ReadJson(response);
        }

        private static Task<HttpResponseMessage> ConfirmShowing(HttpClient client, int screen_id, DateTime starts_at, decimal price)
        {
            return client.PostAsJsonAsync("/api/agent/confirm-showing", new
            {
                filmId = 1,
                screenId = screen_id,
                startsAt = starts_at.ToString("yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture),
                price = price
            });
        }

        private static Task<HttpResponseMessage> ConfirmPrice(HttpClient client, int showing_id, decimal price)
        {
            return client.PostAsJsonAsync("/api/agent/confirm-price", new { showingId = showing_id, price = price });
        }

        // what the database holds, read the same way the site loads it
        private static ShowingTable StoredShowings(TestCinema cinema)
        {
            ShowingTable table = new ShowingTable();
            cinema.Database.LoadShowings(table);
            return table;
        }

        private static bool HasAuditRow(FakeUserRepository users, string action)
        {
            foreach (AuditRow row in users.AuditRows.ToArray())
            {
                if (row.Action == action)
                {
                    return true;
                }
            }
            return false;
        }

        // ---------- the cards ----------

        [TestMethod]
        public async Task Chat_AdminPrepareShowing_ComesBackAsAShowingCardAndNothingIsSaved()
        {
            TestCinema cinema = MakeCinema();
            FakeAiClient ai = new FakeAiClient(
                AiReply.ArmCall("prepare_showing", new[]
                {
                    new AgentInput("film_id", "1"), new AgentInput("screen_id", "2"),
                    new AgentInput("starts_at", TOMORROW_TWO.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)),
                    new AgentInput("price", "180")
                }, "call_1"),
                AiReply.Ok("not used"));
            using (WebApplicationFactory<WebProgram> app = StartWebApp(cinema, ai))
            {
                JsonElement answer = await Ask(await SignedIn(app, ADMIN_EMAIL), "add Harbour Lights tomorrow at 14:00 on screen 2");

                JsonElement card = answer.GetProperty("showingProposal");
                Assert.AreEqual(JsonValueKind.Object, card.ValueKind, "the admin should get a showing card");
                Assert.AreEqual(1, card.GetProperty("filmId").GetInt32());
                Assert.AreEqual("Harbour Lights", card.GetProperty("filmTitle").GetString());
                Assert.AreEqual(2, card.GetProperty("screenId").GetInt32());
                Assert.AreEqual(180m, card.GetProperty("price").GetDecimal());
                Assert.AreEqual(TOMORROW_TWO, card.GetProperty("startsAt").GetDateTime());
                Assert.AreEqual(1, ai.CallCount, "the loop stops at the card, like a booking");
                Assert.AreEqual(1, StoredShowings(cinema).ListAll().Length, "nothing is saved before Confirm");
            }
        }

        [TestMethod]
        public async Task Chat_AdminSuggestPrice_ComesBackAsAPriceCardAndNothingChanges()
        {
            TestCinema cinema = MakeCinema();
            cinema.Database.OccupancyRows = new ShowingOccupancy[]
            {
                new ShowingOccupancy(5, 1, 1, DateTime.Today.AddDays(-3).AddHours(20), 0, 96)
            };
            FakeAiClient ai = new FakeAiClient(AiReply.ArmCall("suggest_price", new AgentInput[0], "call_1"), AiReply.Ok("not used"));
            using (WebApplicationFactory<WebProgram> app = StartWebApp(cinema, ai))
            {
                JsonElement answer = await Ask(await SignedIn(app, ADMIN_EMAIL), "any film that needs a lower price");

                JsonElement card = answer.GetProperty("priceProposal");
                Assert.AreEqual(JsonValueKind.Object, card.ValueKind, "the admin should get a price card");
                Assert.AreEqual(10, card.GetProperty("showingId").GetInt32());
                Assert.AreEqual("Harbour Lights", card.GetProperty("filmTitle").GetString());
                Assert.AreEqual(1, card.GetProperty("screenId").GetInt32());
                Assert.AreEqual(200m, card.GetProperty("oldPrice").GetDecimal());
                Assert.AreEqual(160m, card.GetProperty("newPrice").GetDecimal());
                Assert.AreEqual(200m, StoredShowings(cinema).FindShowing(10)!.Price, "nothing changes before Confirm");
            }
        }

        // ---------- confirm ----------

        [TestMethod]
        public async Task ConfirmShowing_Admin_AddsTheShowingAndWritesTheLog()
        {
            TestCinema cinema = MakeCinema();
            using (WebApplicationFactory<WebProgram> app = StartWebApp(cinema, new FakeAiClient()))
            {
                HttpResponseMessage response = await ConfirmShowing(await SignedIn(app, ADMIN_EMAIL), 2, TOMORROW_TWO, 180m);

                Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
                JsonElement answer = await ReadJson(response);
                Assert.AreEqual(11, answer.GetProperty("id").GetInt32(), "the next id after the highest one");
                StringAssert.Contains(answer.GetProperty("message").GetString() ?? "", "Harbour Lights");
                Showing? saved = StoredShowings(cinema).FindShowing(11);
                Assert.IsNotNull(saved);
                Assert.AreEqual(2, saved.ScreenId);
                Assert.AreEqual(TOMORROW_TWO, saved.StartsAt);
                Assert.AreEqual(180m, saved.Price);
                Assert.IsTrue(HasAuditRow(cinema.Users, CONFIRMED));
            }
        }

        [TestMethod]
        public async Task ConfirmShowing_ScreenAlreadyTaken_IsRefused()
        {
            TestCinema cinema = MakeCinema();
            using (WebApplicationFactory<WebProgram> app = StartWebApp(cinema, new FakeAiClient()))
            {
                HttpResponseMessage response = await ConfirmShowing(await SignedIn(app, ADMIN_EMAIL), 1, TOMORROW_EIGHT, 180m);

                Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
                StringAssert.Contains((await ReadJson(response)).GetProperty("message").GetString() ?? "", "already has a showing");
                Assert.AreEqual(1, StoredShowings(cinema).ListAll().Length);
            }
        }

        [TestMethod]
        public async Task ConfirmPrice_Admin_ChangesThePriceAndWritesTheLog()
        {
            TestCinema cinema = MakeCinema();
            using (WebApplicationFactory<WebProgram> app = StartWebApp(cinema, new FakeAiClient()))
            {
                HttpResponseMessage response = await ConfirmPrice(await SignedIn(app, ADMIN_EMAIL), 10, 160m);

                Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
                Assert.AreEqual(160m, StoredShowings(cinema).FindShowing(10)!.Price);
                Assert.IsTrue(HasAuditRow(cinema.Users, CONFIRMED));
            }
        }

        [TestMethod]
        public async Task ConfirmPrice_ZeroPrice_IsRefused()
        {
            TestCinema cinema = MakeCinema();
            using (WebApplicationFactory<WebProgram> app = StartWebApp(cinema, new FakeAiClient()))
            {
                HttpResponseMessage response = await ConfirmPrice(await SignedIn(app, ADMIN_EMAIL), 10, 0m);

                Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
                Assert.AreEqual(200m, StoredShowings(cinema).FindShowing(10)!.Price);
            }
        }

        // ---------- only the admin ----------

        [TestMethod]
        [DataRow(null, HttpStatusCode.Unauthorized)]
        [DataRow(STAFF_EMAIL, HttpStatusCode.Forbidden)]
        [DataRow(MEMBER_EMAIL, HttpStatusCode.Forbidden)]
        public async Task Confirm_NotAdmin_ChangesNothing(string? email, HttpStatusCode expected)
        {
            TestCinema cinema = MakeCinema();
            using (WebApplicationFactory<WebProgram> app = StartWebApp(cinema, new FakeAiClient()))
            {
                HttpClient client = await SignedIn(app, email);

                HttpResponseMessage showing = await ConfirmShowing(client, 2, TOMORROW_TWO, 180m);
                HttpResponseMessage price = await ConfirmPrice(client, 10, 160m);

                Assert.AreEqual(expected, showing.StatusCode);
                Assert.AreEqual(expected, price.StatusCode);
                Assert.AreEqual(1, StoredShowings(cinema).ListAll().Length);
                Assert.AreEqual(200m, StoredShowings(cinema).FindShowing(10)!.Price);
                Assert.IsFalse(HasAuditRow(cinema.Users, CONFIRMED));
            }
        }
    }
}
