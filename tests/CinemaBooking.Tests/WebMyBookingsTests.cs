// my bookings on the website (card 452): a member's own list, finding a booking by reference,
// cancelling it, and changing the password from settings (owner: divyesh)
// every rule stays in C#: BookingService cancels, AuthService changes the password, the pages only show the answers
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
    public class WebMyBookingsTests
    {
        private const string DEAD_DATABASE =
            "Server=127.0.0.1,1;Database=CinemaBookingNoDb;User Id=none;Password=none;Connect Timeout=1;TrustServerCertificate=True;";

        private const string GOOD_PASSWORD = "popcorn2026";
        private const string NEW_PASSWORD = "nachos2026";
        private const string GUEST_EMAIL = "ravi.guest@example.com";
        private const string NOT_FOUND_MESSAGE = "no booking found with this reference";

        // film 1 is for everyone (rated 0), showing 10 is tomorrow at Rs 200
        private static FakeDatabase OpenShowing()
        {
            FakeDatabase database = new FakeDatabase();
            database.SaveFilm(new Film(1, "Harbour Lights", "Drama", 2025, 100, 0, "a night at the port", "harbour.jpg"));
            database.SaveShowing(new Showing(10, 1, 1, DateTime.Today.AddDays(1).AddHours(19), 200m, new SeatGrid(8, 12)));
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

        private static async Task<JsonElement> ReadJson(HttpResponseMessage response)
        {
            string body = await response.Content.ReadAsStringAsync();
            using (JsonDocument document = JsonDocument.Parse(body))
            {
                return document.RootElement.Clone();
            }
        }

        private static async Task SignUpMember(HttpClient client, string email)
        {
            object form = new
            {
                name = "Aanya Ramdin",
                email = email,
                phone = "+230 5712 3456",
                password = GOOD_PASSWORD,
                confirmPassword = GOOD_PASSWORD,
                dateOfBirth = DateTime.Today.AddYears(-30).ToString("yyyy-MM-dd")
            };
            HttpResponseMessage response = await client.PostAsJsonAsync("/api/account/signup", form);
            Assert.AreEqual(HttpStatusCode.OK, response.StatusCode, "the member should be signed up for this test");
        }

        // books seats through the site and gives back the reference on the ticket
        private static async Task<string> Book(HttpClient client, string[] seats, bool as_guest)
        {
            object form = as_guest
                ? new { showingId = 10, seats = seats, guestName = "Ravi Seetohul", guestEmail = GUEST_EMAIL, guestPhone = "+230 5800 1122" }
                : (object)new { showingId = 10, seats = seats };
            HttpResponseMessage response = await client.PostAsJsonAsync("/api/bookings", form);
            Assert.AreEqual(HttpStatusCode.OK, response.StatusCode, "the booking should be made for this test");
            return (await ReadJson(response)).GetProperty("reference").GetString()!;
        }

        private static async Task<HttpResponseMessage> Cancel(HttpClient client, string reference, string email)
        {
            return await client.PostAsJsonAsync("/api/bookings/" + reference + "/cancel", new { email = email });
        }

        // ---------- my bookings ----------

        [TestMethod]
        public async Task Mine_NotSignedIn_IsRefused()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp(OpenShowing()))
            using (HttpClient client = app.CreateClient())
            {
                HttpResponseMessage response = await client.GetAsync("/api/bookings/mine");

                Assert.AreEqual(HttpStatusCode.Unauthorized, response.StatusCode);
            }
        }

        [TestMethod]
        public async Task Mine_SignedInMember_ListsOnlyTheirOwnBookings()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp(OpenShowing()))
            using (HttpClient guest = app.CreateClient())
            using (HttpClient client = app.CreateClient())
            {
                await Book(guest, new[] { "A1" }, true);
                await SignUpMember(client, "aanya.mine@example.com");
                string reference = await Book(client, new[] { "C5", "C6" }, false);

                JsonElement list = await ReadJson(await client.GetAsync("/api/bookings/mine"));

                Assert.AreEqual(1, list.GetArrayLength(), "the guest booking is not the member's");
                JsonElement first = list[0];
                Assert.AreEqual(reference, first.GetProperty("reference").GetString());
                Assert.AreEqual("Harbour Lights", first.GetProperty("filmTitle").GetString());
                Assert.AreEqual(2, first.GetProperty("seats").GetArrayLength());
                Assert.AreEqual("Confirmed", first.GetProperty("status").GetString());
            }
        }

        // ---------- find a booking ----------

        [TestMethod]
        public async Task Find_GuestWithTheRightEmail_SeesTheBooking()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp(OpenShowing()))
            using (HttpClient client = app.CreateClient())
            {
                string reference = await Book(client, new[] { "B2" }, true);

                HttpResponseMessage response = await client.GetAsync(
                    "/api/bookings/find?reference=" + reference + "&email=RAVI.GUEST@example.com");

                Assert.AreEqual(HttpStatusCode.OK, response.StatusCode, "capital letters in the email are ignored");
                Assert.AreEqual(reference, (await ReadJson(response)).GetProperty("reference").GetString());
            }
        }

        [TestMethod]
        public async Task Find_GuestWithTheWrongEmail_GetsNotFound()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp(OpenShowing()))
            using (HttpClient client = app.CreateClient())
            {
                string reference = await Book(client, new[] { "B3" }, true);

                HttpResponseMessage response = await client.GetAsync(
                    "/api/bookings/find?reference=" + reference + "&email=someone.else@example.com");

                // the same answer as a missing reference, so nobody can guess other people's references
                Assert.AreEqual(HttpStatusCode.NotFound, response.StatusCode);
                Assert.AreEqual(NOT_FOUND_MESSAGE, (await ReadJson(response)).GetProperty("message").GetString());
            }
        }

        // ---------- cancel ----------

        [TestMethod]
        public async Task Cancel_GuestWithTheRightEmail_CancelsAndFreesTheSeat()
        {
            FakeDatabase database = OpenShowing();
            using (WebApplicationFactory<WebProgram> app = StartWebApp(database))
            using (HttpClient client = app.CreateClient())
            {
                string reference = await Book(client, new[] { "D4" }, true);

                HttpResponseMessage response = await Cancel(client, reference, GUEST_EMAIL);

                Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
                Assert.AreEqual(BookingStatus.Cancelled, database.FindBooking(reference)!.Status);
                HttpResponseMessage quote = await client.GetAsync("/api/bookings/quote?showing=10&seats=D4");
                Assert.AreEqual(HttpStatusCode.OK, quote.StatusCode, "the seat is free again after cancelling");
            }
        }

        [TestMethod]
        public async Task Cancel_GuestWithTheWrongEmail_CancelsNothing()
        {
            FakeDatabase database = OpenShowing();
            using (WebApplicationFactory<WebProgram> app = StartWebApp(database))
            using (HttpClient client = app.CreateClient())
            {
                string reference = await Book(client, new[] { "D5" }, true);

                HttpResponseMessage response = await Cancel(client, reference, "someone.else@example.com");

                Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
                Assert.AreEqual(NOT_FOUND_MESSAGE, (await ReadJson(response)).GetProperty("message").GetString());
                Assert.AreEqual(BookingStatus.Confirmed, database.FindBooking(reference)!.Status);
            }
        }

        [TestMethod]
        public async Task Cancel_MemberOwnBooking_CancelsIt()
        {
            FakeDatabase database = OpenShowing();
            using (WebApplicationFactory<WebProgram> app = StartWebApp(database))
            using (HttpClient client = app.CreateClient())
            {
                await SignUpMember(client, "aanya.cancel@example.com");
                string reference = await Book(client, new[] { "E1" }, false);

                // a member needs no email, the account says whose booking it is
                HttpResponseMessage response = await Cancel(client, reference, "");

                Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
                Assert.AreEqual(BookingStatus.Cancelled, database.FindBooking(reference)!.Status);
            }
        }

        [TestMethod]
        public async Task Cancel_Twice_SaysItIsAlreadyCancelled()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp(OpenShowing()))
            using (HttpClient client = app.CreateClient())
            {
                string reference = await Book(client, new[] { "E2" }, true);
                await Cancel(client, reference, GUEST_EMAIL);

                HttpResponseMessage response = await Cancel(client, reference, GUEST_EMAIL);

                Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
                Assert.AreEqual("this booking is already cancelled", (await ReadJson(response)).GetProperty("message").GetString());
            }
        }

        // ---------- settings: change password ----------

        [TestMethod]
        public async Task ChangePassword_RightCurrentPassword_NewOneSignsIn()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp(OpenShowing()))
            using (HttpClient client = app.CreateClient())
            {
                await SignUpMember(client, "aanya.pass@example.com");

                HttpResponseMessage response = await client.PostAsJsonAsync("/api/account/password",
                    new { currentPassword = GOOD_PASSWORD, newPassword = NEW_PASSWORD });
                Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);

                await client.PostAsync("/api/account/signout", null);
                HttpResponseMessage sign_in = await client.PostAsJsonAsync("/api/account/signin",
                    new { email = "aanya.pass@example.com", password = NEW_PASSWORD });
                Assert.AreEqual(HttpStatusCode.OK, sign_in.StatusCode, "the new password works");
            }
        }

        [TestMethod]
        public async Task ChangePassword_WrongCurrentPassword_IsRefused()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp(OpenShowing()))
            using (HttpClient client = app.CreateClient())
            {
                await SignUpMember(client, "aanya.wrong@example.com");

                HttpResponseMessage response = await client.PostAsJsonAsync("/api/account/password",
                    new { currentPassword = "not-my-password", newPassword = NEW_PASSWORD });

                Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
                Assert.AreEqual("your current password is wrong", (await ReadJson(response)).GetProperty("message").GetString());
            }
        }

        [TestMethod]
        public async Task ChangePassword_NotSignedIn_IsRefused()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp(OpenShowing()))
            using (HttpClient client = app.CreateClient())
            {
                HttpResponseMessage response = await client.PostAsJsonAsync("/api/account/password",
                    new { currentPassword = GOOD_PASSWORD, newPassword = NEW_PASSWORD });

                Assert.AreEqual(HttpStatusCode.Unauthorized, response.StatusCode);
            }
        }
    }
}
