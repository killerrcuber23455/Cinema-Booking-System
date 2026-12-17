// tests for the account controller of the website (card 449): sign up, sign in, who is signed in, sign out (owner: divyesh)
// the rules are the ones the desktop app uses (SignUpInput, LoginInput, AuthService), the controller only passes them on
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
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
    public class WebAccountTests
    {
        private const string DEAD_DATABASE =
            "Server=127.0.0.1,1;Database=CinemaBookingNoDb;User Id=none;Password=none;Connect Timeout=1;TrustServerCertificate=True;";

        private const string GOOD_PASSWORD = "popcorn2026";

        // starts the web app with the in-memory fakes, so no sql server is needed and each test starts empty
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

                builder.ConfigureTestServices(services =>
                {
                    services.AddSingleton<IDatabase>(new FakeDatabase());
                    services.AddSingleton<IUserRepository>(new FakeUserRepository());
                });
            });
        }

        // a full, correct sign up form
        private static object GoodSignUp(string email)
        {
            return new
            {
                name = "Aanya Ramdin",
                email = email,
                phone = "+230 5712 3456",
                password = GOOD_PASSWORD,
                confirmPassword = GOOD_PASSWORD
            };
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
        public async Task SignUp_GoodDetails_SignsTheMemberIn()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            using (HttpClient client = app.CreateClient())
            {
                HttpResponseMessage response = await client.PostAsJsonAsync("/api/account/signup", GoodSignUp("aanya@example.com"));
                Assert.AreEqual(HttpStatusCode.OK, response.StatusCode, "a good sign up should answer 200");

                JsonElement me = await ReadJson(await client.GetAsync("/api/account/me"));
                Assert.IsTrue(me.GetProperty("signedIn").GetBoolean(), "after sign up the member is signed in");
                Assert.AreEqual("Aanya Ramdin", me.GetProperty("name").GetString());
                Assert.AreEqual("Customer", me.GetProperty("role").GetString());
                Assert.AreEqual(0, me.GetProperty("points").GetInt32(), "a new member starts with 0 points");
            }
        }

        [TestMethod]
        public async Task SignUp_EmptyForm_GivesOneMessageUnderEachBox()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            using (HttpClient client = app.CreateClient())
            {
                object empty_form = new { name = "", email = "", phone = "", password = "", confirmPassword = "x" };
                HttpResponseMessage response = await client.PostAsJsonAsync("/api/account/signup", empty_form);
                Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);

                JsonElement boxes = (await ReadJson(response)).GetProperty("boxes");
                Assert.AreNotEqual("", boxes.GetProperty("name").GetString(), "name needs a message");
                Assert.AreNotEqual("", boxes.GetProperty("email").GetString(), "email needs a message");
                Assert.AreNotEqual("", boxes.GetProperty("phone").GetString(), "phone needs a message");
                Assert.AreNotEqual("", boxes.GetProperty("password").GetString(), "password needs a message");
                Assert.AreEqual("passwords do not match", boxes.GetProperty("confirmPassword").GetString());
            }
        }

        [TestMethod]
        public async Task SignUp_EmailAlreadyUsed_IsRefusedWithTheServiceMessage()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            using (HttpClient client = app.CreateClient())
            {
                await client.PostAsJsonAsync("/api/account/signup", GoodSignUp("same@example.com"));
                await client.PostAsync("/api/account/signout", null);

                HttpResponseMessage again = await client.PostAsJsonAsync("/api/account/signup", GoodSignUp("same@example.com"));
                Assert.AreEqual(HttpStatusCode.BadRequest, again.StatusCode);
                Assert.AreEqual("this email is already used", (await ReadJson(again)).GetProperty("message").GetString());
            }
        }

        [TestMethod]
        public async Task SignIn_RightPassword_SignsIn()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            using (HttpClient client = app.CreateClient())
            {
                await client.PostAsJsonAsync("/api/account/signup", GoodSignUp("leo@example.com"));
                await client.PostAsync("/api/account/signout", null);

                HttpResponseMessage response = await client.PostAsJsonAsync("/api/account/signin", new { email = "leo@example.com", password = GOOD_PASSWORD });
                Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);

                JsonElement me = await ReadJson(await client.GetAsync("/api/account/me"));
                Assert.IsTrue(me.GetProperty("signedIn").GetBoolean());
                Assert.AreEqual("Customer", me.GetProperty("role").GetString());
            }
        }

        [TestMethod]
        public async Task SignIn_WrongPassword_IsRefusedWithoutSayingWhichPartIsWrong()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            using (HttpClient client = app.CreateClient())
            {
                await client.PostAsJsonAsync("/api/account/signup", GoodSignUp("mia@example.com"));
                await client.PostAsync("/api/account/signout", null);

                HttpResponseMessage response = await client.PostAsJsonAsync("/api/account/signin", new { email = "mia@example.com", password = "wrongword" });
                Assert.AreEqual(HttpStatusCode.Unauthorized, response.StatusCode);
                Assert.AreEqual("email or password is wrong", (await ReadJson(response)).GetProperty("message").GetString());

                JsonElement me = await ReadJson(await client.GetAsync("/api/account/me"));
                Assert.IsFalse(me.GetProperty("signedIn").GetBoolean(), "a refused sign in must not sign anyone in");
            }
        }

        [TestMethod]
        public async Task SignIn_EmptyBoxes_GivesOneMessageUnderEachBox()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            using (HttpClient client = app.CreateClient())
            {
                HttpResponseMessage response = await client.PostAsJsonAsync("/api/account/signin", new { email = "", password = "" });
                Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);

                JsonElement boxes = (await ReadJson(response)).GetProperty("boxes");
                Assert.AreNotEqual("", boxes.GetProperty("email").GetString());
                Assert.AreEqual("password cannot be empty", boxes.GetProperty("password").GetString());
            }
        }

        [TestMethod]
        public async Task Me_NobodySignedIn_SaysSo()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            using (HttpClient client = app.CreateClient())
            {
                HttpResponseMessage response = await client.GetAsync("/api/account/me");
                Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
                Assert.IsFalse((await ReadJson(response)).GetProperty("signedIn").GetBoolean());
            }
        }

        [TestMethod]
        public async Task SignOut_ThenNobodyIsSignedIn()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            using (HttpClient client = app.CreateClient())
            {
                await client.PostAsJsonAsync("/api/account/signup", GoodSignUp("noah@example.com"));

                HttpResponseMessage response = await client.PostAsync("/api/account/signout", null);
                Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);

                JsonElement me = await ReadJson(await client.GetAsync("/api/account/me"));
                Assert.IsFalse(me.GetProperty("signedIn").GetBoolean());
            }
        }

        [TestMethod]
        public async Task SignInCookie_CannotBeReadByJavaScript()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            using (HttpClient client = app.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false }))
            {
                HttpResponseMessage response = await client.PostAsJsonAsync("/api/account/signup", GoodSignUp("zoe@example.com"));

                Assert.IsTrue(response.Headers.TryGetValues("Set-Cookie", out IEnumerable<string>? cookies), "signing in should set a cookie");
                string cookie = string.Join(";", cookies!).ToLowerInvariant();
                Assert.IsTrue(cookie.Contains("httponly"), "the sign in cookie must be httponly");
                Assert.IsTrue(cookie.Contains("samesite=strict"), "the sign in cookie must not be sent from other sites");
            }
        }

        [TestMethod]
        public async Task Answers_NeverContainThePassword()
        {
            using (WebApplicationFactory<WebProgram> app = StartWebApp())
            using (HttpClient client = app.CreateClient())
            {
                string sign_up = await (await client.PostAsJsonAsync("/api/account/signup", GoodSignUp("ella@example.com"))).Content.ReadAsStringAsync();
                string me = await (await client.GetAsync("/api/account/me")).Content.ReadAsStringAsync();

                Assert.IsFalse(sign_up.Contains(GOOD_PASSWORD), "the sign up answer must not echo the password");
                Assert.IsFalse(me.Contains(GOOD_PASSWORD), "the me answer must not contain the password");
                Assert.IsFalse(me.ToLowerInvariant().Contains("hash"), "the me answer must not contain the password hash");
            }
        }
    }
}
