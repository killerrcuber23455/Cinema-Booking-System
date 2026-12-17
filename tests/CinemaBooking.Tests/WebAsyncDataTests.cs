// tests for the async database calls of the website (card 479): the seat map and My bookings (owner: divyesh)
// the fake database writes no async versions of its own, so these also check the plain methods are used for them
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
    public class WebAsyncDataTests
    {
        private const string DEAD_DATABASE =
            "Server=127.0.0.1,1;Database=CinemaBookingNoDb;User Id=none;Password=none;Connect Timeout=1;TrustServerCertificate=True;";

        // showing 10 is film 1 (all ages) tomorrow with C5 and C6 booked
        private static FakeDatabase OneShowing()
        {
            FakeDatabase database = new FakeDatabase();
            database.SaveFilm(new Film(1, "Paper Moon", "Drama", 2024, 100, 0, "a quiet drama", "paper.jpg"));
            database.SaveShowing(new Showing(10, 1, 1, DateTime.Today.AddDays(1).AddHours(20), 250m, new SeatGrid(8, 12)));
            database.SaveBooking(GuestBooking("CB-TAKEN", "C5", "C6"));
            return database;
        }

        private static Booking GuestBooking(string reference, params string[] seats)
        {
            return new Booking(0, reference, 10, null, "Ravi Bhunjun", "ravi@example.com", "+230 5700 0000",
                seats, 250m * seats.Length, 0, 0, BookingStatus.Confirmed, DateTime.Now);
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

        private static async Task<List<string>> TakenSeats(HttpClient client)
        {
            HttpResponseMessage response = await client.GetAsync("/api/showings/10/seats");
            Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);

            List<string> taken = new List<string>();
            using (JsonDocument document = JsonDocument.Parse(await response.Content.ReadAsStringAsync()))
            {
                foreach (JsonElement seat in document.RootElement.GetProperty("taken").EnumerateArray())
                {
                    taken.Add(seat.GetString() ?? "");
                }
            }
            return taken;
        }

        [TestMethod]
        public async Task SeatMap_SeatBookedOnAnotherPc_ShowsAsTaken()
        {
            FakeDatabase database = OneShowing();
            using (WebApplicationFactory<WebProgram> app = StartWebApp(database))
            using (HttpClient client = app.CreateClient())
            {
                // the first call starts the site, then D4 is saved straight into the database, so the grid does not know it
                await TakenSeats(client);
                database.SaveBooking(GuestBooking("CB-OTHER", "D4"));

                List<string> taken = await TakenSeats(client);

                CollectionAssert.Contains(taken, "D4");
                CollectionAssert.Contains(taken, "C5");
                CollectionAssert.Contains(taken, "C6");
            }
        }

        [TestMethod]
        public async Task SeatMap_SeatInGridAndDatabase_IsListedOnce()
        {
            FakeDatabase database = OneShowing();
            using (WebApplicationFactory<WebProgram> app = StartWebApp(database))
            using (HttpClient client = app.CreateClient())
            {
                List<string> taken = await TakenSeats(client);

                Assert.HasCount(2, taken);
            }
        }

        [TestMethod]
        public async Task SeatMap_TakenSeatsCannotBeRead_StillShowsTheGrid()
        {
            FakeDatabase database = OneShowing();
            using (WebApplicationFactory<WebProgram> app = StartWebApp(database))
            using (HttpClient client = app.CreateClient())
            {
                await TakenSeats(client);
                database.ThrowOnTakenSeats = true;

                List<string> taken = await TakenSeats(client);

                Assert.HasCount(2, taken);
                CollectionAssert.Contains(taken, "C5");
            }
        }

        [TestMethod]
        public async Task DefaultAsyncVersions_GiveTheSameAnswerAsThePlainMethods()
        {
            IDatabase database = OneShowing();

            Assert.AreEqual(string.Join(",", database.GetTakenSeats(10)),
                string.Join(",", await database.GetTakenSeatsAsync(10)));

            int new_id = await database.SaveBookingAsync(GuestBooking("CB-ASYNC", "E1"));
            Assert.IsGreaterThan(0, new_id);
            CollectionAssert.Contains(database.GetTakenSeats(10), "E1");

            Assert.AreEqual(-1, await database.SaveBookingAsync(GuestBooking("CB-AGAIN", "E1")));
            Assert.HasCount(0, await database.GetBookingsForMemberAsync(99));
        }
    }
}
