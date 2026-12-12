// fixes for the bugs Irwin found in the first pass of the website journeys, BUG-13 to BUG-17 (card 367) (owner: divyesh)
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using CinemaBooking.Data;
using CinemaBooking.DataStructures;
using CinemaBooking.Models;
using CinemaBooking.Services;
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
    public class WebBugFixTests
    {
        private const string DEAD_DATABASE =
            "Server=127.0.0.1,1;Database=CinemaBookingNoDb;User Id=none;Password=none;Connect Timeout=1;TrustServerCertificate=True;";

        private const string PASSWORD = "counter2026";
        private const string ADMIN_EMAIL = "admin@ilecinema.mu";

        private static WebApplicationFactory<WebProgram> StartWebApp()
        {
            FakeDatabase database = new FakeDatabase();
            database.SaveFilm(new Film(1, "Harbour Lights", "Drama", 2025, 100, 0, "a night at the port", "harbour.jpg"));
            FakeUserRepository users = new FakeUserRepository();
            string salt = PasswordHasher.GenerateSalt();
            users.SaveUser(ADMIN_EMAIL, PasswordHasher.HashPassword(PASSWORD, salt), salt, Role.Admin, null);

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
                    services.AddSingleton<IDatabase>(database);
                    services.AddSingleton<IUserRepository>(users);
                });
            });
        }

        private static async Task<string> Page(HttpClient client, string path)
        {
            return await (await client.GetAsync(path)).Content.ReadAsStringAsync();
        }

        // ---------- BUG-14: the film file message names the file the admin chose ----------

        [TestMethod]
        public async Task UploadFilmFile_Message_NamesTheChosenFileNotTheServerCopy()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            using (HttpClient client = app.CreateClient())
            {
                HttpResponseMessage signed_in = await client.PostAsJsonAsync("/api/account/signin", new { email = ADMIN_EMAIL, password = PASSWORD });
                Assert.AreEqual(HttpStatusCode.OK, signed_in.StatusCode);
                MultipartFormDataContent form = new MultipartFormDataContent();
                ByteArrayContent file = new ByteArrayContent(Encoding.UTF8.GetBytes(
                    "id,title,genre,year,duration_minutes,age_rating,description,poster_file\n60,Quiet Lagoon,Drama,2024,99,0,a calm film,lagoon.jpg\n"));
                file.Headers.ContentType = new MediaTypeHeaderValue("text/csv");
                form.Add(file, "file", "films_sample.csv");

                HttpResponseMessage response = await client.PostAsync("/api/admin/films/upload", form);
                string body = await response.Content.ReadAsStringAsync();
                string message;
                using (JsonDocument document = JsonDocument.Parse(body))
                {
                    message = document.RootElement.GetProperty("message").GetString() ?? "";
                }

                Assert.AreEqual(HttpStatusCode.OK, response.StatusCode, message);
                StringAssert.EndsWith(message, "films_sample.csv");
                Assert.IsFalse(System.Text.RegularExpressions.Regex.IsMatch(message, "films_[0-9a-f]{32}"), message);
            }
        }

        // ---------- BUG-13: an old database gives a message that points at the real cause ----------

        [TestMethod]
        public void FileSaveFailedText_PointsAtTheDatabaseScriptsToo()
        {
            StringAssert.Contains(CatalogStore.FILE_SAVE_FAILED_TEXT, "run the scripts in the database folder");
        }

        // ---------- BUG-16: staff and admin have no My bookings, they check bookings on the admin desk ----------

        [TestMethod]
        public async Task Header_MyBookingsIsOnlyForMembers()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            using (HttpClient client = app.CreateClient())
            {
                string site = await Page(client, "/js/site.js");

                Assert.IsFalse(site.Contains("user ? \"My bookings\" : \"Find a booking\""), "staff and admin must not get My bookings");
                StringAssert.Contains(site, "user.role === \"Customer\"");
                StringAssert.Contains(site, "[\"bookings\", \"/bookings.html\", \"My bookings\"]");
                StringAssert.Contains(site, "[\"bookings\", \"/bookings.html\", \"Find a booking\"]");
            }
        }

        [TestMethod]
        public async Task BookingsPage_ShowsTheMemberListOnlyToMembers()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            using (HttpClient client = app.CreateClient())
            {
                StringAssert.Contains(await Page(client, "/js/bookings.js"), "user && user.role === \"Customer\"");
            }
        }

        // ---------- BUG-15: the points in the menu change after a cancel ----------

        [TestMethod]
        public async Task BookingsPage_DrawsTheHeaderAgainAfterACancel()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            using (HttpClient client = app.CreateClient())
            {
                string bookings = await Page(client, "/js/bookings.js");

                StringAssert.Contains(bookings, "async function refreshHeader()");
                int cancel_start = bookings.IndexOf("async function cancelBooking");
                int refresh_call = bookings.IndexOf("await refreshHeader();", cancel_start);
                Assert.IsTrue(cancel_start >= 0 && refresh_call > cancel_start, "cancelBooking calls refreshHeader");
            }
        }

        // ---------- BUG-17: the reference box shows the real format ----------

        [TestMethod]
        public async Task AdminDesk_ReferenceBoxShowsTheRealFormat()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            using (HttpClient client = app.CreateClient())
            {
                string admin = await Page(client, "/admin.html");

                StringAssert.Contains(admin, "placeholder=\"CB-XXXXXX\"");
                Assert.IsFalse(admin.Contains("ILE-0000"));
            }
        }
    }
}
