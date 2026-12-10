// tests for the film page itself (card 450): the places the script fills, the trailer frame and the back button (owner: divyesh)
using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WebProgram = global::Program;

namespace CinemaBooking.Tests
{
    [TestClass]
    public class WebFilmPageTests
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
        public async Task FilmPage_HasThePlacesTheScriptFills()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            using (HttpClient client = app.CreateClient())
            {
                string page = await GetText(client, "/film.html");

                foreach (string id in new string[] { "film-title", "film-facts", "film-description", "film-trailer", "film-showings", "film-lock" })
                {
                    Assert.IsTrue(page.Contains("id=\"" + id + "\""), "the film page needs the place " + id);
                }
            }
        }

        [TestMethod]
        public async Task FilmPage_HasABackButtonToTheList()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            using (HttpClient client = app.CreateClient())
            {
                string page = await GetText(client, "/film.html");

                Assert.IsTrue(page.Contains("back-button"), "the same back button as the other pages");
                Assert.IsTrue(page.Contains("href=\"/films.html\""), "back goes to the films list");
            }
        }

        [TestMethod]
        public async Task FilmPage_LoadsItsScripts()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            using (HttpClient client = app.CreateClient())
            {
                string page = await GetText(client, "/film.html");

                Assert.IsTrue(page.Contains("/js/site.js"));
                Assert.IsTrue(page.Contains("/js/film.js"));
            }
        }

        [TestMethod]
        public async Task FilmScript_AsksTheControllerForTheFilm()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            using (HttpClient client = app.CreateClient())
            {
                string script = await GetText(client, "/js/film.js");

                Assert.IsTrue(script.Contains("/viewer"), "the film and its lock come from the controller");
                Assert.IsTrue(script.Contains("guest_date_of_birth"), "a guest's date of birth is sent along");
                Assert.IsTrue(script.Contains("trailerEmbed"), "the trailer address comes from the controller, never from the page");
                Assert.IsTrue(script.Contains("/seats.html?showing="), "each showing leads to its seat map");
            }
        }

        [TestMethod]
        public async Task FilmScript_WritesTextNeverHtml()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            using (HttpClient client = app.CreateClient())
            {
                string script = await GetText(client, "/js/film.js");

                Assert.IsTrue(script.Contains("textContent"));
                Assert.IsFalse(script.Contains("innerHTML"), "film.js must not use innerHTML");
            }
        }

        [TestMethod]
        public async Task TrailerFrame_IsOnlyAllowedTheRightsItNeeds()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            using (HttpClient client = app.CreateClient())
            {
                string script = await GetText(client, "/js/film.js");

                Assert.IsTrue(script.Contains("youtube-nocookie.com/embed/"), "the frame only plays addresses that start with the embed address");
                Assert.IsTrue(script.Contains("referrerpolicy"), "the frame does not tell youtube which page it is on");
            }
        }
    }
}
