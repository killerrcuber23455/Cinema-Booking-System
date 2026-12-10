// tests for the my bookings and account pages of the website (card 452) (owner: divyesh)
// the pages are plain files, so these check that each page has the parts it needs and asks the controller for everything
using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WebProgram = global::Program;

namespace CinemaBooking.Tests
{
    [TestClass]
    public class WebMyBookingsPagesTests
    {
        private const string DEAD_DATABASE =
            "Server=127.0.0.1,1;Database=CinemaBookingNoDb;User Id=none;Password=none;Connect Timeout=1;TrustServerCertificate=True;";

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
            });
        }

        private static async Task<string> GetText(HttpClient client, string path)
        {
            HttpResponseMessage response = await client.GetAsync(path);
            Assert.AreEqual(HttpStatusCode.OK, response.StatusCode, path + " should answer 200");
            return await response.Content.ReadAsStringAsync();
        }

        [TestMethod]
        public async Task BookingsPage_HasTheListAndTheFindForm()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            using (HttpClient client = app.CreateClient())
            {
                string page = await GetText(client, "/bookings.html");

                string[] parts = { "id=\"my-bookings\"", "id=\"find-form\"", "id=\"find-reference\"", "id=\"find-email\"",
                                   "id=\"bookings-message\"", "role=\"alert\"" };
                foreach (string part in parts)
                {
                    Assert.IsTrue(page.Contains(part), "the bookings page needs " + part);
                }
                Assert.IsTrue(page.Contains("autocomplete=\"email\""), "the browser can fill the email");
                Assert.IsTrue(page.Contains("/css/site.css") && page.Contains("/js/site.js"), "the shared style and script");
            }
        }

        [TestMethod]
        public async Task BookingsScript_AsksTheControllerForEverything()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            using (HttpClient client = app.CreateClient())
            {
                string script = await GetText(client, "/js/bookings.js");

                Assert.IsTrue(script.Contains("/api/bookings/mine"), "the member's list comes from the controller");
                Assert.IsTrue(script.Contains("/api/bookings/find"), "finding a booking goes through the controller");
                Assert.IsTrue(script.Contains("/cancel"), "cancelling goes through the controller");
                Assert.IsTrue(script.Contains("canCancel"), "the cancel button follows what the controller says");
                Assert.IsFalse(script.Contains("innerHTML"), "booking text is never put into innerHTML");
            }
        }

        [TestMethod]
        public async Task AccountPage_HasThePasswordFormAndSignOut()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            using (HttpClient client = app.CreateClient())
            {
                string page = await GetText(client, "/account.html");

                string[] parts = { "id=\"password-form\"", "id=\"current-password\"", "id=\"new-password\"",
                                   "id=\"account-message\"", "id=\"sign-out\"", "role=\"alert\"" };
                foreach (string part in parts)
                {
                    Assert.IsTrue(page.Contains(part), "the account page needs " + part);
                }
                Assert.IsTrue(page.Contains("autocomplete=\"current-password\"") && page.Contains("autocomplete=\"new-password\""),
                    "password managers know which box is which");
            }
        }

        [TestMethod]
        public async Task AccountScript_ChangesThePasswordAndSignsOutThroughTheController()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            using (HttpClient client = app.CreateClient())
            {
                string script = await GetText(client, "/js/account.js");

                Assert.IsTrue(script.Contains("/api/account/password"), "the password is changed by the controller");
                Assert.IsTrue(script.Contains("/api/account/signout"), "signing out goes through the controller");
            }
        }

        [TestMethod]
        public async Task TicketPage_LinksToFindingTheBooking()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            using (HttpClient client = app.CreateClient())
            {
                string page = await GetText(client, "/ticket.html");

                Assert.IsTrue(page.Contains("/bookings.html"), "after booking, the ticket page shows where to manage it");
            }
        }
    }
}
