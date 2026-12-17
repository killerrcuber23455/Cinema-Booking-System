// the admin api for films and showings on the website (card 453) (owner: divyesh)
// every rule stays in C#: CatalogStore adds, edits, removes and loads films, ShowingStore adds and removes showings,
// and the services decide which role may do what. the controller only passes the request on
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
    public class WebAdminFilmsShowingsTests
    {
        private const string DEAD_DATABASE =
            "Server=127.0.0.1,1;Database=CinemaBookingNoDb;User Id=none;Password=none;Connect Timeout=1;TrustServerCertificate=True;";

        private const string STAFF_PASSWORD = "counter2026";
        private const string ADMIN_EMAIL = "admin@ilecinema.mu";
        private const string STAFF_EMAIL = "staff@ilecinema.mu";

        // film 1 for everyone, showing 10 tomorrow evening on screen 1
        private static FakeDatabase CinemaWithOneShowing()
        {
            FakeDatabase database = new FakeDatabase();
            database.SaveFilm(new Film(1, "Harbour Lights", "Drama", 2025, 100, 0, "a night at the port", "harbour.jpg"));
            database.SaveShowing(new Showing(10, 1, 1, DateTime.Today.AddDays(1).AddHours(19), 200m, new SeatGrid(8, 12)));
            return database;
        }

        // an admin and a staff account, saved the way AuthService saves them
        private static FakeUserRepository StaffAccounts()
        {
            FakeUserRepository users = new FakeUserRepository();
            string admin_salt = PasswordHasher.GenerateSalt();
            users.SaveUser(ADMIN_EMAIL, PasswordHasher.HashPassword(STAFF_PASSWORD, admin_salt), admin_salt, Role.Admin, null);
            string staff_salt = PasswordHasher.GenerateSalt();
            users.SaveUser(STAFF_EMAIL, PasswordHasher.HashPassword(STAFF_PASSWORD, staff_salt), staff_salt, Role.Staff, null);
            return users;
        }

        private static WebApplicationFactory<WebProgram> StartWebApp(FakeDatabase database)
        {
            WebApplicationFactory<WebProgram> factory = new WebApplicationFactory<WebProgram>();
            FakeUserRepository users = StaffAccounts();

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
                    services.AddSingleton<IDatabase>(database);
                    services.AddSingleton<IUserRepository>(users);
                });
            });
        }

        private static async Task SignIn(HttpClient client, string email)
        {
            HttpResponseMessage response = await client.PostAsJsonAsync("/api/account/signin",
                new { email = email, password = STAFF_PASSWORD });
            Assert.AreEqual(HttpStatusCode.OK, response.StatusCode, email + " should be signed in for this test");
        }

        private static async Task<JsonElement> ReadJson(HttpResponseMessage response)
        {
            string body = await response.Content.ReadAsStringAsync();
            using (JsonDocument document = JsonDocument.Parse(body))
            {
                return document.RootElement.Clone();
            }
        }

        private static async Task<string> FilmTitles(HttpClient client)
        {
            return await (await client.GetAsync("/api/films")).Content.ReadAsStringAsync();
        }

        private static object NewFilm(int id, string title)
        {
            return new
            {
                id = id,
                title = title,
                genre = "Comedy",
                year = 2025,
                durationMinutes = 95,
                ageRating = 0,
                description = "two cousins open a food truck",
                posterFile = "food_truck.jpg",
                trailerUrl = ""
            };
        }

        // ---------- who may use the admin api ----------

        [TestMethod]
        public async Task AdminApi_NotSignedIn_IsRefused()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp(CinemaWithOneShowing()))
            using (HttpClient client = app.CreateClient())
            {
                HttpResponseMessage response = await client.GetAsync("/api/admin/showings");

                Assert.AreEqual(HttpStatusCode.Unauthorized, response.StatusCode);
            }
        }

        [TestMethod]
        public async Task AdminApi_Member_IsForbidden()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp(CinemaWithOneShowing()))
            using (HttpClient client = app.CreateClient())
            {
                object form = new
                {
                    name = "Aanya Ramdin",
                    email = "aanya.admin@example.com",
                    phone = "+230 5712 3456",
                    password = "popcorn2026",
                    confirmPassword = "popcorn2026",
                    dateOfBirth = DateTime.Today.AddYears(-30).ToString("yyyy-MM-dd")
                };
                await client.PostAsJsonAsync("/api/account/signup", form);

                HttpResponseMessage response = await client.GetAsync("/api/admin/showings");

                Assert.AreEqual(HttpStatusCode.Forbidden, response.StatusCode, "a member never reaches the admin api");
            }
        }

        // ---------- films ----------

        [TestMethod]
        public async Task AddFilm_Admin_AddsTheFilm()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp(CinemaWithOneShowing()))
            using (HttpClient client = app.CreateClient())
            {
                await SignIn(client, ADMIN_EMAIL);

                HttpResponseMessage response = await client.PostAsJsonAsync("/api/admin/films", NewFilm(40, "Food Truck Cousins"));

                Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
                StringAssert.Contains(await FilmTitles(client), "Food Truck Cousins");
            }
        }

        [TestMethod]
        public async Task AddFilm_Staff_IsRefusedWithTheServiceMessage()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp(CinemaWithOneShowing()))
            using (HttpClient client = app.CreateClient())
            {
                await SignIn(client, STAFF_EMAIL);

                HttpResponseMessage response = await client.PostAsJsonAsync("/api/admin/films", NewFilm(41, "Not Allowed"));

                Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
                Assert.AreEqual("Only an admin can add a film", (await ReadJson(response)).GetProperty("message").GetString());
            }
        }

        [TestMethod]
        public async Task EditFilm_Admin_ChangesTheTitle()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp(CinemaWithOneShowing()))
            using (HttpClient client = app.CreateClient())
            {
                await SignIn(client, ADMIN_EMAIL);

                HttpResponseMessage response = await client.PutAsJsonAsync("/api/admin/films/1", NewFilm(1, "Harbour Lights Returns"));

                Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
                StringAssert.Contains(await FilmTitles(client), "Harbour Lights Returns");
            }
        }

        [TestMethod]
        public async Task RemoveFilm_Admin_RemovesAFilmWithNoShowings()
        {
            FakeDatabase database = CinemaWithOneShowing();
            database.SaveFilm(new Film(2, "Quiet Garden", "Drama", 2024, 90, 0, "a slow summer", "garden.jpg"));
            using (WebApplicationFactory<WebProgram> app = StartWebApp(database))
            using (HttpClient client = app.CreateClient())
            {
                await SignIn(client, ADMIN_EMAIL);

                HttpResponseMessage response = await client.DeleteAsync("/api/admin/films/2");

                Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
                Assert.IsFalse((await FilmTitles(client)).Contains("Quiet Garden"));
            }
        }

        // ---------- film file upload ----------

        [TestMethod]
        public async Task UploadFilmFile_Admin_LoadsEveryFilmInTheFile()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp(CinemaWithOneShowing()))
            using (HttpClient client = app.CreateClient())
            {
                await SignIn(client, ADMIN_EMAIL);
                string csv = "id,title,genre,year,duration_minutes,age_rating,description,poster_file\n"
                    + "50,Paper Moon Café,Romance,2024,104,12,two strangers share a table,paper_moon.jpg\n"
                    + "51,Storm Over Grand Bay,Action,2025,121,15,a rescue in a cyclone,storm.jpg\n";
                MultipartFormDataContent form = new MultipartFormDataContent();
                ByteArrayContent file = new ByteArrayContent(Encoding.UTF8.GetBytes(csv));
                file.Headers.ContentType = new MediaTypeHeaderValue("text/csv");
                form.Add(file, "file", "new_films.csv");

                HttpResponseMessage response = await client.PostAsync("/api/admin/films/upload", form);

                Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
                string titles = await FilmTitles(client);
                StringAssert.Contains(titles, "Paper Moon");
                StringAssert.Contains(titles, "Storm Over Grand Bay");
            }
        }

        // card 453: staff work the front desk, only an admin changes the catalogue
        [TestMethod]
        public async Task UploadFilmFile_Staff_IsRefusedWithTheServiceMessage()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp(CinemaWithOneShowing()))
            using (HttpClient client = app.CreateClient())
            {
                await SignIn(client, STAFF_EMAIL);
                MultipartFormDataContent form = new MultipartFormDataContent();
                ByteArrayContent file = new ByteArrayContent(Encoding.UTF8.GetBytes(
                    "id,title,genre,year,duration_minutes,age_rating,description,poster_file\n52,Quiet Lagoon,Drama,2024,99,0,a calm film,lagoon.jpg\n"));
                file.Headers.ContentType = new MediaTypeHeaderValue("text/csv");
                form.Add(file, "file", "one_film.csv");

                HttpResponseMessage response = await client.PostAsync("/api/admin/films/upload", form);

                Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
                Assert.AreEqual(CatalogStore.LOAD_NOT_ALLOWED_TEXT, (await ReadJson(response)).GetProperty("message").GetString());
                Assert.IsFalse((await FilmTitles(client)).Contains("Quiet Lagoon"));
            }
        }

        [TestMethod]
        public async Task UploadFilmFile_NoFile_IsRefused()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp(CinemaWithOneShowing()))
            using (HttpClient client = app.CreateClient())
            {
                await SignIn(client, ADMIN_EMAIL);

                HttpResponseMessage response = await client.PostAsync("/api/admin/films/upload", new MultipartFormDataContent());

                Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
            }
        }

        // ---------- showings ----------

        [TestMethod]
        public async Task ListShowings_Staff_GetsThemWithTheFilmTitle()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp(CinemaWithOneShowing()))
            using (HttpClient client = app.CreateClient())
            {
                await SignIn(client, STAFF_EMAIL);

                JsonElement list = await ReadJson(await client.GetAsync("/api/admin/showings"));

                Assert.AreEqual(1, list.GetArrayLength());
                Assert.AreEqual(10, list[0].GetProperty("id").GetInt32());
                Assert.AreEqual("Harbour Lights", list[0].GetProperty("filmTitle").GetString());
            }
        }

        [TestMethod]
        public async Task AddShowing_Admin_AddsItWithTheNextFreeId()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp(CinemaWithOneShowing()))
            using (HttpClient client = app.CreateClient())
            {
                await SignIn(client, ADMIN_EMAIL);
                object form = new { filmId = 1, screenId = 2, startsAt = DateTime.Today.AddDays(2).AddHours(15), price = 250m };

                HttpResponseMessage response = await client.PostAsJsonAsync("/api/admin/showings", form);

                Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
                Assert.AreEqual(11, (await ReadJson(response)).GetProperty("id").GetInt32(), "the id after the highest one in use");
                JsonElement list = await ReadJson(await client.GetAsync("/api/admin/showings"));
                Assert.AreEqual(2, list.GetArrayLength());
            }
        }

        // BUG-18: the site loads only future showings, so with only a past showing in the database
        // the new id must still come after it, or the save fails with the id already used
        [TestMethod]
        public async Task AddShowing_OnlyAPastShowingInTheDatabase_GetsTheNextFreeId()
        {
            FakeDatabase database = new FakeDatabase();
            database.LoadOnlyFutureShowings = true;
            database.SaveFilm(new Film(1, "Cane Fields", "Drama", 2025, 100, 0, "a harvest story", "cane.jpg"));
            database.SaveShowing(new Showing(1, 1, 1, DateTime.Now.AddHours(-3), 200m, new SeatGrid(8, 12)));

            using (WebApplicationFactory<WebProgram> app = StartWebApp(database))
            using (HttpClient client = app.CreateClient())
            {
                await SignIn(client, ADMIN_EMAIL);
                object form = new { filmId = 1, screenId = 1, startsAt = DateTime.Today.AddDays(1).AddHours(19), price = 250m };

                HttpResponseMessage response = await client.PostAsJsonAsync("/api/admin/showings", form);

                Assert.AreEqual(HttpStatusCode.OK, response.StatusCode, await response.Content.ReadAsStringAsync());
                Assert.AreEqual(2, (await ReadJson(response)).GetProperty("id").GetInt32());
                JsonElement list = await ReadJson(await client.GetAsync("/api/admin/showings"));
                Assert.AreEqual(1, list.GetArrayLength(), "the new showing is listed, the past one is not loaded");
            }
        }

        [TestMethod]
        public async Task AddShowing_FilmMissing_GivesTheServiceMessage()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp(CinemaWithOneShowing()))
            using (HttpClient client = app.CreateClient())
            {
                await SignIn(client, ADMIN_EMAIL);
                object form = new { filmId = 99, screenId = 1, startsAt = DateTime.Today.AddDays(2).AddHours(15), price = 250m };

                HttpResponseMessage response = await client.PostAsJsonAsync("/api/admin/showings", form);

                Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
                Assert.AreEqual("film 99 does not exist", (await ReadJson(response)).GetProperty("message").GetString());
            }
        }

        // card 453: staff see the showings to answer customers, only an admin adds or removes them
        [TestMethod]
        public async Task AddShowing_Staff_IsRefusedWithTheServiceMessage()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp(CinemaWithOneShowing()))
            using (HttpClient client = app.CreateClient())
            {
                await SignIn(client, STAFF_EMAIL);
                object form = new { filmId = 1, screenId = 2, startsAt = DateTime.Today.AddDays(2).AddHours(15), price = 250m };

                HttpResponseMessage response = await client.PostAsJsonAsync("/api/admin/showings", form);

                Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
                Assert.AreEqual("only an admin can change showings", (await ReadJson(response)).GetProperty("message").GetString());
                Assert.AreEqual(1, (await ReadJson(await client.GetAsync("/api/admin/showings"))).GetArrayLength());
            }
        }

        [TestMethod]
        public async Task RemoveShowing_Staff_IsRefusedAndKeepsIt()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp(CinemaWithOneShowing()))
            using (HttpClient client = app.CreateClient())
            {
                await SignIn(client, STAFF_EMAIL);

                HttpResponseMessage response = await client.DeleteAsync("/api/admin/showings/10");

                Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
                Assert.AreEqual(1, (await ReadJson(await client.GetAsync("/api/admin/showings"))).GetArrayLength());
            }
        }

        [TestMethod]
        public async Task RemoveShowing_Admin_RemovesIt()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp(CinemaWithOneShowing()))
            using (HttpClient client = app.CreateClient())
            {
                await SignIn(client, ADMIN_EMAIL);

                HttpResponseMessage response = await client.DeleteAsync("/api/admin/showings/10");

                Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
                JsonElement list = await ReadJson(await client.GetAsync("/api/admin/showings"));
                Assert.AreEqual(0, list.GetArrayLength());
            }
        }
    }
}
