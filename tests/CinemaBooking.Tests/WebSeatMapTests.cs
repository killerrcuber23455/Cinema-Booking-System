// tests for the seat map of the website (card 451): one showing, its seats, which are taken, and the same age lock as the film page (owner: divyesh)
using System.Net;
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
    public class WebSeatMapTests
    {
        private const string DEAD_DATABASE =
            "Server=127.0.0.1,1;Database=CinemaBookingNoDb;User Id=none;Password=none;Connect Timeout=1;TrustServerCertificate=True;";

        // showing 10 is film 1 (all ages) tomorrow on screen 1 with C5 and C6 already booked,
        // showing 20 is film 2 (rated 15) tomorrow, showing 30 is film 1 and started an hour ago
        private static FakeDatabase ShowingsWithABooking()
        {
            FakeDatabase database = new FakeDatabase();
            database.SaveFilm(new Film(1, "Paper Moon", "Drama", 2024, 100, 0, "a quiet drama", "paper.jpg"));
            database.SaveFilm(new Film(2, "Silent Orbit", "Sci-Fi", 2025, 110, 15, "lost in orbit", "orbit.jpg"));

            DateTime tomorrow = DateTime.Today.AddDays(1);
            database.SaveShowing(new Showing(10, 1, 1, tomorrow.AddHours(20), 250m, new SeatGrid(8, 12)));
            database.SaveShowing(new Showing(20, 2, 2, tomorrow.AddHours(21), 300m, new SeatGrid(8, 12)));
            database.SaveShowing(new Showing(30, 1, 2, DateTime.Now.AddHours(-1), 250m, new SeatGrid(8, 12)));

            database.SaveBooking(new Booking(0, "CB-TAKEN", 10, null, "Ravi Bhunjun", "ravi@example.com", "+230 5700 0000",
                new string[] { "C5", "C6" }, 500m, 0, 0, BookingStatus.Confirmed, DateTime.Now));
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
                    services.AddSingleton<IDatabase>(ShowingsWithABooking());
                    services.AddSingleton<IUserRepository>(new FakeUserRepository());
                });
            });
        }

        private static string BornYearsAgo(int years)
        {
            return DateTime.Today.AddYears(-years).AddDays(-1).ToString("yyyy-MM-dd");
        }

        private static async Task<JsonElement> GetSeats(HttpClient client, string path)
        {
            HttpResponseMessage response = await client.GetAsync(path);
            Assert.AreEqual(HttpStatusCode.OK, response.StatusCode, path + " should answer 200");

            string body = await response.Content.ReadAsStringAsync();
            using (JsonDocument document = JsonDocument.Parse(body))
            {
                return document.RootElement.Clone();
            }
        }

        private static List<string> TakenSeats(JsonElement answer)
        {
            List<string> taken = new List<string>();
            foreach (JsonElement seat in answer.GetProperty("taken").EnumerateArray())
            {
                taken.Add(seat.GetString() ?? "");
            }
            return taken;
        }

        [TestMethod]
        public async Task SeatMap_SaysTheFilmTimeScreenAndPrice()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            using (HttpClient client = app.CreateClient())
            {
                JsonElement answer = await GetSeats(client, "/api/showings/10/seats");

                Assert.AreEqual("Paper Moon", answer.GetProperty("filmTitle").GetString());
                Assert.AreEqual(1, answer.GetProperty("filmId").GetInt32(), "the back button goes to this film");
                Assert.AreEqual(1, answer.GetProperty("screenId").GetInt32());
                Assert.AreEqual(250m, answer.GetProperty("price").GetDecimal());
                Assert.AreEqual(DateTime.Today.AddDays(1).AddHours(20), answer.GetProperty("startsAt").GetDateTime());
            }
        }

        [TestMethod]
        public async Task SeatMap_HasTheSizeOfTheScreen()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            using (HttpClient client = app.CreateClient())
            {
                JsonElement answer = await GetSeats(client, "/api/showings/10/seats");

                Assert.AreEqual(8, answer.GetProperty("rows").GetInt32(), "rows A to H");
                Assert.AreEqual(12, answer.GetProperty("seatsPerRow").GetInt32());
            }
        }

        [TestMethod]
        public async Task SeatMap_ListsTheSeatsAlreadyBooked()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            using (HttpClient client = app.CreateClient())
            {
                List<string> taken = TakenSeats(await GetSeats(client, "/api/showings/10/seats"));

                Assert.AreEqual(2, taken.Count);
                CollectionAssert.Contains(taken, "C5");
                CollectionAssert.Contains(taken, "C6");
            }
        }

        [TestMethod]
        public async Task SeatMap_DoesNotSayWhoBookedTheTakenSeats()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            using (HttpClient client = app.CreateClient())
            {
                HttpResponseMessage response = await client.GetAsync("/api/showings/10/seats");
                string body = await response.Content.ReadAsStringAsync();

                Assert.IsFalse(body.Contains("Ravi"), "another person's name must never reach the seat map");
                Assert.IsFalse(body.Contains("ravi@example.com"));
                Assert.IsFalse(body.Contains("CB-TAKEN"), "nor their booking reference");
            }
        }

        [TestMethod]
        public async Task Showing_ThatDoesNotExist_Answers404()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            using (HttpClient client = app.CreateClient())
            {
                HttpResponseMessage response = await client.GetAsync("/api/showings/999/seats");

                Assert.AreEqual(HttpStatusCode.NotFound, response.StatusCode);
            }
        }

        [TestMethod]
        public async Task Showing_ThatHasStarted_CannotBeBooked()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            using (HttpClient client = app.CreateClient())
            {
                JsonElement answer = await GetSeats(client, "/api/showings/30/seats");

                Assert.IsFalse(answer.GetProperty("canBook").GetBoolean());
                Assert.AreEqual("this showing has already started", answer.GetProperty("lockMessage").GetString(),
                    "the same words as BookingService");
            }
        }

        [TestMethod]
        public async Task LockedFilm_ShowsTheAgeMessageAndNoSeats()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            using (HttpClient client = app.CreateClient())
            {
                JsonElement answer = await GetSeats(client, "/api/showings/20/seats?birth=" + BornYearsAgo(13));

                Assert.IsFalse(answer.GetProperty("canBook").GetBoolean());
                Assert.AreEqual("This film is rated 15, you must be 15 or older to book it", answer.GetProperty("lockMessage").GetString());
                Assert.AreEqual(0, answer.GetProperty("rows").GetInt32(), "a locked showing sends no seat map");
            }
        }

        [TestMethod]
        public async Task OldEnoughGuest_GetsTheSeatMapOfA15()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            using (HttpClient client = app.CreateClient())
            {
                JsonElement answer = await GetSeats(client, "/api/showings/20/seats?birth=" + BornYearsAgo(16));

                Assert.IsTrue(answer.GetProperty("canBook").GetBoolean());
                Assert.AreEqual(8, answer.GetProperty("rows").GetInt32());
            }
        }
    }
}
