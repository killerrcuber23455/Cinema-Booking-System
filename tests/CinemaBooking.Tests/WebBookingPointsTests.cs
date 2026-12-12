// a member picks points on the details page and pays less (card 330) (owner: divyesh)
// written before the code, so they fail first (red) and pass after (green)
// the quote and the booking use the same rules as BookingService, the page only shows what comes back
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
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
    public class WebBookingPointsTests
    {
        private const string DEAD_DATABASE =
            "Server=127.0.0.1,1;Database=CinemaBookingNoDb;User Id=none;Password=none;Connect Timeout=1;TrustServerCertificate=True;";

        private const string GOOD_PASSWORD = "popcorn2026";
        private const string EMAIL = "aanya@example.com";

        // showing 10 is film 1 (all ages) tomorrow at Rs 250
        private static FakeDatabase MakeDatabase()
        {
            FakeDatabase database = new FakeDatabase();
            database.SaveFilm(new Film(1, "Paper Moon", "Drama", 2024, 100, 0, "a quiet drama", "paper.jpg"));
            database.SaveShowing(new Showing(10, 1, 1, DateTime.Today.AddDays(1).AddHours(20), 250m, new SeatGrid(8, 12)));
            return database;
        }

        private static WebApplicationFactory<WebProgram> StartWebApp(FakeDatabase database)
        {
            return new WebApplicationFactory<WebProgram>().WithWebHostBuilder(builder =>
            {
                builder.ConfigureAppConfiguration((context, config) =>
                {
                    Dictionary<string, string?> settings = new Dictionary<string, string?>();
                    settings["ConnectionStrings:CinemaDb"] = DEAD_DATABASE;
                    config.AddInMemoryCollection(settings);
                });

                builder.ConfigureTestServices(services =>
                {
                    services.AddSingleton<IDatabase>(database);
                    services.AddSingleton<IUserRepository>(new FakeUserRepository());
                });
            });
        }

        // signs up a member through the site and gives them points, the client keeps the sign in cookie
        private static async Task<int> SignUpMemberWithPoints(HttpClient client, FakeDatabase database, int points)
        {
            object form = new { name = "Aanya Ramdin", email = EMAIL, phone = "+230 5712 3456", password = GOOD_PASSWORD, confirmPassword = GOOD_PASSWORD };
            HttpResponseMessage response = await client.PostAsJsonAsync("/api/account/signup", form);
            Assert.AreEqual(HttpStatusCode.OK, response.StatusCode, "the member should be signed up for this test");

            Member member = FindMember(database);
            database.UpdateMemberPoints(member.Id, points, points, Tier.Standard);
            return member.Id;
        }

        private static Member FindMember(FakeDatabase database)
        {
            Member[] members = database.GetAllMembers();
            for (int index = 0; index < members.Length; index++)
            {
                if (members[index].Email == EMAIL)
                {
                    return members[index];
                }
            }
            Assert.Fail("no member with " + EMAIL);
            return null!;
        }

        private static async Task<JsonElement> ReadJson(HttpResponseMessage response)
        {
            string body = await response.Content.ReadAsStringAsync();
            using (JsonDocument document = JsonDocument.Parse(body))
            {
                return document.RootElement.Clone();
            }
        }

        [TestMethod]
        public async Task Quote_MemberWith250Points_Shows200AsTheMostToUse()
        {
            FakeDatabase database = MakeDatabase();
            using (WebApplicationFactory<WebProgram> app = StartWebApp(database))
            {
                HttpClient client = app.CreateClient();
                await SignUpMemberWithPoints(client, database, 250);

                HttpResponseMessage response = await client.GetAsync("/api/bookings/quote?showing=10&seats=A1");

                Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
                JsonElement quote = await ReadJson(response);
                Assert.AreEqual(250, quote.GetProperty("pointsBalance").GetInt32());
                Assert.AreEqual(200, quote.GetProperty("maxPointsToUse").GetInt32(), "whole blocks of 100 only");
                Assert.AreEqual(0, quote.GetProperty("pointsToUse").GetInt32());
                Assert.AreEqual(250m, quote.GetProperty("total").GetDecimal());
            }
        }

        [TestMethod]
        public async Task Quote_MemberUses200Points_TakesRs100Off()
        {
            FakeDatabase database = MakeDatabase();
            using (WebApplicationFactory<WebProgram> app = StartWebApp(database))
            {
                HttpClient client = app.CreateClient();
                await SignUpMemberWithPoints(client, database, 250);

                JsonElement quote = await ReadJson(await client.GetAsync("/api/bookings/quote?showing=10&seats=A1&points=200"));

                Assert.AreEqual(200, quote.GetProperty("pointsToUse").GetInt32());
                Assert.AreEqual(100m, quote.GetProperty("pointsDiscount").GetDecimal());
                Assert.AreEqual(250m, quote.GetProperty("afterTier").GetDecimal());
                Assert.AreEqual(150m, quote.GetProperty("total").GetDecimal());
                Assert.AreEqual(15, quote.GetProperty("pointsEarned").GetInt32(), "points are earned on Rs 150");
            }
        }

        [TestMethod]
        public async Task Quote_GuestWithPoints_IsRefused()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp(MakeDatabase()))
            {
                HttpResponseMessage response = await app.CreateClient().GetAsync("/api/bookings/quote?showing=10&seats=A1&points=100");

                Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
                Assert.AreEqual(BookingService.ONLY_MEMBERS_POINTS_TEXT, (await ReadJson(response)).GetProperty("message").GetString());
            }
        }

        [TestMethod]
        public async Task Book_MemberUses100Points_PaysLessAndTheBalanceDrops()
        {
            FakeDatabase database = MakeDatabase();
            using (WebApplicationFactory<WebProgram> app = StartWebApp(database))
            {
                HttpClient client = app.CreateClient();
                int member_id = await SignUpMemberWithPoints(client, database, 250);

                HttpResponseMessage response = await client.PostAsJsonAsync("/api/bookings", new { showingId = 10, seats = new[] { "A1" }, pointsToUse = 100 });

                Assert.AreEqual(HttpStatusCode.OK, response.StatusCode, await response.Content.ReadAsStringAsync());
                JsonElement ticket = await ReadJson(response);
                Assert.AreEqual(200m, ticket.GetProperty("total").GetDecimal());
                Assert.AreEqual(20, ticket.GetProperty("pointsEarned").GetInt32());
                Assert.AreEqual(170, database.GetMemberById(member_id)!.Points, "250 - 100 used + 20 earned");
            }
        }

        [TestMethod]
        public async Task Book_MemberAsksForMorePointsThanTheyHave_IsRefused()
        {
            FakeDatabase database = MakeDatabase();
            using (WebApplicationFactory<WebProgram> app = StartWebApp(database))
            {
                HttpClient client = app.CreateClient();
                int member_id = await SignUpMemberWithPoints(client, database, 250);

                HttpResponseMessage response = await client.PostAsJsonAsync("/api/bookings", new { showingId = 10, seats = new[] { "A1" }, pointsToUse = 300 });

                Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
                Assert.AreEqual("you do not have that many points", (await ReadJson(response)).GetProperty("message").GetString());
                Assert.AreEqual(250, database.GetMemberById(member_id)!.Points);
            }
        }
    }
}
