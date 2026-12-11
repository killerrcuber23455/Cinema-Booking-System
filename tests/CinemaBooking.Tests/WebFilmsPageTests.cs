// tests for the films page of the website (card 450): the boxes to search, the grid, and the script that draws it (owner: divyesh)
using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WebProgram = global::Program;

namespace CinemaBooking.Tests
{
    [TestClass]
    public class WebFilmsPageTests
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
        public async Task FilmsPage_HasTheSearchBoxes()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            using (HttpClient client = app.CreateClient())
            {
                string page = await GetText(client, "/films.html");

                foreach (string box in new string[] { "film-search", "film-genre", "film-sort" })
                {
                    Assert.IsTrue(page.Contains("id=\"" + box + "\""), "the films page needs the box " + box);
                    Assert.IsTrue(page.Contains("for=\"" + box + "\""), "the box " + box + " needs a label");
                }
            }
        }

        [TestMethod]
        public async Task FilmsPage_HasTheGridAndAPlaceForTheAgeNote()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            using (HttpClient client = app.CreateClient())
            {
                string page = await GetText(client, "/films.html");

                Assert.IsTrue(page.Contains("id=\"film-grid\""), "the films are drawn in the grid");
                Assert.IsTrue(page.Contains("id=\"age-note\""), "the page tells a visitor with no date of birth what to do");
                Assert.IsTrue(page.Contains("aria-live"), "a screen reader hears when the list changes");
            }
        }

        [TestMethod]
        public async Task FilmsPage_LoadsItsScripts()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            using (HttpClient client = app.CreateClient())
            {
                string page = await GetText(client, "/films.html");

                Assert.IsTrue(page.Contains("/js/site.js"), "the shared header comes from site.js");
                Assert.IsTrue(page.Contains("/js/films.js"), "the films page has its own script");
            }
        }

        [TestMethod]
        public async Task FilmsScript_AsksTheControllerWhoMayBookWhat()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            using (HttpClient client = app.CreateClient())
            {
                string script = await GetText(client, "/js/films.js");

                Assert.IsTrue(script.Contains("/api/films/viewer"), "the lock comes from the controller, not from javascript");
                Assert.IsTrue(script.Contains("guest_date_of_birth"), "a guest's date of birth from the landing page is sent along");
                Assert.IsTrue(script.Contains("lockMessage"), "a locked film shows the controller's message");
            }
        }

        [TestMethod]
        public async Task FilmsScript_WritesTextNeverHtml()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            using (HttpClient client = app.CreateClient())
            {
                string script = await GetText(client, "/js/films.js");

                Assert.IsTrue(script.Contains("textContent"), "film titles are written as text");
                Assert.IsFalse(script.Contains("innerHTML"), "films.js must not use innerHTML");
            }
        }

        [TestMethod]
        public async Task FilmsStyle_GreysOutALockedFilm()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            using (HttpClient client = app.CreateClient())
            {
                string css = await GetText(client, "/css/films.css");

                Assert.IsTrue(css.Contains(".film-card.locked"), "a film the visitor may not book is greyed out");
                Assert.IsTrue(css.Contains("prefers-reduced-motion"), "the page respects people who turn motion off");
            }
        }
    }
}
