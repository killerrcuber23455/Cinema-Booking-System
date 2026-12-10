// tests for the landing page of the website (card 449): the three side panels, every box the rules need, and the script that sends them (owner: divyesh)
using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WebProgram = global::Program;

namespace CinemaBooking.Tests
{
    [TestClass]
    public class WebLandingTests
    {
        private const string DEAD_DATABASE =
            "Server=127.0.0.1,1;Database=CinemaBookingNoDb;User Id=none;Password=none;Connect Timeout=1;TrustServerCertificate=True;";

        // the boxes of each panel, in page order. sign up has the same five boxes as SignUpInput plus the date of birth
        private static readonly string[] SIGN_IN_BOXES = { "signin-email", "signin-password" };
        private static readonly string[] SIGN_UP_BOXES = { "signup-name", "signup-email", "signup-phone", "signup-password", "signup-confirm", "signup-dob" };
        private static readonly string[] GUEST_BOXES = { "guest-dob" };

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

        // each box needs an input with its id, a label tied to it, and a place under it for its message
        private static void CheckBoxes(string page, string[] boxes)
        {
            foreach (string box in boxes)
            {
                Assert.IsTrue(page.Contains("id=\"" + box + "\""), "the page needs the box " + box);
                Assert.IsTrue(page.Contains("for=\"" + box + "\""), "the box " + box + " needs a label so screen readers can say what it is");
                Assert.IsTrue(page.Contains("id=\"" + box + "-message\""), "the box " + box + " needs a place for its message");
            }
        }

        [TestMethod]
        public async Task LandingPage_HasTheSignInBoxes()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            using (HttpClient client = app.CreateClient())
            {
                CheckBoxes(await GetText(client, "/"), SIGN_IN_BOXES);
            }
        }

        [TestMethod]
        public async Task LandingPage_HasEveryCreateAccountBox()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            using (HttpClient client = app.CreateClient())
            {
                CheckBoxes(await GetText(client, "/"), SIGN_UP_BOXES);
            }
        }

        [TestMethod]
        public async Task LandingPage_AsksAGuestForTheirDateOfBirth()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            using (HttpClient client = app.CreateClient())
            {
                string page = await GetText(client, "/");

                CheckBoxes(page, GUEST_BOXES);
                Assert.IsTrue(page.Contains("Continue as guest"), "visitors can book without an account");
            }
        }

        [TestMethod]
        public async Task LandingPage_LoadsItsOwnScript()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            using (HttpClient client = app.CreateClient())
            {
                string page = await GetText(client, "/");

                Assert.IsTrue(page.Contains("/js/landing.js"), "the landing page should load landing.js");
                Assert.IsTrue(page.Contains("/js/site.js"), "the landing page should still load the shared script");
            }
        }

        [TestMethod]
        public async Task LandingScript_SendsTheFormsToTheAccountController()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            using (HttpClient client = app.CreateClient())
            {
                string script = await GetText(client, "/js/landing.js");

                Assert.IsTrue(script.Contains("/api/account/signin"), "sign in goes to the account controller");
                Assert.IsTrue(script.Contains("/api/account/signup"), "create account goes to the account controller");
                Assert.IsTrue(script.Contains("/api/films"), "the film strips show the real films");
            }
        }

        [TestMethod]
        public async Task LandingScript_ShowsEachMessageUnderItsBox()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            using (HttpClient client = app.CreateClient())
            {
                string script = await GetText(client, "/js/landing.js");

                Assert.IsTrue(script.Contains("function showBoxMessages"), "the messages from the controller go under their boxes");
                Assert.IsTrue(script.Contains("textContent"), "messages are written as text, never as html");
                Assert.IsFalse(script.Contains("innerHTML"), "landing.js must not use innerHTML");
            }
        }

        [TestMethod]
        public async Task SignInButtonInTheTopBar_HasWhiteText()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            using (HttpClient client = app.CreateClient())
            {
                string css = await GetText(client, "/css/site.css");

                Assert.IsTrue(css.Contains(".top-nav a.button"), "a button in the top bar keeps its own white text, not the grey link colour");
            }
        }
    }
}
