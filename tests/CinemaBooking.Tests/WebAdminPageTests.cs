// the admin page on the website and the small wording fix on my bookings (card 453) (owner: divyesh)
// the page holds no rules, so these tests check that it is there, that it is wired to the admin api,
// and that it never puts text from the api into innerHTML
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
    public class WebAdminPageTests
    {
        private const string DEAD_DATABASE =
            "Server=127.0.0.1,1;Database=CinemaBookingNoDb;User Id=none;Password=none;Connect Timeout=1;TrustServerCertificate=True;";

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
        public async Task AdminPage_HasATabForEachPart()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            {
                string page = await GetText(app.CreateClient(), "/admin.html");
                foreach (string part in new[] { "films", "showings", "members", "tiers", "staff" })
                {
                    StringAssert.Contains(page, "id=\"tab-" + part + "\"", "the tab for " + part + " is missing");
                    StringAssert.Contains(page, "id=\"panel-" + part + "\"", "the panel for " + part + " is missing");
                }
                StringAssert.Contains(page, "/js/admin.js");
            }
        }

        [TestMethod]
        public async Task AdminScript_UsesEveryAdminAddress()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            {
                string script = await GetText(app.CreateClient(), "/js/admin.js");
                foreach (string address in new[] { "/api/admin/films", "/api/admin/films/upload", "/api/admin/showings",
                    "/api/admin/members", "/api/admin/tiers", "/api/admin/staff", "/api/admin/role" })
                {
                    StringAssert.Contains(script, address);
                }
            }
        }

        [TestMethod]
        public async Task AdminScript_NeverUsesInnerHtml()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            {
                string script = await GetText(app.CreateClient(), "/js/admin.js");
                Assert.IsFalse(script.Contains("innerHTML"), "text from the api must go in with textContent");
            }
        }

        [TestMethod]
        public async Task SiteScript_GivesStaffAnAdminLink()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            {
                string script = await GetText(app.CreateClient(), "/js/site.js");
                StringAssert.Contains(script, "/admin.html");
            }
        }

        [TestMethod]
        public async Task BookingsScript_SaysSeatIsForOneSeat()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            {
                string script = await GetText(app.CreateClient(), "/js/bookings.js");
                StringAssert.Contains(script, "is back on sale");
            }
        }
    }
}
