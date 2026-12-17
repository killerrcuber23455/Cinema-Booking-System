// tests for the web project (card 448): it starts, uses the services we already have and answers /api/films (owner: divyesh)
using System.Net;
using System.Text.Json;
using CinemaBooking.Services;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WebProgram = global::Program;

namespace CinemaBooking.Tests
{
    [TestClass]
    public class WebApiTests
    {
        // a database that is not there, with a one second wait.
        // the web app must still start and answer, the same as the desktop app does when the database is down
        private const string DEAD_DATABASE =
            "Server=127.0.0.1,1;Database=CinemaBookingNoDb;User Id=none;Password=none;Connect Timeout=1;TrustServerCertificate=True;";

        // starts the web app in memory with the dead database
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

        [TestMethod]
        public async Task FilmsEndpointAnswersWithAnArray()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            using (HttpClient client = app.CreateClient())
            {
                HttpResponseMessage response = await client.GetAsync("/api/films");

                Assert.AreEqual(HttpStatusCode.OK, response.StatusCode, "GET /api/films should answer 200");

                string body = await response.Content.ReadAsStringAsync();
                using (JsonDocument document = JsonDocument.Parse(body))
                {
                    Assert.AreEqual(JsonValueKind.Array, document.RootElement.ValueKind, "the answer should be a json array of films");
                }
            }
        }

        [TestMethod]
        public void WebAppHasTheExistingServices()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            {
                Type[] needed = new Type[]
                {
                    typeof(AuthService),
                    typeof(MemberService),
                    typeof(FilmService),
                    typeof(CatalogStore),
                    typeof(ShowingService),
                    typeof(BookingService),
                    typeof(ShowingStore),
                    typeof(ScreenService)
                };

                string missing = "";
                for (int index = 0; index < needed.Length; index++)
                {
                    if (app.Services.GetService(needed[index]) == null)
                    {
                        missing = missing + needed[index].Name + " ";
                    }
                }

                Assert.AreEqual("", missing, "these services are not wired in the web project: " + missing);
            }
        }
    }
}
