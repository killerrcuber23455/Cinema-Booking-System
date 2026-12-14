// the admin desk on the website: overview, the staff desk's booking check and the staff list (card 453) (owner: divyesh)
// the numbers come from AdminOverviewService and the accounts from AuthService, the controller only passes them on
using System.Net;
using System.Net.Http.Json;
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
    public class WebAdminDeskTests
    {
        private const string DEAD_DATABASE =
            "Server=127.0.0.1,1;Database=CinemaBookingNoDb;User Id=none;Password=none;Connect Timeout=1;TrustServerCertificate=True;";

        private const string PASSWORD = "counter2026";
        private const string ADMIN_EMAIL = "admin@ilecinema.mu";
        private const string STAFF_EMAIL = "staff@ilecinema.mu";
        private const string MEMBER_EMAIL = "anya@example.mu";

        // one film, one showing late tonight, one booking made just now
        private static WebApplicationFactory<WebProgram> StartWebApp()
        {
            FakeDatabase database = new FakeDatabase();
            database.SaveFilm(new Film(1, "Harbour Lights", "Drama", 2025, 100, 0, "a night at the port", "harbour.jpg"));
            database.SaveShowing(new Showing(10, 1, 1, DateTime.Today.AddHours(23).AddMinutes(30), 200m, new SeatGrid(8, 12)));
            int anya_id = database.SaveMember(new Member(0, "Anya Ramdin", MEMBER_EMAIL, "57001122", Tier.Silver, 640, 1200, DateTime.Today.AddYears(-1)));
            database.SaveBooking(new Booking(0, "ILE-4821", 10, null, "Kavi Guest", "kavi@example.mu", "57009988",
                new[] { "C5", "C6" }, 400m, 0, 0, BookingStatus.Confirmed, DateTime.Now));

            FakeUserRepository users = new FakeUserRepository();
            SaveAccount(users, ADMIN_EMAIL, Role.Admin, null);
            SaveAccount(users, STAFF_EMAIL, Role.Staff, null);
            SaveAccount(users, MEMBER_EMAIL, Role.Customer, anya_id);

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

        private static void SaveAccount(FakeUserRepository users, string email, Role role, int? member_id)
        {
            string salt = PasswordHasher.GenerateSalt();
            users.SaveUser(email, PasswordHasher.HashPassword(PASSWORD, salt), salt, role, member_id);
        }

        private static async Task SignIn(HttpClient client, string email)
        {
            HttpResponseMessage response = await client.PostAsJsonAsync("/api/account/signin", new { email = email, password = PASSWORD });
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

        private static async Task<string> GetText(HttpClient client, string path)
        {
            HttpResponseMessage response = await client.GetAsync(path);
            Assert.AreEqual(HttpStatusCode.OK, response.StatusCode, path + " should answer 200");
            return await response.Content.ReadAsStringAsync();
        }

        [TestMethod]
        public async Task Overview_Admin_GetsTodaysNumbers()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            {
                HttpClient client = app.CreateClient();
                await SignIn(client, ADMIN_EMAIL);

                HttpResponseMessage response = await client.GetAsync("/api/admin/overview");
                Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
                JsonElement report = await ReadJson(response);
                Assert.AreEqual(1, report.GetProperty("bookingsToday").GetInt32());
                Assert.AreEqual(1, report.GetProperty("members").GetInt32());
                Assert.AreEqual(1, report.GetProperty("showingsToday").GetInt32());
                Assert.AreEqual(AdminOverviewService.HOURS_SHOWN, report.GetProperty("bookingsByHour").GetArrayLength());
                Assert.AreEqual("ILE-4821", report.GetProperty("latest")[0].GetProperty("reference").GetString());
                Assert.AreEqual("Harbour Lights", report.GetProperty("today")[0].GetProperty("filmTitle").GetString());
            }
        }

        // card 453: the overview has the sales numbers, so staff at the desk do not get it
        [TestMethod]
        public async Task Overview_Staff_IsRefused()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            {
                HttpClient client = app.CreateClient();
                await SignIn(client, STAFF_EMAIL);

                HttpResponseMessage response = await client.GetAsync("/api/admin/overview");
                Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
                Assert.AreEqual(AdminOverviewService.ADMIN_ONLY_MESSAGE, (await ReadJson(response)).GetProperty("message").GetString());
            }
        }

        [TestMethod]
        public async Task Overview_Member_IsRefused()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            {
                HttpClient client = app.CreateClient();
                await SignIn(client, MEMBER_EMAIL);

                HttpResponseMessage response = await client.GetAsync("/api/admin/overview");
                Assert.AreEqual(HttpStatusCode.Forbidden, response.StatusCode);
            }
        }

        [TestMethod]
        public async Task DeskBooking_Staff_FindsTheBookingByReference()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            {
                HttpClient client = app.CreateClient();
                await SignIn(client, STAFF_EMAIL);

                HttpResponseMessage response = await client.GetAsync("/api/admin/bookings/ile-4821");
                Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
                JsonElement booking = await ReadJson(response);
                Assert.AreEqual("ILE-4821", booking.GetProperty("reference").GetString());
                Assert.AreEqual("Harbour Lights", booking.GetProperty("filmTitle").GetString());
                Assert.AreEqual("Kavi Guest", booking.GetProperty("name").GetString());
                Assert.AreEqual(2, booking.GetProperty("seats").GetArrayLength());
            }
        }

        [TestMethod]
        public async Task DeskBooking_UnknownReference_IsNotFound()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            {
                HttpClient client = app.CreateClient();
                await SignIn(client, STAFF_EMAIL);

                HttpResponseMessage response = await client.GetAsync("/api/admin/bookings/ILE-9999");
                Assert.AreEqual(HttpStatusCode.NotFound, response.StatusCode);
                Assert.AreEqual(AdminOverviewService.NOT_FOUND_MESSAGE, (await ReadJson(response)).GetProperty("message").GetString());
            }
        }

        [TestMethod]
        public async Task StaffList_Admin_SeesEmailsAndRolesOnly()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            {
                HttpClient client = app.CreateClient();
                await SignIn(client, ADMIN_EMAIL);

                HttpResponseMessage response = await client.GetAsync("/api/admin/staff");
                Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
                string body = await response.Content.ReadAsStringAsync();
                JsonElement accounts = await ReadJson(response);

                Assert.AreEqual(2, accounts.GetArrayLength());
                Assert.AreEqual(ADMIN_EMAIL, accounts[0].GetProperty("email").GetString());
                Assert.AreEqual("Admin", accounts[0].GetProperty("role").GetString());
                Assert.AreEqual("Staff", accounts[1].GetProperty("role").GetString());
                Assert.IsFalse(body.Contains(MEMBER_EMAIL), "members are not staff accounts");
                Assert.IsFalse(body.ToLowerInvariant().Contains("hash") || body.ToLowerInvariant().Contains("salt"), "no password data may leave the server");
            }
        }

        [TestMethod]
        public async Task StaffList_Member_IsRefused()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            {
                HttpClient client = app.CreateClient();
                await SignIn(client, MEMBER_EMAIL);

                HttpResponseMessage response = await client.GetAsync("/api/admin/staff");
                Assert.AreEqual(HttpStatusCode.Forbidden, response.StatusCode);
            }
        }

        [TestMethod]
        public void ListStaff_Member_GetsNothingAndAReason()
        {
            FakeUserRepository users = new FakeUserRepository();
            users.SaveUser(STAFF_EMAIL, "hash", "salt", Role.Staff, null);
            AuthService auth = new AuthService(users, new MemberService(new FakeDatabase()));

            string error_message;
            UserRecord[] accounts = auth.ListStaff(Role.Customer, out error_message);

            Assert.AreEqual(0, accounts.Length);
            Assert.AreEqual("only staff and admins can see the staff accounts", error_message);
        }

        [TestMethod]
        public void ListStaff_Staff_GetsEveryStaffAndAdminAccount()
        {
            FakeUserRepository users = new FakeUserRepository();
            users.SaveUser("zara@ilecinema.mu", "hash", "salt", Role.Staff, null);
            users.SaveUser(ADMIN_EMAIL, "hash", "salt", Role.Admin, null);
            users.SaveUser(MEMBER_EMAIL, "hash", "salt", Role.Customer, 1);
            AuthService auth = new AuthService(users, new MemberService(new FakeDatabase()));

            string error_message;
            UserRecord[] accounts = auth.ListStaff(Role.Staff, out error_message);

            Assert.AreEqual("", error_message);
            Assert.AreEqual(2, accounts.Length);
            Assert.AreEqual(ADMIN_EMAIL, accounts[0].Email);
            Assert.AreEqual("", accounts[0].PasswordHash, "the list never carries the password hash");
        }

        [TestMethod]
        public async Task AdminPage_HasTheSidebarWithOverviewAndDesk()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            {
                string page = await GetText(app.CreateClient(), "/admin.html");
                StringAssert.Contains(page, "class=\"desk-side\"");
                StringAssert.Contains(page, "id=\"tab-overview\"");
                StringAssert.Contains(page, "id=\"tab-desk\"");
                StringAssert.Contains(page, "id=\"drawer\"");
                Assert.IsFalse(page.Contains("id=\"top-bar\""), "the admin desk has its own sidebar, not the customer menu");
            }
        }

        [TestMethod]
        public async Task AdminScript_ReadsTheOverviewDeskAndStaffList()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            {
                string script = await GetText(app.CreateClient(), "/js/admin.js");
                StringAssert.Contains(script, "/api/admin/overview");
                StringAssert.Contains(script, "/api/admin/bookings/");
                StringAssert.Contains(script, "loadStaff");
                StringAssert.Contains(script, "prefers-reduced-motion");
            }
        }

        // BUG-19: a name typed in the member box must go through the name search, never through find by email
        [TestMethod]
        public async Task AdminScript_MemberNameUsesTheSearchBeforeFindByEmail()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            {
                string script = await GetText(app.CreateClient(), "/js/admin.js");
                StringAssert.Contains(script, "async function memberEmailForTyped(typed)");
                StringAssert.Contains(script, "await memberEmailForTyped(typed)");
                Assert.IsFalse(script.Contains("listed[0].email"), "the old way used the list only if it had already loaded");
            }
        }

        [TestMethod]
        public async Task LandingScript_SendsStaffToTheAdminDesk()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            {
                string script = await GetText(app.CreateClient(), "/js/landing.js");
                StringAssert.Contains(script, "/admin.html");
            }
        }
    }
}
