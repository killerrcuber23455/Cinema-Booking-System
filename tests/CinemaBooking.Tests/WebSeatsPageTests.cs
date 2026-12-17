// tests for the seat map page itself (card 451): the screen, the grid, the running total and the script that draws them (owner: divyesh)
using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WebProgram = global::Program;

namespace CinemaBooking.Tests
{
    [TestClass]
    public class WebSeatsPageTests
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
        public async Task SeatsPage_HasThePlacesTheScriptFills()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            using (HttpClient client = app.CreateClient())
            {
                string page = await GetText(client, "/seats.html");

                foreach (string id in new string[] { "showing-title", "seat-grid", "seat-total", "seat-chosen", "seat-lock", "seat-continue" })
                {
                    Assert.IsTrue(page.Contains("id=\"" + id + "\""), "the seats page needs the place " + id);
                }
            }
        }

        [TestMethod]
        public async Task SeatsPage_ShowsWhereTheScreenIs()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            using (HttpClient client = app.CreateClient())
            {
                string page = await GetText(client, "/seats.html");

                Assert.IsTrue(page.Contains("class=\"screen-edge\""), "people choose seats by how far they are from the screen");
                Assert.IsTrue(page.Contains("back-button"), "the same back button as the other pages");
            }
        }

        [TestMethod]
        public async Task SeatsPage_ExplainsTheSeatColours()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            using (HttpClient client = app.CreateClient())
            {
                string page = await GetText(client, "/seats.html");

                foreach (string word in new string[] { "Free", "Taken", "Yours" })
                {
                    Assert.IsTrue(page.Contains(word), "the key under the map explains " + word);
                }
            }
        }

        [TestMethod]
        public async Task SeatsScript_AsksTheControllerForTheSeats()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            using (HttpClient client = app.CreateClient())
            {
                string script = await GetText(client, "/js/seats.js");

                Assert.IsTrue(script.Contains("/api/showings/"), "the seat map comes from the controller");
                Assert.IsTrue(script.Contains("guest_date_of_birth"), "a guest's date of birth is sent along");
                Assert.IsTrue(script.Contains("aria-pressed"), "a screen reader hears whether a seat is chosen");
            }
        }

        [TestMethod]
        public async Task SeatsScript_WritesTextNeverHtml()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            using (HttpClient client = app.CreateClient())
            {
                string script = await GetText(client, "/js/seats.js");

                Assert.IsTrue(script.Contains("textContent"));
                Assert.IsFalse(script.Contains("innerHTML"), "seats.js must not use innerHTML");
            }
        }

        [TestMethod]
        public async Task SeatsScript_KeepsTheChoiceForTheNextStep()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            using (HttpClient client = app.CreateClient())
            {
                string script = await GetText(client, "/js/seats.js");

                Assert.IsTrue(script.Contains("sessionStorage"), "the seats chosen are kept in this tab for the details step");
                Assert.IsTrue(script.Contains("/details.html"), "continue goes to the details step");
            }
        }
    }
}
