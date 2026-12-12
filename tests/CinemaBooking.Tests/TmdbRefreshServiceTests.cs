// tests for the refresh of films from TMDB, they use fakes and never call the network (card 485, owner: kushal)
using CinemaBooking.DataStructures;
using CinemaBooking.Models;
using CinemaBooking.Services;
using CinemaBooking.Tests.Fakes;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CinemaBooking.Tests
{
    [TestClass]
    public class TmdbRefreshServiceTests
    {
        private const string TRAILER = "https://www.youtube.com/watch?v=abcdefghijk";

        private readonly HashTable<int, Film> _films = new HashTable<int, Film>();
        private readonly FakeDatabase _database = new FakeDatabase();
        private readonly List<string> _downloads = new List<string>();
        private FilmService _film_service = null!;
        private string _folder = "";
        private int _reads;
        private TmdbResult _answer = new TmdbResult(true, "ok", new TmdbMovie[0]);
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

        private static TmdbMovie Movie(int tmdb_id, string title, int year = 2025)
        {
            return new TmdbMovie(tmdb_id, title, "Action", year, 120, 12, "A story.", "/p" + tmdb_id + ".jpg", TRAILER);
        }

        // one seeded film (id 1) and the service with the fake reading and the fake download
        private TmdbRefreshService MakeService(params TmdbMovie[] movies)
        {
            Film seeded = new Film(1, "Star Wars", "Sci-Fi", 1977, 121, 12, "a film", "star.jpg");
            _films.Add(1, seeded);
            _database.AddFilm(seeded);
            _film_service = new FilmService(_films);
            _answer = new TmdbResult(true, "ok", movies);

            return new TmdbRefreshService(
                (max, cancel) => { _reads++; return Task.FromResult(_answer); },
                (url, cancel) => { _downloads.Add(url); return Task.FromResult(_picture); },
                _database, _film_service, _folder);
        }

        // the films that SQL really holds
        private HashTable<int, Film> InSql()
        {
            HashTable<int, Film> saved = new HashTable<int, Film>();
            _database.LoadFilms(saved);
            return saved;
        }

        [TestMethod]
        public async Task Refresh_AddsTheNewFilmsToSqlAndToMemory()
        {
            TmdbRefreshService service = MakeService(Movie(101, "Film One"), Movie(102, "Film Two"));

            TmdbRefreshResult result = await service.RefreshAsync(Role.Admin, CancellationToken.None);

            Assert.IsTrue(result.Ok);
            Assert.AreEqual(2, result.Added);
            Film? film = _film_service.FindById(2);
            Assert.IsNotNull(film);
            Assert.AreEqual("Film One", film.Title);
            Assert.AreEqual("Action", film.Genre);
            Assert.AreEqual(2025, film.Year);
            Assert.AreEqual(TRAILER, film.TrailerUrl);
            Assert.IsNotNull(_film_service.FindById(3));
            Assert.IsNotNull(InSql().Find(2));
            Assert.IsNotNull(InSql().Find(3));
        }

        [TestMethod]
        public async Task Refresh_KeepsTheSeededFilms()
        {
            TmdbRefreshService service = MakeService(Movie(101, "Film One"));

            await service.RefreshAsync(Role.Admin, CancellationToken.None);

            Assert.AreEqual("Star Wars", _film_service.FindById(1)!.Title);
            Assert.IsNotNull(InSql().Find(1));
        }

        [TestMethod]
        [DataRow("Star Wars", 1977)]
        [DataRow("STAR WARS", 1977)]
        public async Task Refresh_AFilmThatIsAlreadyThere_IsSkipped(string title, int year)
        {
            TmdbRefreshService service = MakeService(Movie(101, title, year));

            TmdbRefreshResult result = await service.RefreshAsync(Role.Admin, CancellationToken.None);

            Assert.IsTrue(result.Ok);
            Assert.AreEqual(0, result.Added);
            Assert.Contains("1 already there", result.Message);
            Assert.IsNull(_film_service.FindById(2));
        }

        [TestMethod]
        public async Task Refresh_DownloadsEachPosterIntoThePostersFolder()
        {
            TmdbRefreshService service = MakeService(Movie(101, "Film One"));

            await service.RefreshAsync(Role.Admin, CancellationToken.None);

            Assert.HasCount(1, _downloads);
            Assert.AreEqual("https://image.tmdb.org/t/p/w500/p101.jpg", _downloads[0]);
            Assert.AreEqual("tmdb-101.jpg", _film_service.FindById(2)!.PosterFile);
            Assert.IsTrue(File.Exists(Path.Combine(_folder, "tmdb-101.jpg")));
            CollectionAssert.AreEqual(new byte[] { 1, 2, 3 }, File.ReadAllBytes(Path.Combine(_folder, "tmdb-101.jpg")));
        }

        [TestMethod]
        public async Task Refresh_WhenThePosterDownloadFails_TheFilmIsStillAddedWithoutAPoster()
        {
            TmdbRefreshService service = MakeService(Movie(101, "Film One"));
            _picture = null;

            TmdbRefreshResult result = await service.RefreshAsync(Role.Admin, CancellationToken.None);

            Assert.AreEqual(1, result.Added);
            Assert.AreEqual("", _film_service.FindById(2)!.PosterFile);
        }
        [TestMethod]
        public async Task Refresh_WhenTmdbFails_NothingChanges()
        {
            TmdbRefreshService service = MakeService(Movie(101, "Film One"));
            _answer = new TmdbResult(false, "TMDB could not be reached", new TmdbMovie[0]);

            TmdbRefreshResult result = await service.RefreshAsync(Role.Admin, CancellationToken.None);

            Assert.IsFalse(result.Ok);
            Assert.AreEqual("TMDB could not be reached", result.Message);
            Assert.AreEqual(0, result.Added);
            Assert.IsEmpty(_downloads);
            Assert.IsNull(_film_service.FindById(2));
            Assert.IsNull(InSql().Find(2));
        }

        [TestMethod]
        public async Task Refresh_WithNoKey_TheSeededFilmsStillShow()
        {
            TmdbRefreshService service = MakeService();
            _answer = new TmdbResult(false, "no TMDB key is set, the seeded films stay", new TmdbMovie[0]);

            TmdbRefreshResult result = await service.RefreshAsync(Role.Staff, CancellationToken.None);

            Assert.IsFalse(result.Ok);
            Assert.IsNotNull(_film_service.FindById(1));
            Assert.IsNotNull(InSql().Find(1));
        }

        [TestMethod]
        [DataRow(Role.Guest, false)]
        [DataRow(Role.Customer, false)]
        [DataRow(Role.Staff, true)]
        [DataRow(Role.Admin, true)]
        public async Task Refresh_IsOnlyForStaffAndAdmin(Role role, bool allowed)
        {
            TmdbRefreshService service = MakeService(Movie(101, "Film One"));

            TmdbRefreshResult result = await service.RefreshAsync(role, CancellationToken.None);

            Assert.AreEqual(allowed, result.Ok);
            Assert.AreEqual(allowed ? 1 : 0, _reads);
            Assert.AreEqual(allowed, _film_service.FindById(2) != null);
            if (!allowed)
            {
                Assert.Contains("only staff or an admin", result.Message);
            }
        }

        [TestMethod]
        public async Task Refresh_ThatIsCancelled_AddsNothing()
        {
            TmdbRefreshService service = MakeService(Movie(101, "Film One"));
            CancellationTokenSource source = new CancellationTokenSource();
            source.Cancel();

            TmdbRefreshResult result = await service.RefreshAsync(Role.Admin, source.Token);

            Assert.IsFalse(result.Ok);
            Assert.AreEqual(0, result.Added);
            Assert.IsNull(_film_service.FindById(2));
        }

        [TestMethod]
        public async Task Refresh_GivesTheNextFreeIdAfterTheBiggestOne()
        {
            TmdbRefreshService service = MakeService(Movie(101, "Film One"));
            Film big = new Film(40, "Big Id Film", "Drama", 2001, 100, 12, "a film", "");
            _films.Add(40, big);
            _database.AddFilm(big);

            await service.RefreshAsync(Role.Admin, CancellationToken.None);

            Assert.AreEqual("Film One", _film_service.FindById(41)!.Title);
        }
    }
}