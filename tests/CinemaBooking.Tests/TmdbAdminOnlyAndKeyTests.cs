// tests that only the admin may refresh from TMDB, and that the service can be made from the api key itself (card 485, owner: kushal)
using System.Net;
using System.Net.Http;
using System.Threading;
using CinemaBooking.DataStructures;
using CinemaBooking.Models;
using CinemaBooking.Services;
using CinemaBooking.Tests.Fakes;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CinemaBooking.Tests
{
    [TestClass]
    public class TmdbAdminOnlyAndKeyTests
    {
        // a fake handler: remembers the requests and the token, answers with an error, never uses the network
        private class RecordingHandler : HttpMessageHandler
        {
            public int Requests;
            public string Authorization = "";

            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancel)
            {
                Requests++;
                if (Authorization == "")
                {
                    Authorization = request.Headers.Authorization?.ToString() ?? "";
                }

                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.InternalServerError));
            }
        }

        private string _folder = "";

        [TestInitialize]
        public void Prepare()
        {
            _folder = Path.Combine(Path.GetTempPath(), "tmdb-admin-" + Guid.NewGuid().ToString("N"));
        }

        [TestCleanup]
        public void Clean()
        {
            if (Directory.Exists(_folder))
            {
                Directory.Delete(_folder, true);
            }
        }

        private static FilmService EmptyFilmService()
        {
            return new FilmService(new HashTable<int, Film>());
        }

        [TestMethod]
        public async Task Refresh_Staff_IsRefusedAndNothingIsRead()
        {
            int reads = 0;
            TmdbRefreshService service = new TmdbRefreshService(
                (max, cancel) => { reads++; return Task.FromResult(new TmdbResult(true, "ok", new TmdbMovie[0])); },
                (url, cancel) => Task.FromResult<byte[]?>(null),
                new FakeDatabase(), EmptyFilmService(), _folder);

            TmdbRefreshResult result = await service.RefreshAsync(Role.Staff, CancellationToken.None);

            Assert.IsFalse(result.Ok);
            Assert.AreEqual(0, result.Added);
            Assert.AreEqual(0, reads);
            Assert.Contains("only an admin", result.Message);
        }

        [TestMethod]
        [DataRow("")]
        [DataRow("   ")]
        public void CreateFromKey_EmptyKey_ReturnsNull(string api_key)
        {
            Assert.IsNull(TmdbSetup.Create(api_key, new FakeDatabase(), EmptyFilmService(), _folder, new RecordingHandler()));
        }

        [TestMethod]
        public void CreateFromKey_KeyGiven_ReturnsService()
        {
            Assert.IsNotNull(TmdbSetup.Create("abc123", new FakeDatabase(), EmptyFilmService(), _folder, new RecordingHandler()));
        }

        [TestMethod]
        public async Task CreateFromKey_KeyGiven_SendsBearerToken()
        {
            RecordingHandler handler = new RecordingHandler();
            TmdbRefreshService? service = TmdbSetup.Create("abc123", new FakeDatabase(), EmptyFilmService(), _folder, handler);
            Assert.IsNotNull(service);

            TmdbRefreshResult result = await service.RefreshAsync(Role.Admin, CancellationToken.None);

            Assert.AreEqual("Bearer abc123", handler.Authorization);
            Assert.IsFalse(result.Ok);
        }
    }
}