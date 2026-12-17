// tests for the TMDB client, they use a fake handler and never call the real api (card 485, owner: kushal)
using CinemaBooking.Services;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Net;
using System.Net.Http.Headers;
using System.Text;

namespace CinemaBooking.Tests
{
    [TestClass]
    public class TmdbClientTests
    {
        private const string TOKEN = "secret-token";
        private const string NOW_PLAYING = """{ "page": 1, "results": [ { "id": 101 }, { "id": 102 } ] }""";

        // answers from a function and remembers every request, so no real network is used
        private class FakeHandler : HttpMessageHandler
        {
            private readonly Func<HttpRequestMessage, HttpResponseMessage> _responder;
            public readonly List<string> Urls = new List<string>();
            public readonly List<string> AuthHeaders = new List<string>();

            public FakeHandler(Func<HttpRequestMessage, HttpResponseMessage> responder)
            {
                _responder = responder;
            }

            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellation_token)
            {
                Urls.Add(request.RequestUri!.ToString());
                AuthHeaders.Add(request.Headers.Authorization?.ToString() ?? "");
                return Task.FromResult(_responder(request));
            }
        }

        private readonly List<TimeSpan> _waits = new List<TimeSpan>();

        private Task Wait(TimeSpan span, CancellationToken cancel)
        {
            _waits.Add(span);
            return Task.CompletedTask;
        }

        private static HttpResponseMessage Ok(string body)
        {
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(body, Encoding.UTF8, "application/json") };
        }

        private static HttpResponseMessage TooMany(int? seconds)
        {
            HttpResponseMessage response = new HttpResponseMessage(HttpStatusCode.TooManyRequests);
            if (seconds.HasValue)
            {
                response.Headers.RetryAfter = new RetryConditionHeaderValue(TimeSpan.FromSeconds(seconds.Value));
            }
            return response;
        }

        // the details text of one film, runtime 0 makes it an unusable film
        private static string Detail(int id, string title, int runtime = 120)
        {
            return $$"""
            { "id": {{id}}, "title": "{{title}}", "overview": "A story.", "release_date": "2025-05-01", "runtime": {{runtime}},
              "poster_path": "/p{{id}}.jpg", "genres": [ { "id": 28, "name": "Action" } ] }
            """;
        }

        // a normal TMDB: a list of two films and the details of each
        private static HttpResponseMessage Normal(HttpRequestMessage request)
        {
            string url = request.RequestUri!.ToString();
            if (url.Contains("/3/movie/now_playing")) return Ok(NOW_PLAYING);
            if (url.Contains("/3/movie/101")) return Ok(Detail(101, "Film One"));
            if (url.Contains("/3/movie/102")) return Ok(Detail(102, "Film Two"));
            return new HttpResponseMessage(HttpStatusCode.NotFound);
        }

        private TmdbClient MakeClient(FakeHandler handler, string token = TOKEN)
        {
            return new TmdbClient(handler, token, Wait);
        }

        [TestMethod]
        public async Task GoodResponse_BecomesTheRightFilms()
        {
            FakeHandler handler = new FakeHandler(Normal);

            TmdbResult result = await MakeClient(handler).GetNowPlayingAsync(10, CancellationToken.None);

            Assert.IsTrue(result.Ok);
            Assert.HasCount(2, result.Movies);
            Assert.AreEqual("Film One", result.Movies[0].Title);
            Assert.AreEqual(101, result.Movies[0].TmdbId);
            Assert.AreEqual("Film Two", result.Movies[1].Title);
        }

        [TestMethod]
        public async Task EveryRequest_CarriesTheBearerToken()
        {
            FakeHandler handler = new FakeHandler(Normal);

            await MakeClient(handler).GetNowPlayingAsync(10, CancellationToken.None);

            Assert.HasCount(3, handler.AuthHeaders);
            foreach (string header in handler.AuthHeaders)
            {
                Assert.AreEqual("Bearer " + TOKEN, header);
            }
        }

        [TestMethod]
        public async Task TheListRequest_AsksForLanguagePageAndRegion()
        {
            FakeHandler handler = new FakeHandler(Normal);

            await MakeClient(handler).GetNowPlayingAsync(10, CancellationToken.None);

            Assert.Contains("/3/movie/now_playing", handler.Urls[0]);
            Assert.Contains("language=en-US", handler.Urls[0]);
            Assert.Contains("page=1", handler.Urls[0]);
            Assert.Contains("region=US", handler.Urls[0]);
            Assert.Contains("append_to_response=videos", handler.Urls[1]);
        }

        [TestMethod]
        [DataRow("")]
        [DataRow("   ")]
        public async Task WithNoKey_NoRequestIsMadeAndNothingIsRead(string token)
        {
            FakeHandler handler = new FakeHandler(Normal);

            TmdbResult result = await MakeClient(handler, token).GetNowPlayingAsync(10, CancellationToken.None);

            Assert.IsFalse(result.Ok);
            Assert.IsEmpty(result.Movies);
            Assert.IsEmpty(handler.Urls);
        }
        [TestMethod]
        public async Task AListThatFails_ChangesNothing()
        {
            FakeHandler handler = new FakeHandler(request => new HttpResponseMessage(HttpStatusCode.InternalServerError));

            TmdbResult result = await MakeClient(handler).GetNowPlayingAsync(10, CancellationToken.None);

            Assert.IsFalse(result.Ok);
            Assert.IsEmpty(result.Movies);
        }

        [TestMethod]
        public async Task TextThatIsNotJson_ChangesNothing()
        {
            FakeHandler handler = new FakeHandler(request => Ok("this is not json"));

            TmdbResult result = await MakeClient(handler).GetNowPlayingAsync(10, CancellationToken.None);

            Assert.IsFalse(result.Ok);
            Assert.IsEmpty(result.Movies);
        }

        [TestMethod]
        public async Task ADetailsRequestThatFails_ChangesNothing()
        {
            FakeHandler handler = new FakeHandler(request =>
                request.RequestUri!.ToString().Contains("/3/movie/102") ? new HttpResponseMessage(HttpStatusCode.InternalServerError) : Normal(request));

            TmdbResult result = await MakeClient(handler).GetNowPlayingAsync(10, CancellationToken.None);

            Assert.IsFalse(result.Ok);
            Assert.IsEmpty(result.Movies);
        }

        [TestMethod]
        public async Task AFilmThatIsNotUsable_IsSkippedAndTheOthersStay()
        {
            FakeHandler handler = new FakeHandler(request =>
                request.RequestUri!.ToString().Contains("/3/movie/102") ? Ok(Detail(102, "Film Two", 0)) : Normal(request));

            TmdbResult result = await MakeClient(handler).GetNowPlayingAsync(10, CancellationToken.None);

            Assert.IsTrue(result.Ok);
            Assert.HasCount(1, result.Movies);
            Assert.AreEqual("Film One", result.Movies[0].Title);
        }

        [TestMethod]
        public async Task Max_FilmsLimitsHowManyDetailsAreAsked()
        {
            FakeHandler handler = new FakeHandler(Normal);

            TmdbResult result = await MakeClient(handler).GetNowPlayingAsync(1, CancellationToken.None);

            Assert.HasCount(1, result.Movies);
            Assert.HasCount(2, handler.Urls);
        }

        [TestMethod]
        public async Task A429_WaitsTheRetryAfterTimeAndThenSucceeds()
        {
            int calls = 0;
            FakeHandler handler = new FakeHandler(request => { calls++; return calls == 1 ? TooMany(3) : Normal(request); });

            TmdbResult result = await MakeClient(handler).GetNowPlayingAsync(10, CancellationToken.None);

            Assert.IsTrue(result.Ok);
            Assert.HasCount(2, result.Movies);
            Assert.HasCount(1, _waits);
            Assert.AreEqual(TimeSpan.FromSeconds(3), _waits[0]);
        }

        [TestMethod]
        public async Task A429_ThatKeepsComing_IsTriedOnceMoreAndNeverInALoop()
        {
            FakeHandler handler = new FakeHandler(request => TooMany(3));

            TmdbResult result = await MakeClient(handler).GetNowPlayingAsync(10, CancellationToken.None);

            Assert.IsFalse(result.Ok);
            Assert.IsEmpty(result.Movies);
            Assert.HasCount(1, _waits);
            Assert.HasCount(2, handler.Urls);
        }

        [TestMethod]
        public async Task A429WithoutRetryAfter_WaitsFiveSeconds()
        {
            int calls = 0;
            FakeHandler handler = new FakeHandler(request => { calls++; return calls == 1 ? TooMany(null) : Normal(request); });

            await MakeClient(handler).GetNowPlayingAsync(10, CancellationToken.None);

            Assert.AreEqual(TimeSpan.FromSeconds(5), _waits[0]);
        }

        [TestMethod]
        public async Task A429WithAHugeRetryAfter_IsCutToOneMinute()
        {
            int calls = 0;
            FakeHandler handler = new FakeHandler(request => { calls++; return calls == 1 ? TooMany(9999) : Normal(request); });

            await MakeClient(handler).GetNowPlayingAsync(10, CancellationToken.None);

            Assert.AreEqual(TimeSpan.FromSeconds(60), _waits[0]);
        }

        [TestMethod]
        public async Task ACancelledRefresh_StopsAndChangesNothing()
        {
            FakeHandler handler = new FakeHandler(Normal);
            CancellationTokenSource source = new CancellationTokenSource();
            source.Cancel();

            TmdbResult result = await MakeClient(handler).GetNowPlayingAsync(10, source.Token);

            Assert.IsFalse(result.Ok);
            Assert.IsEmpty(result.Movies);
            Assert.IsEmpty(handler.Urls);
        }
    }
}