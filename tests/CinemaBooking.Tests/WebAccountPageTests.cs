// fixes to the my bookings and account pages after the first look in the browser (card 452) (owner: divyesh)
// the account page shows the member's points and tier, cancelling asks inside the page,
// and a member does not get the guest parts of the pages
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using CinemaBooking.Data;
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
    public class WebAccountPageTests
    {
        private const string DEAD_DATABASE =
            "Server=127.0.0.1,1;Database=CinemaBookingNoDb;User Id=none;Password=none;Connect Timeout=1;TrustServerCertificate=True;";

        private const string GOOD_PASSWORD = "popcorn2026";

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
                    services.AddSingleton<IDatabase>(new FakeDatabase());
                    services.AddSingleton<IUserRepository>(new FakeUserRepository());
                });
            });
        }

        private static async Task<string> GetText(HttpClient client, string path)
        {
            HttpResponseMessage response = await client.GetAsync(path);
            Assert.AreEqual(HttpStatusCode.OK, response.StatusCode, path + " should answer 200");
            return await response.Content.ReadAsStringAsync();
        }

        private static async Task<JsonElement> ReadJson(HttpResponseMessage response)
        {
            string body = await response.Content.ReadAsStringAsync();
            using (JsonDocument document = JsonDocument.Parse(body))
            {
                return document.RootElement.Clone();
            }
        }

        // ---------- what /me sends for the points card ----------

        [TestMethod]
        public async Task Me_SignedInMember_SendsTheirTierAndEmail()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            using (HttpClient client = app.CreateClient())
            {
                object form = new
                {
                    name = "Aanya Ramdin",
                    email = "aanya.tier@example.com",
                    phone = "+230 5712 3456",
                    password = GOOD_PASSWORD,
                    confirmPassword = GOOD_PASSWORD,
                    dateOfBirth = DateTime.Today.AddYears(-30).ToString("yyyy-MM-dd")
                };
                HttpResponseMessage sign_up = await client.PostAsJsonAsync("/api/account/signup", form);
                Assert.AreEqual(HttpStatusCode.OK, sign_up.StatusCode, "the member should be signed up for this test");

                JsonElement me = await ReadJson(await client.GetAsync("/api/account/me"));

                Assert.AreEqual("Standard", me.GetProperty("tier").GetString(), "a new member starts on the Standard tier");
                Assert.AreEqual("aanya.tier@example.com", me.GetProperty("email").GetString());
                Assert.AreEqual(0, me.GetProperty("points").GetInt32());
            }
        }

        // ---------- my bookings page ----------

        [TestMethod]
        public async Task BookingsScript_AsksInsideThePageBeforeCancelling()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            using (HttpClient client = app.CreateClient())
            {
                string script = await GetText(client, "/js/bookings.js");

                Assert.IsFalse(script.Contains("window.confirm"), "the browser's own box cannot be styled, the page asks itself");
                Assert.IsTrue(script.Contains("Yes, cancel") && script.Contains("Keep booking"), "the two choices of the in-page question");
            }
        }

        [TestMethod]
        public async Task BookingsScript_SaysTheSeatsAreReleasedOnACancelledBooking()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            using (HttpClient client = app.CreateClient())
            {
                string script = await GetText(client, "/js/bookings.js");

                Assert.IsTrue(script.Contains("Seats released"), "a cancelled booking has no seats left, so the row says so");
            }
        }

        [TestMethod]
        public async Task BookingsPage_FindBoxCanBeHiddenForAMember()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            using (HttpClient client = app.CreateClient())
            {
                string page = await GetText(client, "/bookings.html");
                string script = await GetText(client, "/js/bookings.js");

                Assert.IsTrue(page.Contains("id=\"find-box\""), "the find box has an id");
                Assert.IsTrue(script.Contains("\"find-box\""), "the script hides it for a signed in member");
            }
        }

        // ---------- account page ----------

        [TestMethod]
        public async Task AccountPage_HasThePointsCardAndTheDetails()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            using (HttpClient client = app.CreateClient())
            {
                string page = await GetText(client, "/account.html");

                string[] parts = { "id=\"points-card\"", "id=\"account-points\"", "id=\"account-tier\"",
                                   "id=\"account-name\"", "id=\"account-email\"", "id=\"password-form\"", "id=\"sign-out\"" };
                foreach (string part in parts)
                {
                    Assert.IsTrue(page.Contains(part), "the account page needs " + part);
                }
            }
        }

        [TestMethod]
        public async Task AccountScript_ShowsTheTierFromTheController()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            using (HttpClient client = app.CreateClient())
            {
                string script = await GetText(client, "/js/account.js");

                Assert.IsTrue(script.Contains(".tier"), "the tier comes from /api/account/me, the page does not work it out");
                Assert.IsTrue(script.Contains("points-card"), "the points card is shown or hidden by the script");
            }
        }
    }
}
