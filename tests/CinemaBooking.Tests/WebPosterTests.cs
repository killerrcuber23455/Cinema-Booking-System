// tests for the real posters, the logo with the neon lights and the breathing seat frame on the website (card 456, owner: divyesh)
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
    public class WebPosterTests
    {
        private const string DEAD_DATABASE =
            "Server=127.0.0.1,1;Database=CinemaBookingNoDb;User Id=none;Password=none;Connect Timeout=1;TrustServerCertificate=True;";

        // showing 10 is film 1 (all ages, poster paper.jpg) tomorrow
        private static FakeDatabase OneShowing()
        {
            FakeDatabase database = new FakeDatabase();
            database.SaveFilm(new Film(1, "Paper Moon", "Drama", 2024, 100, 0, "a quiet drama", "paper.jpg"));
            database.SaveShowing(new Showing(10, 1, 1, DateTime.Today.AddDays(1).AddHours(20), 250m, new SeatGrid(8, 12)));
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
                    services.AddSingleton<IDatabase>(OneShowing());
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

        // ---------- the poster file in the api answers ----------

        [TestMethod]
        public async Task SeatMap_SaysThePosterFileOfTheFilm()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            using (HttpClient client = app.CreateClient())
            {
                string body = await GetText(client, "/api/showings/10/seats");
                using (JsonDocument document = JsonDocument.Parse(body))
                {
                    Assert.AreEqual("paper.jpg", document.RootElement.GetProperty("posterFile").GetString());
                }
            }
        }

        [TestMethod]
        public async Task Ticket_SaysThePosterFileOfTheFilm()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            using (HttpClient client = app.CreateClient())
            {
                object booking = new
                {
                    showingId = 10,
                    seats = new string[] { "A1" },
                    guestName = "Leela Doorgakant",
                    guestEmail = "leela@example.com",
                    guestPhone = "+230 5765 4321",
                    birth = DateTime.Today.AddYears(-30).AddDays(-1).ToString("yyyy-MM-dd")
                };
                HttpResponseMessage response = await client.PostAsJsonAsync("/api/bookings", booking);
                Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);

                using (JsonDocument document = JsonDocument.Parse(await response.Content.ReadAsStringAsync()))
                {
                    Assert.AreEqual("paper.jpg", document.RootElement.GetProperty("posterFile").GetString());
                }
            }
        }

        // ---------- the page scripts ----------

        [TestMethod]
        public async Task SiteScript_HasThePosterHelperThatOnlyTakesPlainFileNames()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            {
                string script = await GetText(app.CreateClient(), "/js/site.js");
                StringAssert.Contains(script, "function posterBackground(poster_file, art)");
                StringAssert.Contains(script, "/posters/");
                StringAssert.Contains(script, "encodeURIComponent(poster_file)");
                Assert.IsFalse(script.Contains("innerHTML"), "the helper builds a css value, never html");
            }
        }

        [TestMethod]
        public async Task PageScripts_PaintThePosterOverTheGradient()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            {
                HttpClient client = app.CreateClient();
                StringAssert.Contains(await GetText(client, "/js/films.js"), "posterBackground(film.posterFile");
                StringAssert.Contains(await GetText(client, "/js/film.js"), "posterBackground(film.posterFile");
                StringAssert.Contains(await GetText(client, "/js/seats.js"), "posterBackground(map.posterFile");
                StringAssert.Contains(await GetText(client, "/js/ticket.js"), "posterBackground(ticket.posterFile");
                StringAssert.Contains(await GetText(client, "/js/landing.js"), "posterBackground(film.posterFile");
            }
        }

        // ---------- the logo with the neon lights ----------

        [TestMethod]
        public async Task SiteScript_DrawsTheLogoWithTheNeonLightsInTheTopBar()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            {
                string script = await GetText(app.CreateClient(), "/js/site.js");
                StringAssert.Contains(script, "function makeLogo()");
                StringAssert.Contains(script, "header.appendChild(makeLogo())");
                StringAssert.Contains(script, "logo-run red");
                StringAssert.Contains(script, "logo-run purple");
                StringAssert.Contains(script, "createElementNS");
            }
        }

        [TestMethod]
        public async Task SiteStyles_HoldTheLogoLightsForEveryPage_AndAdminDoesNotRepeatThem()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            {
                HttpClient client = app.CreateClient();
                string site = await GetText(client, "/css/site.css");
                StringAssert.Contains(site, "@keyframes logo-run");
                StringAssert.Contains(site, ".logo-run.red");
                StringAssert.Contains(site, ".logo-run.purple");

                string admin = await GetText(client, "/css/admin.css");
                Assert.IsFalse(admin.Contains("@keyframes logo-run"), "the logo rules live in site.css now");
                StringAssert.Contains(admin, ".desk-logo");
            }
        }

        [TestMethod]
        public async Task LandingPage_KeepsItsOwnPlainLogo()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            {
                string page = await GetText(app.CreateClient(), "/index.html");
                StringAssert.Contains(page, "<a class=\"logo\" href=\"/\">Île Cinema</a>");
                Assert.IsFalse(page.Contains("logo-snake"));
            }
        }

        // ---------- the seat map ----------

        [TestMethod]
        public async Task SeatPage_HasNoRowLights_AndTheHallFloorBreathes()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            {
                HttpClient client = app.CreateClient();
                string page = await GetText(client, "/seats.html");
                Assert.IsFalse(page.Contains("row-lights"));

                string script = await GetText(client, "/js/seats.js");
                Assert.IsFalse(script.Contains("drawRowLights"));
                Assert.IsFalse(script.Contains("row-lights"));

                string styles = await GetText(client, "/css/seats.css");
                Assert.IsFalse(styles.Contains("row-light"));
                StringAssert.Contains(styles, ".hall-floor::before");
                StringAssert.Contains(styles, "@keyframes hall-breathe");
                StringAssert.Contains(styles, "prefers-reduced-motion");
            }
        }
    }
}
