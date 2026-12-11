// the admin api for members, tier rules and staff accounts on the website (card 453) (owner: divyesh)
// MemberService decides who may see the members, AuthService decides who may make staff accounts and change roles,
// TierRuleList holds the tiers. the controller only passes the request on
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using CinemaBooking.Data;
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
    public class WebAdminPeopleTests
    {
        private const string DEAD_DATABASE =
            "Server=127.0.0.1,1;Database=CinemaBookingNoDb;User Id=none;Password=none;Connect Timeout=1;TrustServerCertificate=True;";

        private const string PASSWORD = "counter2026";
        private const string ADMIN_EMAIL = "admin@ilecinema.mu";
        private const string STAFF_EMAIL = "staff@ilecinema.mu";
        private const string MEMBER_EMAIL = "anya@example.mu";

        // two members, one of them can sign in
        private static FakeDatabase CinemaWithMembers(out int anya_id)
        {
            FakeDatabase database = new FakeDatabase();
            anya_id = database.SaveMember(new Member(0, "Anya Ramdin", MEMBER_EMAIL, "57001122", Tier.Silver, 640, 1200, DateTime.Today.AddYears(-1)));
            database.SaveMember(new Member(0, "Ravi Bholah", "ravi@example.mu", "57003344", Tier.Standard, 80, 80, DateTime.Today.AddMonths(-2)));
            return database;
        }

        private static void SaveAccount(FakeUserRepository users, string email, Role role, int? member_id)
        {
            string salt = PasswordHasher.GenerateSalt();
            users.SaveUser(email, PasswordHasher.HashPassword(PASSWORD, salt), salt, role, member_id);
        }

        private static WebApplicationFactory<WebProgram> StartWebApp()
        {
            FakeDatabase database = CinemaWithMembers(out int anya_id);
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

        [TestMethod]
        public async Task Members_Admin_SeesEveryMemberWithTierAndPoints()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            {
                HttpClient client = app.CreateClient();
                await SignIn(client, ADMIN_EMAIL);

                HttpResponseMessage response = await client.GetAsync("/api/admin/members");
                Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
                JsonElement members = await ReadJson(response);
                Assert.AreEqual(2, members.GetArrayLength());

                JsonElement anya = members[0].GetProperty("email").GetString() == MEMBER_EMAIL ? members[0] : members[1];
                Assert.AreEqual("Anya Ramdin", anya.GetProperty("name").GetString());
                Assert.AreEqual("Silver", anya.GetProperty("tier").GetString());
                Assert.AreEqual(640, anya.GetProperty("points").GetInt32());
            }
        }

        // card 453: staff look one member up at the desk, only an admin sees the whole list
        [TestMethod]
        public async Task Members_Staff_IsRefusedWithTheServiceMessage()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            {
                HttpClient client = app.CreateClient();
                await SignIn(client, STAFF_EMAIL);

                HttpResponseMessage response = await client.GetAsync("/api/admin/members");
                Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
                Assert.AreEqual("Only an admin can view all members", (await ReadJson(response)).GetProperty("message").GetString());
            }
        }

        [TestMethod]
        public async Task FindMember_Staff_GetsOneMemberByEmail()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            {
                HttpClient client = app.CreateClient();
                await SignIn(client, STAFF_EMAIL);

                HttpResponseMessage response = await client.GetAsync("/api/admin/members/find?email=" + Uri.EscapeDataString(" ANYA@example.mu "));
                Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
                JsonElement member = await ReadJson(response);
                Assert.AreEqual("Anya Ramdin", member.GetProperty("name").GetString());
                Assert.AreEqual("Silver", member.GetProperty("tier").GetString());
                Assert.AreEqual(640, member.GetProperty("points").GetInt32());
            }
        }

        [TestMethod]
        public async Task FindMember_UnknownEmail_IsNotFound()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            {
                HttpClient client = app.CreateClient();
                await SignIn(client, STAFF_EMAIL);

                HttpResponseMessage response = await client.GetAsync("/api/admin/members/find?email=nobody@example.mu");
                Assert.AreEqual(HttpStatusCode.NotFound, response.StatusCode);
                Assert.AreEqual("no member found with this email", (await ReadJson(response)).GetProperty("message").GetString());
            }
        }

        [TestMethod]
        public async Task Members_Member_IsRefused()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            {
                HttpClient client = app.CreateClient();
                await SignIn(client, MEMBER_EMAIL);

                HttpResponseMessage response = await client.GetAsync("/api/admin/members");
                Assert.AreEqual(HttpStatusCode.Forbidden, response.StatusCode);
            }
        }

        [TestMethod]
        public async Task Members_NotSignedIn_IsAskedToSignIn()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            {
                HttpResponseMessage response = await app.CreateClient().GetAsync("/api/admin/members");
                Assert.AreEqual(HttpStatusCode.Unauthorized, response.StatusCode);
            }
        }

        [TestMethod]
        public async Task TierRules_Staff_GetsTheThreeTiersInOrder()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            {
                HttpClient client = app.CreateClient();
                await SignIn(client, STAFF_EMAIL);

                HttpResponseMessage response = await client.GetAsync("/api/admin/tiers");
                Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
                JsonElement body = await ReadJson(response);
                JsonElement rows = body.GetProperty("rows");
                Assert.AreEqual(3, rows.GetArrayLength());
                Assert.AreEqual("Standard", rows[0].GetProperty("tier").GetString());
                Assert.AreEqual("Gold", rows[2].GetProperty("tier").GetString());
                Assert.AreEqual(LoyaltyService.PointsNeededFor(Tier.Gold), rows[2].GetProperty("fromPoints").GetInt32());
                Assert.AreEqual(TierRuleList.PointsRateText(), body.GetProperty("pointsRate").GetString());
            }
        }

        [TestMethod]
        public async Task CreateStaff_Admin_MakesAnAccountThatCanSignIn()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            {
                HttpClient client = app.CreateClient();
                await SignIn(client, ADMIN_EMAIL);

                HttpResponseMessage response = await client.PostAsJsonAsync("/api/admin/staff",
                    new { email = "counter2@ilecinema.mu", role = "Staff", password = PASSWORD });
                Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);

                HttpClient new_client = app.CreateClient();
                await SignIn(new_client, "counter2@ilecinema.mu");
            }
        }

        [TestMethod]
        public async Task CreateStaff_Staff_GetsTheServiceMessage()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            {
                HttpClient client = app.CreateClient();
                await SignIn(client, STAFF_EMAIL);

                HttpResponseMessage response = await client.PostAsJsonAsync("/api/admin/staff",
                    new { email = "counter2@ilecinema.mu", role = "Staff", password = PASSWORD });
                Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
                Assert.AreEqual("only an admin can create staff accounts", (await ReadJson(response)).GetProperty("message").GetString());
            }
        }

        [TestMethod]
        public async Task ChangeRole_Admin_MakesStaffAnAdmin()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            {
                HttpClient client = app.CreateClient();
                await SignIn(client, ADMIN_EMAIL);

                HttpResponseMessage response = await client.PostAsJsonAsync("/api/admin/role",
                    new { email = STAFF_EMAIL, role = "Admin" });
                Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);

                HttpClient staff_client = app.CreateClient();
                await SignIn(staff_client, STAFF_EMAIL);
                JsonElement me = await ReadJson(await staff_client.GetAsync("/api/account/me"));
                Assert.AreEqual("Admin", me.GetProperty("role").GetString());
            }
        }

        [TestMethod]
        public async Task ChangeRole_OwnAccount_GetsTheServiceMessage()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            {
                HttpClient client = app.CreateClient();
                await SignIn(client, ADMIN_EMAIL);

                HttpResponseMessage response = await client.PostAsJsonAsync("/api/admin/role",
                    new { email = ADMIN_EMAIL, role = "Staff" });
                Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
                Assert.AreEqual("you cannot change your own role", (await ReadJson(response)).GetProperty("message").GetString());
            }
        }

        [TestMethod]
        public async Task ChangeRole_UnknownRole_IsRefused()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            {
                HttpClient client = app.CreateClient();
                await SignIn(client, ADMIN_EMAIL);

                HttpResponseMessage response = await client.PostAsJsonAsync("/api/admin/role",
                    new { email = STAFF_EMAIL, role = "Customer" });
                Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
                Assert.AreEqual("the new role must be staff or admin", (await ReadJson(response)).GetProperty("message").GetString());
            }
        }
    }
}
