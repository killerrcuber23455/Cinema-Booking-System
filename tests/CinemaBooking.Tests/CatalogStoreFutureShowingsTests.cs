// tests that the catalog store loads only future showings at start, using the time of its own clock (owner: shankar)
using CinemaBooking.DataStructures;
using CinemaBooking.Models;
using CinemaBooking.Services;
using CinemaBooking.Tests.Fakes;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CinemaBooking.Tests
{
    [TestClass]
    public class CatalogStoreFutureShowingsTests
    {
        // a fixed time for the store's clock, so no test depends on the real time
        private static readonly DateTime CLOCK_TIME = new DateTime(2026, 12, 10, 12, 0, 0);

        private FutureShowingsFakeDatabase _database = null!;
        private ShowingTable _showings = null!;
        private CatalogStore _store = null!;

        [TestInitialize]
        public void Setup()
        {
            _database = new FutureShowingsFakeDatabase();
            HashTable<int, Film> films = new HashTable<int, Film>();
            _showings = new ShowingTable();
            _store = new CatalogStore(_database, films, _showings, new FilmService(films), () => CLOCK_TIME);
            _database.SaveFilm(new Film(1, "Test Film", "Drama", 2024, 100, 12, "x", "x.jpg"));
        }

        private void SaveShowingOrFail(int id, int screen_id, DateTime starts_at)
        {
            bool is_saved = _database.SaveShowing(new Showing(id, 1, screen_id, starts_at, 8.50m, new SeatGrid(8, 12)));
            Assert.IsTrue(is_saved, "the test showing" + id + "could not be saved");
        }

        [TestMethod]
        public void LoadAll_PastShowing_IsNotLoaded()
        {
            SaveShowingOrFail(10, 1, CLOCK_TIME.AddDays(-9));

            _store.LoadAll(out _);

            Assert.AreEqual(0, _showings.Count, "showings loaded at start: " + _showings.Count);
        }

        [TestMethod]
        public void LoadAll_FutureShowing_IsLoaded()
        {
            SaveShowingOrFail(11, 1, CLOCK_TIME.AddDays(1));

            bool is_loaded = _store.LoadAll(out string message);

            Assert.IsTrue(is_loaded, message);
            Assert.IsNotNull(_showings.FindShowing(11));
        }

        [TestMethod]
        public void LoadAll_AskedForShowings_GivesTheTimeOfItsOwnClock()
        {
            _store.LoadAll(out _);

            Assert.AreEqual(CLOCK_TIME, _database.LastFromTime);
        }

        [TestMethod]
        public void FindShowing_PastShowing_IsFoundEvenThoughItWasNotLoadedAtStart()
        {
            // the showing is only in the database, the table is empty, as it is after the start-up load stops loading old showings
            DateTime starts_at = CLOCK_TIME.AddDays(-9);
            SaveShowingOrFail(1, 1, starts_at);

            Showing? found = _store.FindShowing(1);

            Assert.IsNotNull(found, "the booking card of a past showing needs its film and time");
            Assert.AreEqual(1, found.FilmId);
            Assert.AreEqual(starts_at, found.StartsAt);
        }

        [TestMethod]
        public void FindShowing_LoadedShowing_GivesTheSameShowingTheTableHolds()
        {
            SaveShowingOrFail(1, 1, CLOCK_TIME.AddDays(1));
            _store.LoadAll(out _);

            Assert.AreSame(_showings.FindShowing(1), _store.FindShowing(1));
        }

        [TestMethod]
        public void FindShowing_IdThatExistsNowhere_GivesNull()
        {
            _store.LoadAll(out _);

            Assert.IsNull(_store.FindShowing(999));
        }

    }
}
