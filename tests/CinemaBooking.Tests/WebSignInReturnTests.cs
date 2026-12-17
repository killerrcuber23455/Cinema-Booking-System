// signing in from the details step brings the member back to the same booking (card 451) (owner: divyesh)
// only pages on our own list can be returned to, so a link from another site cannot pick where people land
using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WebProgram = global::Program;

namespace CinemaBooking.Tests
{
    [TestClass]
    public class WebSignInReturnTests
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
        public async Task SignIn_CanReturnOnlyToPagesOnOurList()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            using (HttpClient client = app.CreateClient())
            {
                string script = await GetText(client, "/js/landing.js");

                Assert.IsTrue(script.Contains("RETURN_PAGES = [\"/details.html\"]"), "the details step is the only page to return to");
                Assert.IsTrue(script.Contains("RETURN_PAGES.indexOf(next)"), "the next address must be checked against the list");
            }
        }

        [TestMethod]
        public async Task DetailsPage_SendsMembersToSignInAndBack()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            using (HttpClient client = app.CreateClient())
            {
                string script = await GetText(client, "/js/details.js");

                Assert.IsTrue(script.Contains("/?next="), "the sign in link asks to come back to the details step");
            }
        }
        [TestMethod]
        public async Task ContinueAsGuest_SignsOutAnyAccountFirst()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            using (HttpClient client = app.CreateClient())
            {
                string script = await GetText(client, "/js/landing.js");
                int guest_start = script.IndexOf("async function submitGuest");

                Assert.IsTrue(guest_start >= 0, "continuing as a guest waits for the sign out");
                Assert.IsTrue(script.IndexOf("/api/account/signout", guest_start) > guest_start,
                    "a guest is nobody signed in, so a staff or member account left on this browser is signed out");
            }
        }
    }
}
