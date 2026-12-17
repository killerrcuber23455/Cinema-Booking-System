// the admin button that adds the films now playing from TMDB (card 485) (owner: divyesh)
// written before the code, so they fail first (red) and pass after (green)
// the TMDB answer comes from a fake, so these tests never use the network
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using CinemaBooking.Data;
using CinemaBooking.Models;
using CinemaBooking.Services;
using CinemaBooking.Tests.Fakes;
using CinemaBooking.Web;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WebProgram = global::Program;

namespace CinemaBooking.Tests
{
    [TestClass]
    public class WebTmdbRefreshTests
    {
        private const string DEAD_DATABASE =
            "Server=127.0.0.1,1;Database=CinemaBookingNoDb;User Id=none;Password=none;Connect Timeout=1;TrustServerCertificate=True;";

        private const string PASSWORD = "counter2026";
        private const string ADMIN_EMAIL = "admin@ilecinema.mu";
        private const string STAFF_EMAIL = "staff@ilecinema.mu";
        private const string MEMBER_EMAIL = "anya@example.mu";
        private const string REFRESH_URL = "/api/admin/films/tmdb";
        private const string NEW_TITLE = "Coral Line";

        private class TestCinema
        {
            public FakeDatabase Database = new FakeDatabase();
            public FakeUserRepository Users = new FakeUserRepository();
        }

        // one seeded film, an admin, staff and a member
        private static TestCinema MakeCinema()
        {
            TestCinema cinema = new TestCinema();
            cinema.Database.SaveFilm(new Film(1, "Harbour Lights", "Drama", 2025, 100, 0, "a night at the port", "harbour.jpg"));
            int anya_id = cinema.Database.SaveMember(new Member(0, "Anya Ramdin", MEMBER_EMAIL, "57001122", Tier.Standard, 0, 0, DateTime.Today.AddYears(-1)));
            SaveAccount(cinema.Users, ADMIN_EMAIL, Role.Admin, null);
            SaveAccount(cinema.Users, STAFF_EMAIL, Role.Staff, null);
            SaveAccount(cinema.Users, MEMBER_EMAIL, Role.Customer, anya_id);
            return cinema;
        }

        private static void SaveAccount(FakeUserRepository users, string email, Role role, int? member_id)
        {
            string salt = PasswordHasher.GenerateSalt();
            users.SaveUser(email, PasswordHasher.HashPassword(PASSWORD, salt), salt, role, member_id);
        }

        // TMDB sends one new film, no poster is downloaded
        private static TmdbResult OneNewFilm()
        {
            TmdbMovie movie = new TmdbMovie(9001, NEW_TITLE, "Drama", 2026, 110, 12, "a reef and a promise", "", "");
            return new TmdbResult(true, "ok", new TmdbMovie[] { movie });
        }

        // tmdb_answer null means no key is set, so the site has no refresh service
        private static WebApplicationFactory<WebProgram> StartWebApp(TestCinema cinema, TmdbResult? tmdb_answer)
        {
            return new WebApplicationFactory<WebProgram>().WithWebHostBuilder(builder =>
            {
                builder.ConfigureAppConfiguration((context, config) =>
                {
                    Dictionary<string, string?> settings = new Dictionary<string, string?>();
                    settings["ConnectionStrings:CinemaDb"] = DEAD_DATABASE;
                    settings["Tmdb:ApiKey"] = "";
                    config.AddInMemoryCollection(settings);
                });

                builder.ConfigureTestServices(services =>
                {
                    services.AddSingleton<IDatabase>(cinema.Database);
                    services.AddSingleton<IUserRepository>(cinema.Users);
                    services.AddSingleton<TmdbRefreshHolder>(provider =>
                    {
                        if (tmdb_answer == null)
                        {
                            return new TmdbRefreshHolder(null);
                        }
                        TmdbRefreshService service = new TmdbRefreshService(
                            (max_films, cancel) => Task.FromResult(tmdb_answer),
                            (url, cancel) => Task.FromResult<byte[]?>(null),
                            provider.GetRequiredService<IDatabase>(),
                            provider.GetRequiredService<FilmService>(),
                            Path.Combine(Path.GetTempPath(), "posters_" + Guid.NewGuid().ToString("N")));
                        return new TmdbRefreshHolder(service);
                    });
                });
            });
        }

        private static async Task<HttpClient> SignedIn(WebApplicationFactory<WebProgram> app, string? email)
        {
            HttpClient client = app.CreateClient();
            if (email != null)
            {
                HttpResponseMessage response = await client.PostAsJsonAsync("/api/account/signin", new { email = email, password = PASSWORD });
                Assert.AreEqual(HttpStatusCode.OK, response.StatusCode, email + " should be signed in for this test");
            }
            return client;
        }

        private static async Task<string> MessageOf(HttpResponseMessage response)
        {
            string body = await response.Content.ReadAsStringAsync();
            using (JsonDocument document = JsonDocument.Parse(body))
            {
                return document.RootElement.GetProperty("message").GetString() ?? "";
            }
        }

        private static async Task<bool> FilmsListHas(HttpClient client, string title)
        {
            string body = await client.GetStringAsync("/api/films");
            return body.Contains(title);
        }

        // ---------- who may press it ----------

        [TestMethod]
        public async Task Refresh_Visitor_Gets401()
        {
            using WebApplicationFactory<WebProgram> app = StartWebApp(MakeCinema(), OneNewFilm());
            HttpClient client = await SignedIn(app, null);

            HttpResponseMessage response = await client.PostAsync(REFRESH_URL, null);

            Assert.AreEqual(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        [TestMethod]
        public async Task Refresh_Member_Gets403()
        {
            using WebApplicationFactory<WebProgram> app = StartWebApp(MakeCinema(), OneNewFilm());
            HttpClient client = await SignedIn(app, MEMBER_EMAIL);

            HttpResponseMessage response = await client.PostAsync(REFRESH_URL, null);

            Assert.AreEqual(HttpStatusCode.Forbidden, response.StatusCode);
        }

        [TestMethod]
        public async Task Refresh_Staff_Gets403AndNothingIsAdded()
        {
            using WebApplicationFactory<WebProgram> app = StartWebApp(MakeCinema(), OneNewFilm());
            HttpClient client = await SignedIn(app, STAFF_EMAIL);

            HttpResponseMessage response = await client.PostAsync(REFRESH_URL, null);

            Assert.AreEqual(HttpStatusCode.Forbidden, response.StatusCode);
            StringAssert.Contains(await MessageOf(response), "only an admin");
            Assert.IsFalse(await FilmsListHas(client, NEW_TITLE));
        }

        // ---------- the admin ----------

        [TestMethod]
        public async Task Refresh_AdminWithNoKey_Gets400AndSaysTheKeyIsMissing()
        {
            using WebApplicationFactory<WebProgram> app = StartWebApp(MakeCinema(), null);
            HttpClient client = await SignedIn(app, ADMIN_EMAIL);

            HttpResponseMessage response = await client.PostAsync(REFRESH_URL, null);

            Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
            StringAssert.Contains(await MessageOf(response), "no TMDB key");
        }

        [TestMethod]
        public async Task Refresh_Admin_AddsTheNewFilmAndSaysHowMany()
        {
            TestCinema cinema = MakeCinema();
            using WebApplicationFactory<WebProgram> app = StartWebApp(cinema, OneNewFilm());
            HttpClient client = await SignedIn(app, ADMIN_EMAIL);

            HttpResponseMessage response = await client.PostAsync(REFRESH_URL, null);

            Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
            StringAssert.Contains(await MessageOf(response), "added 1 films");
            Assert.IsTrue(await FilmsListHas(client, NEW_TITLE));
        }

        [TestMethod]
        public async Task Refresh_AdminWhenTmdbFails_Gets400WithTmdbMessage()
        {
            TmdbResult failed = new TmdbResult(false, "TMDB did not answer", new TmdbMovie[0]);
            using WebApplicationFactory<WebProgram> app = StartWebApp(MakeCinema(), failed);
            HttpClient client = await SignedIn(app, ADMIN_EMAIL);

            HttpResponseMessage response = await client.PostAsync(REFRESH_URL, null);

            Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
            Assert.AreEqual("TMDB did not answer", await MessageOf(response));
        }

        [TestMethod]
        public async Task Refresh_Admin_IsWrittenToTheAuditLog()
        {
            TestCinema cinema = MakeCinema();
            using WebApplicationFactory<WebProgram> app = StartWebApp(cinema, OneNewFilm());
            HttpClient client = await SignedIn(app, ADMIN_EMAIL);

            await client.PostAsync(REFRESH_URL, null);

            bool found = false;
            foreach (AuditRow row in cinema.Users.AuditRows.ToArray())
            {
                if (row.Action == "tmdb_refresh")
                {
                    found = true;
                }
            }
            Assert.IsTrue(found, "the refresh should write a tmdb_refresh audit row");
        }
    }
}
