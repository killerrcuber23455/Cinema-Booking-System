// tests for TmdbSetup: the key from appsettings.json makes the real refresh service, no key makes nothing (card 485, owner: kushal)
using System.Net;
using System.Net.Http;
using System.Threading;
using CinemaBooking.Data;
using CinemaBooking.DataStructures;
using CinemaBooking.Models;
using CinemaBooking.Services;
using CinemaBooking.Tests.Fakes;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CinemaBooking.Tests
{
    [TestClass]
    public class TmdbSetupTests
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
            _folder = Path.Combine(Path.GetTempPath(), "tmdb-setup-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_folder);
        }

        [TestCleanup]
        public void Clean()
        {
            if (Directory.Exists(_folder))
            {
                Directory.Delete(_folder, true);
            }
        }

        private AppConfig ConfigWith(string json)
        {
            string file_path = Path.Combine(_folder, "appsettings.json");
            File.WriteAllText(file_path, json);
            return new AppConfig(file_path);
        }

        private TmdbRefreshService? Make(AppConfig config, RecordingHandler handler)
        {
            FilmService film_service = new FilmService(new HashTable<int, Film>());
            return TmdbSetup.Create(config, new FakeDatabase(), film_service, Path.Combine(_folder, "posters"), handler);
        }

        [TestMethod]
        public void Create_KeyPresent_ReturnsService()
        {
            Assert.IsNotNull(Make(ConfigWith("{ \"Tmdb\": { \"ApiKey\": \"abc123\" } }"), new RecordingHandler()));
        }

        [TestMethod]
        public void Create_NoTmdbSection_ReturnsNull()
        {
            Assert.IsNull(Make(ConfigWith("{ \"DataAccess\": \"Ado\" }"), new RecordingHandler()));
        }

        [TestMethod]
        public void Create_BlankKey_ReturnsNull()
        {
            Assert.IsNull(Make(ConfigWith("{ \"Tmdb\": { \"ApiKey\": \"  \" } }"), new RecordingHandler()));
        }

        [TestMethod]
        public void Create_FileMissing_ReturnsNull()
        {
            AppConfig missing = new AppConfig(Path.Combine(_folder, "no-such-file.json"));
            Assert.IsNull(Make(missing, new RecordingHandler()));
        }

        [TestMethod]
        public async Task Create_KeyPresent_SendsBearerTokenAndAnErrorAddsNothing()
        {
            RecordingHandler handler = new RecordingHandler();
            TmdbRefreshService? service = Make(ConfigWith("{ \"Tmdb\": { \"ApiKey\": \"abc123\" } }"), handler);
            Assert.IsNotNull(service);

            TmdbRefreshResult result = await service.RefreshAsync(Role.Admin, CancellationToken.None);

            Assert.AreEqual("Bearer abc123", handler.Authorization);
            Assert.IsFalse(result.Ok);
            Assert.AreEqual(0, result.Added);
        }

        [TestMethod]
        public async Task Create_KeyPresent_CustomerIsRefusedWithoutAnyRequest()
        {
            RecordingHandler handler = new RecordingHandler();
            TmdbRefreshService? service = Make(ConfigWith("{ \"Tmdb\": { \"ApiKey\": \"abc123\" } }"), handler);
            Assert.IsNotNull(service);

            TmdbRefreshResult result = await service.RefreshAsync(Role.Customer, CancellationToken.None);

            Assert.IsFalse(result.Ok);
            Assert.AreEqual(0, handler.Requests);
        }
    }
}