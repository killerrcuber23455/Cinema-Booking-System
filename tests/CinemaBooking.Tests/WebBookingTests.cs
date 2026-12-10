// tests for booking on the website (card 451): the price before booking, then the booking itself (owner: divyesh)
// every rule comes from BookingService and LoyaltyService, the page only shows what the controller says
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
    public class WebBookingTests
    {
        private const string DEAD_DATABASE =
            "Server=127.0.0.1,1;Database=CinemaBookingNoDb;User Id=none;Password=none;Connect Timeout=1;TrustServerCertificate=True;";

        private const string GOOD_PASSWORD = "popcorn2026";

        // showing 10 is film 1 (all ages) tomorrow at Rs 250 with C5 and C6 already booked,
        // showing 20 is film 2 (rated 15) tomorrow at Rs 300, showing 30 is film 1 and started an hour ago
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

        private static object GuestBooking(int showing_id, string[] seats)
        {
            return new
            {
                showingId = showing_id,
                seats = seats,
                guestName = "Leela Doorgakant",
                guestEmail = "leela@example.com",
                guestPhone = "+230 5765 4321",
                birth = BornYearsAgo(30)
            };
        }

        private static async Task<JsonElement> ReadJson(HttpResponseMessage response)
        {
            string body = await response.Content.ReadAsStringAsync();
            using (JsonDocument document = JsonDocument.Parse(body))
            {
                return document.RootElement.Clone();
            }
        }

        // signs up a member through the site, so the client keeps the sign in cookie
        private static async Task SignUpMember(HttpClient client, string email)
        {
            object form = new { name = "Aanya Ramdin", email = email, phone = "+230 5712 3456", password = GOOD_PASSWORD, confirmPassword = GOOD_PASSWORD };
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

        private static async Task<List<string>> TakenSeats(HttpClient client, int showing_id)
        {
            JsonElement map = await ReadJson(await client.GetAsync("/api/showings/" + showing_id + "/seats?birth=" + BornYearsAgo(30)));
            List<string> taken = new List<string>();
            foreach (JsonElement seat in map.GetProperty("taken").EnumerateArray())
            {
                taken.Add(seat.GetString() ?? "");
            }
            return taken;
        }

        // ---------- the price before booking ----------

        [TestMethod]
        public async Task Quote_Guest_PaysTheFullPriceAndEarnsNoPoints()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp(ShowingsWithABooking()))
            using (HttpClient client = app.CreateClient())
            {
                HttpResponseMessage response = await client.GetAsync("/api/bookings/quote?showing=10&seats=A1,A2");
                Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
                JsonElement quote = await ReadJson(response);

                Assert.AreEqual(2, quote.GetProperty("seatCount").GetInt32());
                Assert.AreEqual(500m, quote.GetProperty("ticketTotal").GetDecimal(), "2 seats at Rs 250");
                Assert.AreEqual(0m, quote.GetProperty("discountPercent").GetDecimal(), "a guest has no tier");
                Assert.AreEqual(500m, quote.GetProperty("total").GetDecimal());
                Assert.AreEqual(0, quote.GetProperty("pointsEarned").GetInt32(), "a guest earns no points");
                Assert.AreEqual("guest", quote.GetProperty("viewer").GetString());
            }
        }

        [TestMethod]
        public async Task Quote_SilverMember_GetsTheTierDiscountAndItsPoints()
        {
            FakeDatabase database = ShowingsWithABooking();
            using (WebApplicationFactory<WebProgram> app = StartWebApp(database))
            using (HttpClient client = app.CreateClient())
            {
                await SignUpMember(client, "silver@example.com");
                Member member = FindMemberByEmail(database, "silver@example.com");
                database.UpdateMemberPoints(member.Id, 150, 150, Tier.Silver);

                JsonElement quote = await ReadJson(await client.GetAsync("/api/bookings/quote?showing=10&seats=A1,A2"));

                Assert.AreEqual("Silver", quote.GetProperty("tier").GetString());
                Assert.AreEqual(5m, quote.GetProperty("discountPercent").GetDecimal());
                Assert.AreEqual(475m, quote.GetProperty("total").GetDecimal(), "Rs 500 less 5%");
                Assert.AreEqual(LoyaltyService.PointsEarned(475m, Tier.Silver), quote.GetProperty("pointsEarned").GetInt32(),
                    "the points must come from LoyaltyService, the same rule as the booking");
                Assert.AreEqual("Aanya Ramdin", quote.GetProperty("name").GetString(), "the summary shows the member's own name");
            }
        }

        [TestMethod]
        public async Task Quote_TakenSeat_IsRefusedWithTheSeatName()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp(ShowingsWithABooking()))
            using (HttpClient client = app.CreateClient())
            {
                HttpResponseMessage response = await client.GetAsync("/api/bookings/quote?showing=10&seats=A1,C5");

                Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
                Assert.AreEqual("seat C5 is already taken", (await ReadJson(response)).GetProperty("message").GetString());
            }
        }

        [TestMethod]
        public async Task Quote_UnknownShowing_IsNotFound()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp(ShowingsWithABooking()))
            using (HttpClient client = app.CreateClient())
            {
                HttpResponseMessage response = await client.GetAsync("/api/bookings/quote?showing=999&seats=A1");

                Assert.AreEqual(HttpStatusCode.NotFound, response.StatusCode);
            }
        }

        // ---------- the booking ----------

        [TestMethod]
        public async Task Book_Guest_GetsAReferenceAndTheSeatsAreTaken()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp(ShowingsWithABooking()))
            using (HttpClient client = app.CreateClient())
            {
                HttpResponseMessage response = await client.PostAsJsonAsync("/api/bookings", GuestBooking(10, new string[] { "A1", "A2" }));
                Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
                JsonElement ticket = await ReadJson(response);

                StringAssert.StartsWith(ticket.GetProperty("reference").GetString(), "CB-");
                Assert.AreEqual("Paper Moon", ticket.GetProperty("filmTitle").GetString());
                Assert.AreEqual(500m, ticket.GetProperty("total").GetDecimal());
                Assert.AreEqual("leela@example.com", ticket.GetProperty("email").GetString());

                List<string> taken = await TakenSeats(client, 10);
                CollectionAssert.Contains(taken, "A1");
                CollectionAssert.Contains(taken, "A2");
            }
        }

        [TestMethod]
        public async Task Book_GuestWithoutPhone_IsRefusedAndNothingIsBooked()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp(ShowingsWithABooking()))
            using (HttpClient client = app.CreateClient())
            {
                object no_phone = new { showingId = 10, seats = new string[] { "A1" }, guestName = "Leela Doorgakant", guestEmail = "leela@example.com", guestPhone = "", birth = BornYearsAgo(30) };
                HttpResponseMessage response = await client.PostAsJsonAsync("/api/bookings", no_phone);

                Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
                Assert.IsFalse(string.IsNullOrEmpty((await ReadJson(response)).GetProperty("message").GetString()), "the guest must be told what is missing");
                CollectionAssert.DoesNotContain(await TakenSeats(client, 10), "A1");
            }
        }

        [TestMethod]
        public async Task Book_OneTakenSeat_RefusesTheWholeBooking()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp(ShowingsWithABooking()))
            using (HttpClient client = app.CreateClient())
            {
                HttpResponseMessage response = await client.PostAsJsonAsync("/api/bookings", GuestBooking(10, new string[] { "A1", "C5" }));

                Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
                Assert.AreEqual("seat C5 is already taken", (await ReadJson(response)).GetProperty("message").GetString());
                CollectionAssert.DoesNotContain(await TakenSeats(client, 10), "A1", "all seats or none");
            }
        }

        [TestMethod]
        public async Task Book_TheSameSeatTwice_SecondIsRefused()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp(ShowingsWithABooking()))
            using (HttpClient client = app.CreateClient())
            {
                HttpResponseMessage first = await client.PostAsJsonAsync("/api/bookings", GuestBooking(10, new string[] { "B4" }));
                HttpResponseMessage second = await client.PostAsJsonAsync("/api/bookings", GuestBooking(10, new string[] { "B4" }));

                Assert.AreEqual(HttpStatusCode.OK, first.StatusCode);
                Assert.AreEqual(HttpStatusCode.BadRequest, second.StatusCode);
            }
        }

        [TestMethod]
        public async Task Book_StartedShowing_IsRefused()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp(ShowingsWithABooking()))
            using (HttpClient client = app.CreateClient())
            {
                HttpResponseMessage response = await client.PostAsJsonAsync("/api/bookings", GuestBooking(30, new string[] { "A1" }));

                Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
                Assert.AreEqual("this showing has already started", (await ReadJson(response)).GetProperty("message").GetString());
            }
        }

        [TestMethod]
        public async Task Book_GuestTooYoung_IsRefusedByTheServer()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp(ShowingsWithABooking()))
            using (HttpClient client = app.CreateClient())
            {
                object child = new { showingId = 20, seats = new string[] { "A1" }, guestName = "Kiran Ramdin", guestEmail = "kiran@example.com", guestPhone = "+230 5711 1111", birth = BornYearsAgo(12) };
                HttpResponseMessage response = await client.PostAsJsonAsync("/api/bookings", child);

                Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode, "the age lock must hold even if the page is edited");
                Assert.AreEqual("This film is rated 15, you must be 15 or older to book it", (await ReadJson(response)).GetProperty("message").GetString());
            }
        }

        [TestMethod]
        public async Task Book_BadSeatCode_IsRefused()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp(ShowingsWithABooking()))
            using (HttpClient client = app.CreateClient())
            {
                HttpResponseMessage response = await client.PostAsJsonAsync("/api/bookings", GuestBooking(10, new string[] { "Z9" }));

                Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
            }
        }

        [TestMethod]
        public async Task Book_SignedInMember_UsesTheAccountAndEarnsPoints()
        {
            FakeDatabase database = ShowingsWithABooking();
            using (WebApplicationFactory<WebProgram> app = StartWebApp(database))
            using (HttpClient client = app.CreateClient())
            {
                await SignUpMember(client, "aanya@example.com");

                // the form sends no guest details, a member books as themselves
                object member_booking = new { showingId = 10, seats = new string[] { "D1", "D2" }, guestName = "", guestEmail = "", guestPhone = "" };
                HttpResponseMessage response = await client.PostAsJsonAsync("/api/bookings", member_booking);
                Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
                JsonElement ticket = await ReadJson(response);

                Assert.AreEqual("Aanya Ramdin", ticket.GetProperty("name").GetString());
                Assert.AreEqual("aanya@example.com", ticket.GetProperty("email").GetString());
                Assert.AreEqual(LoyaltyService.PointsEarned(500m, Tier.Standard), ticket.GetProperty("pointsEarned").GetInt32());

                Member member = FindMemberByEmail(database, "aanya@example.com");
                Booking[] bookings = database.GetBookingsForMember(member.Id);
                Assert.AreEqual(1, bookings.Length, "the booking belongs to the member");
            }
        }
    }
}
