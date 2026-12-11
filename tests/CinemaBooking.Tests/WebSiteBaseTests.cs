// tests for the shared base of the website (card 449): one style file, one script, the fonts kept on our own server (owner: divyesh)
using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WebProgram = global::Program;

namespace CinemaBooking.Tests
{
    [TestClass]
    public class WebSiteBaseTests
    {
        // the same dead database as WebApiTests: the pages are plain files, they must load without sql server
        private const string DEAD_DATABASE =
            "Server=127.0.0.1,1;Database=CinemaBookingNoDb;User Id=none;Password=none;Connect Timeout=1;TrustServerCertificate=True;";

        // every font file the style file uses
        private static readonly string[] FONT_FILES = new string[]
        {
            "/fonts/inter-400.woff2",
            "/fonts/inter-500.woff2",
            "/fonts/inter-600.woff2",
            "/fonts/inter-700.woff2",
            "/fonts/big-shoulders-700.woff2",
            "/fonts/big-shoulders-800.woff2"
        };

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

        // gets a page or file and checks it answered 200, then gives back its text
        private static async Task<string> GetText(HttpClient client, string path)
        {
            HttpResponseMessage response = await client.GetAsync(path);
            Assert.AreEqual(HttpStatusCode.OK, response.StatusCode, path + " should answer 200");
            return await response.Content.ReadAsStringAsync();
        }

        [TestMethod]
        public async Task HomePageUsesTheSharedStyleAndScript()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            using (HttpClient client = app.CreateClient())
            {
                string page = await GetText(client, "/");

                Assert.IsTrue(page.Contains("/css/site.css"), "the home page should link the shared style file");
                Assert.IsTrue(page.Contains("/js/site.js"), "the home page should load the shared script");
                Assert.IsTrue(page.Contains("lang=\"en\""), "the page should say its language for screen readers");
            }
        }

        [TestMethod]
        public async Task StyleFileHasTheCinemaColours()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            using (HttpClient client = app.CreateClient())
            {
                string css = await GetText(client, "/css/site.css");

                // the colours of the approved design: night background, wine red for booking, purple for membership
                Assert.IsTrue(css.Contains("--night: #0B0818"), "night background colour missing");
                Assert.IsTrue(css.Contains("--marquee: #9E1B32"), "wine red action colour missing");
                Assert.IsTrue(css.Contains("--velvet: #8E72D8"), "purple membership colour missing");
                Assert.IsTrue(css.Contains("--ink: #F4F1F6"), "text colour missing");
            }
        }

        [TestMethod]
        public async Task StyleFileStopsAnimationsWhenReducedMotionIsAsked()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            using (HttpClient client = app.CreateClient())
            {
                string css = await GetText(client, "/css/site.css");

                Assert.IsTrue(css.Contains("prefers-reduced-motion: reduce"), "the neon and other animations must stop for people who ask for less motion");
            }
        }

        [TestMethod]
        public async Task FontsComeFromOurOwnServer()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            using (HttpClient client = app.CreateClient())
            {
                string css = await GetText(client, "/css/site.css");

                Assert.IsFalse(css.Contains("fonts.googleapis.com"), "fonts must not be loaded from google, the demo may run without internet");

                foreach (string font in FONT_FILES)
                {
                    Assert.IsTrue(css.Contains(font), "the style file should use " + font);

                    HttpResponseMessage response = await client.GetAsync(font);
                    Assert.AreEqual(HttpStatusCode.OK, response.StatusCode, font + " should be served");
                    Assert.AreEqual("font/woff2", response.Content.Headers.ContentType?.MediaType, font + " should be sent as a font");
                }
            }
        }

        [TestMethod]
        public async Task StyleFileHasTheAvatarNeonRing()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            using (HttpClient client = app.CreateClient())
            {
                string css = await GetText(client, "/css/site.css");

                Assert.IsTrue(css.Contains(".avatar-ring"), "every avatar has the slow neon ring from the design");
            }
        }

        [TestMethod]
        public async Task SharedScriptDrawsTheHeader()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            using (HttpClient client = app.CreateClient())
            {
                string script = await GetText(client, "/js/site.js");

                Assert.IsTrue(script.Contains("function drawHeader"), "the shared script should draw the top bar for every page");
            }
        }
    }
}
