// tests for the poster search of the TMDB refresh (card 456, owner: divyesh)
// a film without a poster picture, like a seeded film, gets the poster of the film on TMDB with the same title and year
using CinemaBooking.DataStructures;
using CinemaBooking.Models;
using CinemaBooking.Services;
using CinemaBooking.Tests.Fakes;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CinemaBooking.Tests
{
    [TestClass]
    public class TmdbPosterSearchTests
    {
        private readonly HashTable<int, Film> _films = new HashTable<int, Film>();
        private readonly FakeDatabase _database = new FakeDatabase();
        private readonly List<string> _searches = new List<string>();
        private FilmService _film_service = null!;
        private string _folder = "";
        private TmdbPosterHit? _hit = new TmdbPosterHit(11, "/starwars.jpg");
        private byte[]? _picture = new byte[] { 1, 2, 3 };

        [TestInitialize]
        public void Prepare()
        {
            _folder = Path.Combine(Path.GetTempPath(), "cinema-posters-" + Guid.NewGuid());
        }

        [TestCleanup]
        public void Clean()
        {
            if (Directory.Exists(_folder))
            {
                Directory.Delete(_folder, true);
            }
        }

        // one seeded film (id 1, poster file star.jpg that is not in the folder) and a refresh that adds nothing
        private TmdbRefreshService MakeService(bool with_search = true)
        {
            Film seeded = new Film(1, "Star Wars", "Sci-Fi", 1977, 121, 12, "a film", "star.jpg");
            _films.Add(1, seeded);
            _database.AddFilm(seeded);
            _film_service = new FilmService(_films);

            Func<string, int, CancellationToken, Task<TmdbPosterHit?>>? find = null;
            if (with_search)
            {
                find = (title, year, cancel) => { _searches.Add(title + "|" + year); return Task.FromResult(_hit); };
            }
            return new TmdbRefreshService(
                (max, cancel) => Task.FromResult(new TmdbResult(true, "ok", new TmdbMovie[0])),
                (url, cancel) => Task.FromResult(_picture),
                _database, _film_service, _folder, find);
        }

        private HashTable<int, Film> InSql()
        {
            HashTable<int, Film> saved = new HashTable<int, Film>();
            _database.LoadFilms(saved);
            return saved;
        }

        [TestMethod]
        public async Task Refresh_FilmWithAMissingPosterPicture_GetsThePosterFromTmdb()
        {
            TmdbRefreshService service = MakeService();

            TmdbRefreshResult result = await service.RefreshAsync(Role.Admin, CancellationToken.None);

            Assert.IsTrue(result.Ok);
            Assert.AreEqual("tmdb-11.jpg", _film_service.FindById(1)!.PosterFile, "memory has the new poster");
            Assert.AreEqual("tmdb-11.jpg", InSql().Find(1)!.PosterFile, "SQL has the new poster");
            Assert.IsTrue(File.Exists(Path.Combine(_folder, "tmdb-11.jpg")), "the picture is saved");
            CollectionAssert.Contains(_searches, "Star Wars|1977");
            StringAssert.Contains(result.Message, "1 posters found");
        }

        [TestMethod]
        public async Task Refresh_PosterSearch_KeepsTheRestOfTheFilmAndLeavesTheTmdbIdEmpty()
        {
            TmdbRefreshService service = MakeService();

            await service.RefreshAsync(Role.Admin, CancellationToken.None);

            Film film = InSql().Find(1)!;
            Assert.AreEqual("tmdb-11.jpg", film.PosterFile);
            Assert.AreEqual("Star Wars", film.Title);
            Assert.AreEqual("Sci-Fi", film.Genre);
            Assert.AreEqual(1977, film.Year);
            Assert.AreEqual(121, film.DurationMinutes);
            Assert.AreEqual("a film", film.Description);
            Assert.IsNull(film.TmdbId, "a seeded film is not linked to TMDB by a poster search");
        }

        [TestMethod]
        public async Task Refresh_FilmWhosePosterPictureIsThere_IsNotSearched()
        {
            Directory.CreateDirectory(_folder);
            File.WriteAllBytes(Path.Combine(_folder, "star.jpg"), new byte[] { 9 });
            TmdbRefreshService service = MakeService();

            await service.RefreshAsync(Role.Admin, CancellationToken.None);

            Assert.AreEqual(0, _searches.Count);
            Assert.AreEqual("star.jpg", _film_service.FindById(1)!.PosterFile);
        }

        [TestMethod]
        public async Task Refresh_NothingFoundOnTmdb_ChangesNothing()
        {
            _hit = null;
            TmdbRefreshService service = MakeService();

            TmdbRefreshResult result = await service.RefreshAsync(Role.Admin, CancellationToken.None);

            Assert.IsTrue(result.Ok);
            Assert.AreEqual("star.jpg", _film_service.FindById(1)!.PosterFile);
            Assert.AreEqual("star.jpg", InSql().Find(1)!.PosterFile);
            Assert.IsFalse(result.Message.Contains("posters found"));
        }

        [TestMethod]
        public async Task Refresh_PictureDownloadFails_ChangesNothing()
        {
            _picture = null;
            TmdbRefreshService service = MakeService();

            await service.RefreshAsync(Role.Admin, CancellationToken.None);

            Assert.AreEqual("star.jpg", _film_service.FindById(1)!.PosterFile);
            Assert.AreEqual("star.jpg", InSql().Find(1)!.PosterFile);
        }

        [TestMethod]
        public async Task Refresh_SqlSaysNo_MemoryKeepsTheOldPoster()
        {
            TmdbRefreshService service = MakeService();
            _database.FilmUpdateFails = true;

            await service.RefreshAsync(Role.Admin, CancellationToken.None);

            Assert.AreEqual("star.jpg", _film_service.FindById(1)!.PosterFile, "memory only changes when SQL has the change");
        }

        [TestMethod]
        public async Task Refresh_WithoutASearchFunction_LeavesTheFilmsAsTheyAre()
        {
            TmdbRefreshService service = MakeService(false);

            TmdbRefreshResult result = await service.RefreshAsync(Role.Admin, CancellationToken.None);

            Assert.IsTrue(result.Ok);
            Assert.AreEqual("star.jpg", _film_service.FindById(1)!.PosterFile);
        }

        // ---------- reading the TMDB search answer ----------

        private const string ANSWER = "{\"results\":["
            + "{\"id\":5,\"title\":\"Star Wars Holiday\",\"release_date\":\"1978-11-17\",\"poster_path\":\"/holiday.jpg\"},"
            + "{\"id\":11,\"title\":\"star wars\",\"release_date\":\"1977-05-25\",\"poster_path\":\"/starwars.jpg\"},"
            + "{\"id\":12,\"title\":\"Star Wars\",\"release_date\":\"1977-05-25\",\"poster_path\":\"/second.jpg\"}]}";

        [TestMethod]
        public void TryReadPosterHit_TakesTheFirstResultWithTheSameTitleAndYear()
        {
            bool found = TmdbMapper.TryReadPosterHit(ANSWER, "Star Wars", 1977, out TmdbPosterHit hit);

            Assert.IsTrue(found);
            Assert.AreEqual(11, hit.TmdbId);
            Assert.AreEqual("/starwars.jpg", hit.PosterPath);
        }

        [TestMethod]
        public void TryReadPosterHit_WrongYear_FindsNothing()
        {
            Assert.IsFalse(TmdbMapper.TryReadPosterHit(ANSWER, "Star Wars", 1980, out _));
        }

        [TestMethod]
        public void TryReadPosterHit_ResultWithoutAPoster_IsSkipped()
        {
            string answer = "{\"results\":[{\"id\":1,\"title\":\"Star Wars\",\"release_date\":\"1977-05-25\",\"poster_path\":null}]}";

            Assert.IsFalse(TmdbMapper.TryReadPosterHit(answer, "Star Wars", 1977, out _));
        }

        [TestMethod]
        public void TryReadPosterHit_BadJsonOrEmptyText_FindsNothing()
        {
            Assert.IsFalse(TmdbMapper.TryReadPosterHit("not json", "Star Wars", 1977, out _));
            Assert.IsFalse(TmdbMapper.TryReadPosterHit("", "Star Wars", 1977, out _));
            Assert.IsFalse(TmdbMapper.TryReadPosterHit("{\"results\":5}", "Star Wars", 1977, out _));
        }
    }
}
