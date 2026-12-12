// the chat answer carries the page the agent opened, so the chat panel can move there (card 523) (owner: divyesh)
// written before the code, so they fail first (red) and pass after (green)
// a fake ai client gives scripted replies, so these tests never call the real api
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using CinemaBooking.Agent;
using CinemaBooking.Data;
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
    public class WebAgentOpenPageTests
    {
        private const string DEAD_DATABASE =
            "Server=127.0.0.1,1;Database=CinemaBookingNoDb;User Id=none;Password=none;Connect Timeout=1;TrustServerCertificate=True;";

        private const string PASSWORD = "counter2026";
        private const string MEMBER_EMAIL = "anya@example.mu";

        private class TestCinema
        {
            public FakeDatabase Database = new FakeDatabase();
            public FakeUserRepository Users = new FakeUserRepository();
        }

        // film 1 and a member
        private static TestCinema MakeCinema()
        {
            TestCinema cinema = new TestCinema();
            cinema.Database.SaveFilm(new Film(1, "Harbour Lights", "Drama", 2025, 100, 0, "a night at the port", "harbour.jpg"));
            int anya_id = cinema.Database.SaveMember(new Member(0, "Anya Ramdin", MEMBER_EMAIL, "57001122", Tier.Standard, 0, 0, DateTime.Today.AddYears(-1)));
            string salt = PasswordHasher.GenerateSalt();
            cinema.Users.SaveUser(MEMBER_EMAIL, PasswordHasher.HashPassword(PASSWORD, salt), salt, Role.Customer, anya_id);
            return cinema;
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

        private static async Task<JsonElement> Ask(HttpClient client, string message)
        {
            HttpResponseMessage response = await client.PostAsJsonAsync("/api/agent/chat", new { message = message, page = "films" });
            Assert.AreEqual(HttpStatusCode.OK, response.StatusCode, "the chat should answer 200 for: " + message);
            string body = await response.Content.ReadAsStringAsync();
            using (JsonDocument document = JsonDocument.Parse(body))
            {
                return document.RootElement.Clone();
            }
        }

        private static bool HasPage(JsonElement answer, out string url)
        {
            url = "";
            if (!answer.TryGetProperty("page", out JsonElement page) || page.ValueKind != JsonValueKind.Object)
            {
                return false;
            }
            url = page.GetProperty("url").GetString() ?? "";
            return true;
        }

        [TestMethod]
        public async Task Chat_OpenPage_AnswerHasThePageAddressAndItsName()
        {
            FakeAiClient ai = new FakeAiClient(AiReply.ArmCall("open_page", new[] { new AgentInput("page", "film"), new AgentInput("film_id", "1") }));
            using WebApplicationFactory<WebProgram> app = StartWebApp(MakeCinema(), ai);
            HttpClient client = app.CreateClient();

            JsonElement answer = await Ask(client, "take me to Harbour Lights");

            Assert.IsTrue(HasPage(answer, out string url), "the answer should carry the page");
            Assert.AreEqual("/film.html?id=1", url);
            Assert.IsFalse(string.IsNullOrWhiteSpace(answer.GetProperty("page").GetProperty("label").GetString()));
        }

        [TestMethod]
        public async Task Chat_GuestAsksForMyBookings_AnswerHasNoPage()
        {
            FakeAiClient ai = new FakeAiClient(
                AiReply.ArmCall("open_page", new[] { new AgentInput("page", "my_bookings") }),
                AiReply.Ok("sign in first to see your bookings"));
            using WebApplicationFactory<WebProgram> app = StartWebApp(MakeCinema(), ai);
            HttpClient client = app.CreateClient();

            JsonElement answer = await Ask(client, "show my bookings");

            Assert.IsFalse(HasPage(answer, out _), "a guest has no bookings page to open");
        }

        [TestMethod]
        public async Task Chat_MemberAsksForMyBookings_AnswerHasTheBookingsPage()
        {
            FakeAiClient ai = new FakeAiClient(AiReply.ArmCall("open_page", new[] { new AgentInput("page", "my_bookings") }));
            using WebApplicationFactory<WebProgram> app = StartWebApp(MakeCinema(), ai);
            HttpClient client = app.CreateClient();
            HttpResponseMessage signed_in = await client.PostAsJsonAsync("/api/account/signin", new { email = MEMBER_EMAIL, password = PASSWORD });
            Assert.AreEqual(HttpStatusCode.OK, signed_in.StatusCode);

            JsonElement answer = await Ask(client, "show my bookings");

            Assert.IsTrue(HasPage(answer, out string url));
            Assert.AreEqual("/bookings.html", url);
        }
    }
}
