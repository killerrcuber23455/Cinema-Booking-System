// tests for the film page of the website (card 450): one film, its trailer, its showings, and the same age lock as the list (owner: divyesh)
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
    public class WebFilmDetailTests
    {
        private const string DEAD_DATABASE =
            "Server=127.0.0.1,1;Database=CinemaBookingNoDb;User Id=none;Password=none;Connect Timeout=1;TrustServerCertificate=True;";

        private const string GOOD_PASSWORD = "popcorn2026";

        // film 1 is for all ages with a youtube trailer and three showings (one already started),
        // film 2 is rated 15 with a short youtu.be link and one showing, film 3 has no trailer
        private static FakeDatabase FilmsWithShowings()
        {
            FakeDatabase database = new FakeDatabase();

            Film paper_moon = new Film(1, "Paper Moon", "Drama", 2024, 100, 0, "a quiet drama by the sea", "paper.jpg");
            paper_moon.TrailerUrl = "https://www.youtube.com/watch?v=dQw4w9WgXcQ";
            database.SaveFilm(paper_moon);

            Film silent_orbit = new Film(2, "Silent Orbit", "Sci-Fi", 2025, 110, 15, "lost in orbit", "orbit.jpg");
            silent_orbit.TrailerUrl = "https://youtu.be/aqz-KE-bpKQ";
            database.SaveFilm(silent_orbit);

            database.SaveFilm(new Film(3, "Iron Harbour", "Action", 2025, 120, 0, "a harbour chase", "iron.jpg"));

            DateTime tomorrow = DateTime.Today.AddDays(1);
            database.SaveShowing(new Showing(10, 1, 1, tomorrow.AddHours(20), 250m, new SeatGrid(8, 12)));
            database.SaveShowing(new Showing(11, 1, 2, tomorrow.AddHours(14), 200m, new SeatGrid(8, 12)));
            database.SaveShowing(new Showing(12, 1, 1, DateTime.Now.AddHours(-2), 250m, new SeatGrid(8, 12)));
            database.SaveShowing(new Showing(20, 2, 2, tomorrow.AddHours(21), 300m, new SeatGrid(8, 12)));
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
                    services.AddSingleton<IDatabase>(FilmsWithShowings());
                    services.AddSingleton<IUserRepository>(new FakeUserRepository());
                });
            });
        }

        private static string BornYearsAgo(int years)
        {
            return DateTime.Today.AddYears(-years).AddDays(-1).ToString("yyyy-MM-dd");
        }

        private static async Task<JsonElement> GetFilm(HttpClient client, string path)
        {
            HttpResponseMessage response = await client.GetAsync(path);
            Assert.AreEqual(HttpStatusCode.OK, response.StatusCode, path + " should answer 200");

            string body = await response.Content.ReadAsStringAsync();
            using (JsonDocument document = JsonDocument.Parse(body))
            {
                return document.RootElement.Clone();
            }
        }

        // ---------- the film ----------

        [TestMethod]
        public async Task Film_ComesBackWithItsDetails()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            using (HttpClient client = app.CreateClient())
            {
                JsonElement answer = await GetFilm(client, "/api/films/1/viewer");
                JsonElement film = answer.GetProperty("film");

                Assert.AreEqual("Paper Moon", film.GetProperty("title").GetString());
                Assert.AreEqual("a quiet drama by the sea", film.GetProperty("description").GetString());
                Assert.AreEqual(100, film.GetProperty("durationMinutes").GetInt32());
                Assert.IsTrue(film.GetProperty("canBook").GetBoolean(), "rating 0 is for all ages");
            }
        }

        [TestMethod]
        public async Task Film_ThatDoesNotExist_Answers404()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            using (HttpClient client = app.CreateClient())
            {
                HttpResponseMessage response = await client.GetAsync("/api/films/999/viewer");

                Assert.AreEqual(HttpStatusCode.NotFound, response.StatusCode);
            }
        }

        // ---------- the trailer ----------

        [TestMethod]
        public async Task Trailer_WatchLink_BecomesAPrivacyEmbedLink()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            using (HttpClient client = app.CreateClient())
            {
                JsonElement answer = await GetFilm(client, "/api/films/1/viewer");

                Assert.AreEqual("https://www.youtube-nocookie.com/embed/dQw4w9WgXcQ", answer.GetProperty("film").GetProperty("trailerEmbed").GetString(),
                    "the page plays the trailer in a frame, so it needs the embed address");
            }
        }

        [TestMethod]
        public async Task Trailer_ShortLink_BecomesAnEmbedLinkToo()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            using (HttpClient client = app.CreateClient())
            {
                JsonElement answer = await GetFilm(client, "/api/films/2/viewer?birth=" + BornYearsAgo(20));

                Assert.AreEqual("https://www.youtube-nocookie.com/embed/aqz-KE-bpKQ", answer.GetProperty("film").GetProperty("trailerEmbed").GetString());
            }
        }

        [TestMethod]
        public async Task Trailer_NoLink_GivesAnEmptyEmbed()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            using (HttpClient client = app.CreateClient())
            {
                JsonElement answer = await GetFilm(client, "/api/films/3/viewer");

                Assert.AreEqual("", answer.GetProperty("film").GetProperty("trailerEmbed").GetString(), "no trailer means no frame");
            }
        }

        // ---------- the showings ----------

        [TestMethod]
        public async Task Showings_AreEarliestFirst_AndSkipTheOnesAlreadyStarted()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            using (HttpClient client = app.CreateClient())
            {
                JsonElement showings = (await GetFilm(client, "/api/films/1/viewer")).GetProperty("showings");

                Assert.AreEqual(2, showings.GetArrayLength(), "the showing that started two hours ago is not offered");
                Assert.AreEqual(11, showings[0].GetProperty("id").GetInt32(), "14:00 comes before 20:00");
                Assert.AreEqual(10, showings[1].GetProperty("id").GetInt32());
            }
        }

        [TestMethod]
        public async Task Showing_SaysItsScreenPriceAndSeatsLeft()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            using (HttpClient client = app.CreateClient())
            {
                JsonElement first = (await GetFilm(client, "/api/films/1/viewer")).GetProperty("showings")[0];

                Assert.AreEqual(2, first.GetProperty("screenId").GetInt32());
                Assert.AreEqual(200m, first.GetProperty("price").GetDecimal());
                Assert.AreEqual(96, first.GetProperty("seatsLeft").GetInt32(), "8 rows of 12 seats, none booked yet");
            }
        }

        // ---------- the age lock ----------

        [TestMethod]
        public async Task LockedFilm_ShowsTheMessageAndNoShowings()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            using (HttpClient client = app.CreateClient())
            {
                // a 13 year old who types the address of a 15 film still cannot reach its showings
                JsonElement answer = await GetFilm(client, "/api/films/2/viewer?birth=" + BornYearsAgo(13));
                JsonElement film = answer.GetProperty("film");

                Assert.IsFalse(film.GetProperty("canBook").GetBoolean());
                Assert.AreEqual("This film is rated 15, you must be 15 or older to book it", film.GetProperty("lockMessage").GetString());
                Assert.AreEqual(0, answer.GetProperty("showings").GetArrayLength(), "a locked film offers no showing to pick");
            }
        }

        [TestMethod]
        public async Task OldEnoughGuest_SeesTheShowingsOfA15()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            using (HttpClient client = app.CreateClient())
            {
                JsonElement answer = await GetFilm(client, "/api/films/2/viewer?birth=" + BornYearsAgo(16));

                Assert.IsTrue(answer.GetProperty("film").GetProperty("canBook").GetBoolean());
                Assert.AreEqual(1, answer.GetProperty("showings").GetArrayLength());
            }
        }

        [TestMethod]
        public async Task Member_CannotUnlockAFilmThroughTheAddress()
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

                JsonElement answer = await GetFilm(client, "/api/films/2/viewer?birth=" + BornYearsAgo(40));

                Assert.AreEqual("member", answer.GetProperty("viewer").GetString());
                Assert.IsFalse(answer.GetProperty("film").GetProperty("canBook").GetBoolean(), "the account has no date of birth yet");
                Assert.AreEqual(0, answer.GetProperty("showings").GetArrayLength());
            }
        }
    }
}
