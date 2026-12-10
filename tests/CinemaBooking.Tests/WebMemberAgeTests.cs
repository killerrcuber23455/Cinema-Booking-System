// a signed in member's age on the website (card 451): the date of birth given at sign up is saved with the member,
// and the booking pages read the age from the account, never from the address (owner: divyesh)
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using CinemaBooking.Data;
using CinemaBooking.DataStructures;
using CinemaBooking.Models;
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
    public class WebMemberAgeTests
    {
        private const string DEAD_DATABASE =
            "Server=127.0.0.1,1;Database=CinemaBookingNoDb;User Id=none;Password=none;Connect Timeout=1;TrustServerCertificate=True;";

        private const string GOOD_PASSWORD = "popcorn2026";

        // film 2 is rated 15, showing 20 is tomorrow at Rs 300
        private static FakeDatabase RatedFilmShowing()
        {
            FakeDatabase database = new FakeDatabase();
            database.SaveFilm(new Film(2, "Silent Orbit", "Sci-Fi", 2025, 110, 15, "lost in orbit", "orbit.jpg"));
            database.SaveShowing(new Showing(20, 2, 2, DateTime.Today.AddDays(1).AddHours(21), 300m, new SeatGrid(8, 12)));
            return database;
        }

        private static WebApplicationFactory<WebProgram> StartWebApp(FakeDatabase database)
        {
            WebApplicationFactory<WebProgram> factory = new WebApplicationFactory<WebProgram>();

            return factory.WithWebHostBuilder(builder =>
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

        private static string BornYearsAgo(int years)
        {
            return DateTime.Today.AddYears(-years).AddDays(-1).ToString("yyyy-MM-dd");
        }

        private static async Task<JsonElement> ReadJson(HttpResponseMessage response)
        {
            string body = await response.Content.ReadAsStringAsync();
            using (JsonDocument document = JsonDocument.Parse(body))
            {
                return document.RootElement.Clone();
            }
        }

        // signs up a member through the site with a date of birth, so the client keeps the sign in cookie
        private static async Task SignUpMember(HttpClient client, string email, string date_of_birth)
        {
            object form = new
            {
                name = "Aanya Ramdin",
                email = email,
                phone = "+230 5712 3456",
                password = GOOD_PASSWORD,
                confirmPassword = GOOD_PASSWORD,
                dateOfBirth = date_of_birth
            };
            HttpResponseMessage response = await client.PostAsJsonAsync("/api/account/signup", form);
            Assert.AreEqual(HttpStatusCode.OK, response.StatusCode, "the member should be signed up for this test");
        }

        private static Member FindMemberByEmail(FakeDatabase database, string email)
        {
            Member[] members = database.GetAllMembers();
            for (int index = 0; index < members.Length; index++)
            {
                if (members[index].Email == email)
                {
                    return members[index];
                }
            }
            Assert.Fail("no member with " + email);
            return null!;
        }

        [TestMethod]
        public async Task SignUp_WithADateOfBirth_SavesItWithTheMember()
        {
            FakeDatabase database = RatedFilmShowing();
            using (WebApplicationFactory<WebProgram> app = StartWebApp(database))
            using (HttpClient client = app.CreateClient())
            {
                await SignUpMember(client, "aanya.dob@example.com", BornYearsAgo(30));

                Member member = FindMemberByEmail(database, "aanya.dob@example.com");
                Assert.AreEqual(DateTime.Today.AddYears(-30).AddDays(-1), member.DateOfBirth);
            }
        }

        [TestMethod]
        public async Task Quote_MemberOldEnough_IsNotLockedOutOfARatedFilm()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp(RatedFilmShowing()))
            using (HttpClient client = app.CreateClient())
            {
                await SignUpMember(client, "aanya.old@example.com", BornYearsAgo(30));

                HttpResponseMessage response = await client.GetAsync("/api/bookings/quote?showing=20&seats=A1");

                Assert.AreEqual(HttpStatusCode.OK, response.StatusCode, "a 30 year old member can book a film rated 15");
            }
        }

        [TestMethod]
        public async Task Quote_MemberTooYoung_IsRefusedWithTheAgeMessage()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp(RatedFilmShowing()))
            using (HttpClient client = app.CreateClient())
            {
                await SignUpMember(client, "aanya.young@example.com", BornYearsAgo(12));

                HttpResponseMessage response = await client.GetAsync("/api/bookings/quote?showing=20&seats=A1");

                Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
                Assert.AreEqual("This film is rated 15, you must be 15 or older to book it", (await ReadJson(response)).GetProperty("message").GetString());
            }
        }

        [TestMethod]
        public async Task Quote_MemberCannotUseTheAddressToLookOlder()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp(RatedFilmShowing()))
            using (HttpClient client = app.CreateClient())
            {
                await SignUpMember(client, "aanya.lie@example.com", BornYearsAgo(12));

                HttpResponseMessage response = await client.GetAsync("/api/bookings/quote?showing=20&seats=A1&birth=" + BornYearsAgo(40));

                Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode, "a member's age comes from the account, not from the address");
            }
        }

        [TestMethod]
        public async Task Book_MemberOldEnough_BooksARatedFilm()
        {
            FakeDatabase database = RatedFilmShowing();
            using (WebApplicationFactory<WebProgram> app = StartWebApp(database))
            using (HttpClient client = app.CreateClient())
            {
                await SignUpMember(client, "aanya.book@example.com", BornYearsAgo(30));

                object form = new { showingId = 20, seats = new string[] { "A1", "A2" } };
                HttpResponseMessage response = await client.PostAsJsonAsync("/api/bookings", form);

                Assert.AreEqual(HttpStatusCode.OK, response.StatusCode, "the member's age is read from the account");
                Assert.AreEqual(2, (await ReadJson(response)).GetProperty("seats").GetArrayLength());
            }
        }

        [TestMethod]
        public async Task Book_MemberTooYoung_BooksNothing()
        {
            FakeDatabase database = RatedFilmShowing();
            using (WebApplicationFactory<WebProgram> app = StartWebApp(database))
            using (HttpClient client = app.CreateClient())
            {
                await SignUpMember(client, "aanya.kid@example.com", BornYearsAgo(12));

                object form = new { showingId = 20, seats = new string[] { "A1" } };
                HttpResponseMessage response = await client.PostAsJsonAsync("/api/bookings", form);

                Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
                Assert.AreEqual(0, database.GetTakenSeats(20).Length);
            }
        }
    }
}
