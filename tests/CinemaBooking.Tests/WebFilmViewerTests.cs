// tests for the films list of the website (card 450): every film comes with whether this visitor may book it (owner: divyesh)
// a guest's age comes from the date of birth they gave on the landing page, a member's from their account.
// until card 507 is on dev a member has no date of birth yet, so a member can book rating 0 films only
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using CinemaBooking.Data;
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
    public class WebFilmViewerTests
    {
        private const string DEAD_DATABASE =
            "Server=127.0.0.1,1;Database=CinemaBookingNoDb;User Id=none;Password=none;Connect Timeout=1;TrustServerCertificate=True;";

        private const string GOOD_PASSWORD = "popcorn2026";

        // one film for each rating, so every test can see which ones are locked
        private static FakeDatabase FilmsForEveryRating()
        {
            FakeDatabase database = new FakeDatabase();
            database.SaveFilm(new Film(1, "Paper Moon", "Drama", 2024, 100, 0, "a quiet drama", "paper.jpg"));
            database.SaveFilm(new Film(2, "Iron Harbour", "Action", 2025, 120, 12, "a harbour chase", "iron.jpg"));
            database.SaveFilm(new Film(3, "Silent Orbit", "Sci-Fi", 2025, 110, 15, "lost in orbit", "orbit.jpg"));
            database.SaveFilm(new Film(4, "Midnight Kitchen", "Comedy", 2026, 95, 18, "a late night kitchen", "kitchen.jpg"));
            return database;
        }

        private static WebApplicationFactory<WebProgram> StartWebApp()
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
                    services.AddSingleton<IDatabase>(FilmsForEveryRating());
                    services.AddSingleton<IUserRepository>(new FakeUserRepository());
                });
            });
        }

        // a date of birth that makes the visitor this many years old today
        private static string BornYearsAgo(int years)
        {
            return DateTime.Today.AddYears(-years).AddDays(-1).ToString("yyyy-MM-dd");
        }

        private static async Task<JsonElement> GetViewerList(HttpClient client, string path)
        {
            HttpResponseMessage response = await client.GetAsync(path);
            Assert.AreEqual(HttpStatusCode.OK, response.StatusCode, path + " should answer 200");

            string body = await response.Content.ReadAsStringAsync();
            using (JsonDocument document = JsonDocument.Parse(body))
            {
                return document.RootElement.Clone();
            }
        }

        // the film with this title from the answer
        private static JsonElement FilmCalled(JsonElement answer, string title)
        {
            foreach (JsonElement film in answer.GetProperty("films").EnumerateArray())
            {
                if (film.GetProperty("title").GetString() == title)
                {
                    return film;
                }
            }

            Assert.Fail("the answer should have the film " + title);
            return default;
        }

        private static bool CanBook(JsonElement answer, string title)
        {
            return FilmCalled(answer, title).GetProperty("canBook").GetBoolean();
        }

        // ---------- the age itself ----------

        [TestMethod]
        public async Task Guest_TurningFifteenTomorrow_CannotBookA15Yet()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            using (HttpClient client = app.CreateClient())
            {
                string birth = DateTime.Today.AddYears(-15).AddDays(1).ToString("yyyy-MM-dd");
                JsonElement answer = await GetViewerList(client, "/api/films/viewer?birth=" + birth);

                Assert.AreEqual(14, answer.GetProperty("age").GetInt32(), "the birthday is tomorrow, so today the visitor is 14");
                Assert.IsFalse(CanBook(answer, "Silent Orbit"));
            }
        }

        [TestMethod]
        public async Task Guest_FifteenToday_CanBookA15()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            using (HttpClient client = app.CreateClient())
            {
                string birth = DateTime.Today.AddYears(-15).ToString("yyyy-MM-dd");
                JsonElement answer = await GetViewerList(client, "/api/films/viewer?birth=" + birth);

                Assert.AreEqual(15, answer.GetProperty("age").GetInt32());
                Assert.IsTrue(CanBook(answer, "Silent Orbit"));
            }
        }

        // ---------- guests ----------

        [TestMethod]
        public async Task Guest_Aged16_CanBookUpTo15ButNot18()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            using (HttpClient client = app.CreateClient())
            {
                JsonElement answer = await GetViewerList(client, "/api/films/viewer?birth=" + BornYearsAgo(16));

                Assert.AreEqual("guest", answer.GetProperty("viewer").GetString());
                Assert.AreEqual(16, answer.GetProperty("age").GetInt32());
                Assert.IsTrue(CanBook(answer, "Paper Moon"), "rating 0 is for all ages");
                Assert.IsTrue(CanBook(answer, "Iron Harbour"), "16 is old enough for 12");
                Assert.IsTrue(CanBook(answer, "Silent Orbit"), "16 is old enough for 15");
                Assert.IsFalse(CanBook(answer, "Midnight Kitchen"), "16 is too young for 18");
            }
        }

        [TestMethod]
        public async Task LockedFilm_StaysInTheListWithItsMessage()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            using (HttpClient client = app.CreateClient())
            {
                JsonElement answer = await GetViewerList(client, "/api/films/viewer?birth=" + BornYearsAgo(13));

                Assert.AreEqual(4, answer.GetProperty("films").GetArrayLength(), "locked films are still shown, greyed out");
                JsonElement locked = FilmCalled(answer, "Silent Orbit");
                Assert.AreEqual("this film is rated 15, you must be 15 or older to book it", locked.GetProperty("lockMessage").GetString());
                Assert.AreEqual("", FilmCalled(answer, "Iron Harbour").GetProperty("lockMessage").GetString(), "an open film has no message");
            }
        }

        [TestMethod]
        public async Task Guest_WithNoDateOfBirth_CanBookRating0OnlyAndIsAskedForIt()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            using (HttpClient client = app.CreateClient())
            {
                JsonElement answer = await GetViewerList(client, "/api/films/viewer");

                Assert.IsTrue(answer.GetProperty("needsBirthDate").GetBoolean(), "the page should ask for the date of birth");
                Assert.IsTrue(CanBook(answer, "Paper Moon"));
                Assert.IsFalse(CanBook(answer, "Iron Harbour"));
            }
        }

        [TestMethod]
        public async Task Guest_WithABirthDateInTheFuture_IsTreatedAsNoDate()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            using (HttpClient client = app.CreateClient())
            {
                string tomorrow = DateTime.Today.AddDays(1).ToString("yyyy-MM-dd");
                JsonElement answer = await GetViewerList(client, "/api/films/viewer?birth=" + tomorrow);

                Assert.IsTrue(answer.GetProperty("needsBirthDate").GetBoolean(), "a date of birth after today is not a real one");
                Assert.IsFalse(CanBook(answer, "Iron Harbour"));
            }
        }

        [TestMethod]
        public async Task Guest_WithNonsenseInsteadOfADate_IsTreatedAsNoDate()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            using (HttpClient client = app.CreateClient())
            {
                JsonElement answer = await GetViewerList(client, "/api/films/viewer?birth=banana");

                Assert.IsTrue(answer.GetProperty("needsBirthDate").GetBoolean());
                Assert.IsFalse(CanBook(answer, "Iron Harbour"));
            }
        }

        // ---------- members ----------

        [TestMethod]
        public async Task Member_IgnoresTheBirthInTheAddressAndUsesTheAccount()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            using (HttpClient client = app.CreateClient())
            {
                object sign_up = new
                {
                    name = "Aanya Ramdin",
                    email = "aanya@example.com",
                    phone = "+230 5712 3456",
                    password = GOOD_PASSWORD,
                    confirmPassword = GOOD_PASSWORD
                };
                HttpResponseMessage signed = await client.PostAsJsonAsync("/api/account/signup", sign_up);
                Assert.AreEqual(HttpStatusCode.OK, signed.StatusCode);

                // a member cannot make themselves older by changing the address
                JsonElement answer = await GetViewerList(client, "/api/films/viewer?birth=" + BornYearsAgo(40));

                Assert.AreEqual("member", answer.GetProperty("viewer").GetString());
                Assert.IsTrue(answer.GetProperty("needsBirthDate").GetBoolean(), "the account has no date of birth yet, so settings should ask for it");
                Assert.IsTrue(CanBook(answer, "Paper Moon"));
                Assert.IsFalse(CanBook(answer, "Midnight Kitchen"));
            }
        }

        // ---------- search and sort still work ----------

        [TestMethod]
        public async Task ViewerList_KeepsTheSearchAndSortOfTheFilmsList()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            using (HttpClient client = app.CreateClient())
            {
                JsonElement answer = await GetViewerList(client, "/api/films/viewer?genre=Drama&birth=" + BornYearsAgo(20));

                Assert.AreEqual(1, answer.GetProperty("films").GetArrayLength(), "only the drama is left");
                Assert.AreEqual("Paper Moon", answer.GetProperty("films")[0].GetProperty("title").GetString());
            }
        }
    }
}
