// the member list under the staff desk's find box on the website (card 453) (owner: divyesh)
// the matches come from MemberService, the controller only sends the name, email and tier of each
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
    public class WebMemberSearchTests
    {
        private const string DEAD_DATABASE =
            "Server=127.0.0.1,1;Database=CinemaBookingNoDb;User Id=none;Password=none;Connect Timeout=1;TrustServerCertificate=True;";

        private const string PASSWORD = "counter2026";
        private const string STAFF_EMAIL = "staff@ilecinema.mu";
        private const string MEMBER_EMAIL = "salman@gmail.com";

        private static WebApplicationFactory<WebProgram> StartWebApp()
        {
            FakeDatabase database = new FakeDatabase();
            DateTime joined = new DateTime(2026, 1, 10);
            int salman_id = database.SaveMember(new Member(0, "Salman Joomun", MEMBER_EMAIL, "57001111", Tier.Standard, 0, 0, joined));
            database.SaveMember(new Member(0, "Sally Ah-Kee", "sally@example.mu", "57003333", Tier.Gold, 900, 2400, joined));
            database.SaveMember(new Member(0, "Anya Ramdin", "anya@example.mu", "57002222", Tier.Silver, 640, 1200, joined));

            FakeUserRepository users = new FakeUserRepository();
            SaveAccount(users, STAFF_EMAIL, Role.Staff, null);
            SaveAccount(users, MEMBER_EMAIL, Role.Customer, salman_id);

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

        [TestMethod]
        public async Task Search_Staff_ListsTheMatchingMembers()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            {
                HttpClient client = app.CreateClient();
                await SignIn(client, STAFF_EMAIL);

                HttpResponseMessage response = await client.GetAsync("/api/admin/members/search?text=sal");
                Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
                JsonElement list = await ReadJson(response);

                Assert.AreEqual(2, list.GetArrayLength());
                Assert.AreEqual("Sally Ah-Kee", list[0].GetProperty("name").GetString());
                Assert.AreEqual("sally@example.mu", list[0].GetProperty("email").GetString());
                Assert.AreEqual("Gold", list[0].GetProperty("tier").GetString());
                Assert.AreEqual("Salman Joomun", list[1].GetProperty("name").GetString());
            }
        }

        [TestMethod]
        public async Task Search_SendsOnlyNameEmailAndTier()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            {
                HttpClient client = app.CreateClient();
                await SignIn(client, STAFF_EMAIL);

                string body = await (await client.GetAsync("/api/admin/members/search?text=sal")).Content.ReadAsStringAsync();
                StringAssert.Contains(body, "Salman");
                Assert.IsFalse(body.Contains("57001111"), "the phone number stays on the server");
                Assert.IsFalse(body.Contains("points"), "points show only on the member's card");
            }
        }

        [TestMethod]
        public async Task Search_Member_IsForbidden()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            {
                HttpClient client = app.CreateClient();
                await SignIn(client, MEMBER_EMAIL);

                HttpResponseMessage response = await client.GetAsync("/api/admin/members/search?text=sal");
                Assert.AreEqual(HttpStatusCode.Forbidden, response.StatusCode);
            }
        }

        [TestMethod]
        public async Task AdminScript_ShowsTheListWhileTyping()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            {
                string script = await (await app.CreateClient().GetAsync("/js/admin.js")).Content.ReadAsStringAsync();
                StringAssert.Contains(script, "/api/admin/members/search");
                StringAssert.Contains(script, "role\", \"listbox\"");
            }
        }
    }
}
