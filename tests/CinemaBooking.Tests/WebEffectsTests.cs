// the shared moving parts of the website: buttons, loaders, empty states, the phone menu and the ticket printer (card 453) (owner: divyesh)
// they are only looks, so these tests check that every page loads them, that the parts are there,
// that the free examples they are adapted from are credited, and that less motion turns them off
using System.Net;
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
    public class WebEffectsTests
    {
        private const string DEAD_DATABASE =
            "Server=127.0.0.1,1;Database=CinemaBookingNoDb;User Id=none;Password=none;Connect Timeout=1;TrustServerCertificate=True;";

        private static readonly string[] PAGES =
        {
            "/index.html", "/films.html", "/film.html", "/seats.html", "/details.html",
            "/ticket.html", "/bookings.html", "/account.html", "/admin.html"
        };

        private static WebApplicationFactory<WebProgram> StartWebApp()
        {
            return new WebApplicationFactory<WebProgram>().WithWebHostBuilder(builder =>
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

        [TestMethod]
        public async Task EveryPage_LoadsTheSharedEffects()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            {
                HttpClient client = app.CreateClient();
                foreach (string page in PAGES)
                {
                    StringAssert.Contains(await GetText(client, page), "/css/effects.css", page + " should load the effects");
                }
            }
        }

        [TestMethod]
        public async Task Effects_CreditTheExamplesAndStopForLessMotion()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            {
                string css = await GetText(app.CreateClient(), "/css/effects.css");
                StringAssert.Contains(css, "Uiverse.io");
                StringAssert.Contains(css, "prefers-reduced-motion");
                StringAssert.Contains(css, ".orbit-loader");
                StringAssert.Contains(css, ".empty-moon");
                StringAssert.Contains(css, ".glow-field");
                StringAssert.Contains(css, ".button.hero");
            }
        }

        [TestMethod]
        public async Task SiteScript_HasTheLoaderMoonAndPhoneMenu()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            {
                string script = await GetText(app.CreateClient(), "/js/site.js");
                StringAssert.Contains(script, "function makeLoader");
                StringAssert.Contains(script, "function makeEmptyMoon");
                StringAssert.Contains(script, "function makeMenuToggle");
                Assert.IsFalse(script.Contains("innerHTML"), "text must go in with textContent");
            }
        }

        [TestMethod]
        public async Task TicketPage_PrintsTheTicket()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            {
                string page = await GetText(app.CreateClient(), "/ticket.html");
                StringAssert.Contains(page, "class=\"printer\"");
                StringAssert.Contains(page, "class=\"printer-feed\"");
            }
        }

        [TestMethod]
        public async Task AdminScript_TurnsStaffAndTiersIntoFlipCards()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            {
                string script = await GetText(app.CreateClient(), "/js/admin.js");
                StringAssert.Contains(script, "function makeFlipCard");
                StringAssert.Contains(script, "staff-flip");
                StringAssert.Contains(script, "tier-flip");
                Assert.IsFalse(script.Contains("innerHTML"), "text must go in with textContent");
            }
        }
    }
}
