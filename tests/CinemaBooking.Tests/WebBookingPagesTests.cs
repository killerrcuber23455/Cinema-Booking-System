// tests for the details and ticket pages of the website (card 451) (owner: divyesh)
// the pages are plain files, so these check that each page has the parts the design needs and asks the controller for every number
using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WebProgram = global::Program;

namespace CinemaBooking.Tests
{
    [TestClass]
    public class WebBookingPagesTests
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
        public async Task DetailsPage_HasTheGuestBoxesAndTheSummary()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            using (HttpClient client = app.CreateClient())
            {
                string page = await GetText(client, "/details.html");

                string[] parts = { "id=\"booking-as\"", "id=\"guest-name\"", "id=\"guest-email\"", "id=\"guest-phone\"", "id=\"guest-birth\"",
                                   "id=\"summary-seats\"", "id=\"summary-total\"", "id=\"confirm-booking\"", "id=\"details-error\"" };
                foreach (string part in parts)
                {
                    Assert.IsTrue(page.Contains(part), "the details page needs " + part);
                }
                Assert.IsTrue(page.Contains("back-button"), "the details page has the back button to the seats");
                Assert.IsTrue(page.Contains("/css/site.css") && page.Contains("/js/site.js"), "the shared style and script");
            }
        }

        [TestMethod]
        public async Task DetailsPage_ErrorsAreReadOutToScreenReaders()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            using (HttpClient client = app.CreateClient())
            {
                string page = await GetText(client, "/details.html");

                Assert.IsTrue(page.Contains("role=\"alert\""), "a refused booking must be announced");
                Assert.IsTrue(page.Contains("autocomplete=\"email\"") && page.Contains("autocomplete=\"tel\""), "the browser can fill the guest boxes");
            }
        }

        [TestMethod]
        public async Task DetailsScript_GivesTheUsePointsListOurOwnStyle()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            using (HttpClient client = app.CreateClient())
            {
                string script = await GetText(client, "/js/details.js");

                // the plain windows list does not fit the page, enhanceAllSelects (site.js) swaps it for our own list
                Assert.IsTrue(script.Contains("enhanceAllSelects()"), "the details page must style its drop down lists");
            }
        }

        [TestMethod]
        public async Task DetailsScript_AsksTheControllerForThePriceAndTheBooking()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            using (HttpClient client = app.CreateClient())
            {
                string script = await GetText(client, "/js/details.js");

                Assert.IsTrue(script.Contains("/api/bookings/quote"), "the total comes from the controller, not from javascript");
                Assert.IsTrue(script.Contains("\"/api/bookings\""), "the booking is sent to the controller");
                Assert.IsTrue(script.Contains("booking_draft"), "the seats come from the seat page");
                Assert.IsTrue(script.Contains("guest_date_of_birth"), "a guest's date of birth is sent for the age lock");
                Assert.IsTrue(script.Contains("/ticket.html"), "a good booking goes to the ticket");
            }
        }

        [TestMethod]
        public async Task DetailsScript_NeverWritesHtmlFromData()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            using (HttpClient client = app.CreateClient())
            {
                string script = await GetText(client, "/js/details.js");

                Assert.IsFalse(script.Contains("innerHTML"), "names typed by people must never be run as html");
                Assert.IsTrue(script.Contains("textContent"));
            }
        }

        [TestMethod]
        public async Task DetailsScript_DoesNotOfferPointsToPay()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            using (HttpClient client = app.CreateClient())
            {
                string page = await GetText(client, "/details.html");

                // paying with points is card 330, BookingService refuses it until then, so the page must not offer it
                Assert.IsFalse(page.Contains("use-points"), "only real features are shown (card 445)");
            }
        }

        [TestMethod]
        public async Task TicketPage_ShowsTheReferenceFilmSeatsAndTotal()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            using (HttpClient client = app.CreateClient())
            {
                string page = await GetText(client, "/ticket.html");

                string[] parts = { "id=\"ticket-reference\"", "id=\"ticket-film\"", "id=\"ticket-when\"", "id=\"ticket-seats\"", "id=\"ticket-total\"", "id=\"ticket-points\"" };
                foreach (string part in parts)
                {
                    Assert.IsTrue(page.Contains(part), "the ticket needs " + part);
                }
            }
        }

        [TestMethod]
        public async Task TicketPage_DoesNotPromiseAnEmail()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            using (HttpClient client = app.CreateClient())
            {
                string page = await GetText(client, "/ticket.html");
                string script = await GetText(client, "/js/ticket.js");

                // the system sends no email, so the page must not say it did
                Assert.IsFalse((page + script).ToLowerInvariant().Contains("sent the details"), "only real features are shown (card 445)");
            }
        }

        [TestMethod]
        public async Task TicketScript_ReadsTheBookingFromThisTabAndWritesSafely()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            using (HttpClient client = app.CreateClient())
            {
                string script = await GetText(client, "/js/ticket.js");

                Assert.IsTrue(script.Contains("last_ticket"), "the ticket is the answer the controller gave to the booking");
                Assert.IsFalse(script.Contains("innerHTML"));
                Assert.IsTrue(script.Contains("textContent"));
            }
        }
    }
}
