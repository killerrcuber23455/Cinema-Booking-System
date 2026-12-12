// tests that the refresh from TMDB matches films by tmdb_id first and by title and year only when the film has no tmdb_id (card 485, owner: kushal)
using CinemaBooking.DataStructures;
using CinemaBooking.Models;
using CinemaBooking.Services;
using CinemaBooking.Tests.Fakes;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CinemaBooking.Tests
{
    [TestClass]
    public class TmdbRefreshTmdbIdTests
    {
        private const string TRAILER = "https://www.youtube.com/watch?v=abcdefghijk";

        private FilmService _film_service = null!;
        private string _folder = "";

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

        private static TmdbMovie Movie(int tmdb_id, string title, int year)
        {
            return new TmdbMovie(tmdb_id, title, "Action", year, 120, 12, "A story.", "/p" + tmdb_id + ".jpg", TRAILER);
        }

        private static Film Seeded(int id, string title, int year, int? tmdb_id)
        {
            Film film = new Film(id, title, "Drama", year, 100, 12, "a film", "seed.jpg");
            film.TmdbId = tmdb_id;
            return film;
        }

        // the service with the given films already there and the fake reading and download
        private TmdbRefreshService MakeService(Film[] seeded, params TmdbMovie[] movies)
        {
            HashTable<int, Film> films = new HashTable<int, Film>();
            FakeDatabase database = new FakeDatabase();
            for (int index = 0; index < seeded.Length; index++)
            {
                films.Add(seeded[index].Id, seeded[index]);
                database.AddFilm(seeded[index]);
            }

            _film_service = new FilmService(films);
            TmdbResult answer = new TmdbResult(true, "ok", movies);

            return new TmdbRefreshService(
                (max, cancel) => Task.FromResult(answer),
                (url, cancel) => Task.FromResult<byte[]?>(new byte[] { 1, 2, 3 }),
                database, _film_service, _folder);
        }

        private Film? FindByTitle(string title)
        {
            Film[] films = _film_service.SortFilms("title");
            for (int index = 0; index < films.Length; index++)
            {
                if (films[index].Title == title)
                {
                    return films[index];
                }
            }

            return null;
        }

        [TestMethod]
        public async Task Refresh_NewFilm_KeepsTheTmdbId()
        {
            TmdbRefreshService service = MakeService(new Film[0], Movie(603, "The Matrix", 1999));

            TmdbRefreshResult result = await service.RefreshAsync(Role.Admin, CancellationToken.None);

            Assert.AreEqual(1, result.Added);
            Assert.AreEqual(603, FindByTitle("The Matrix")!.TmdbId);
        }

        [TestMethod]
        public async Task Refresh_SameTmdbIdWithAnotherTitle_IsSkipped()
        {
            TmdbRefreshService service = MakeService(new Film[] { Seeded(1, "Old Name", 1999, 603) }, Movie(603, "The Matrix", 2025));

            TmdbRefreshResult result = await service.RefreshAsync(Role.Admin, CancellationToken.None);

            Assert.AreEqual(0, result.Added);
            Assert.Contains("1 already there", result.Message);
        }

        [TestMethod]
        public async Task Refresh_SameTitleAndYearWhenTheFilmHasNoTmdbId_IsSkipped()
        {
            TmdbRefreshService service = MakeService(new Film[] { Seeded(1, "Star Wars", 1977, null) }, Movie(11, "Star Wars", 1977));

            TmdbRefreshResult result = await service.RefreshAsync(Role.Admin, CancellationToken.None);

            Assert.AreEqual(0, result.Added);
        }

        [TestMethod]
        public async Task Refresh_SameTitleAndYearButAnotherTmdbId_IsAdded()
        {
            TmdbRefreshService service = MakeService(new Film[] { Seeded(1, "Dune", 2021, 1) }, Movie(2, "Dune", 2021));

            TmdbRefreshResult result = await service.RefreshAsync(Role.Admin, CancellationToken.None);

            Assert.AreEqual(1, result.Added);
        }

        [TestMethod]
        public async Task Refresh_RunTwice_TheSecondRunAddsNothing()
        {
            TmdbRefreshService service = MakeService(new Film[0], Movie(603, "The Matrix", 1999));

            TmdbRefreshResult first = await service.RefreshAsync(Role.Admin, CancellationToken.None);
            TmdbRefreshResult second = await service.RefreshAsync(Role.Admin, CancellationToken.None);

            Assert.AreEqual(1, first.Added);
            Assert.AreEqual(0, second.Added);
        }
    }
}