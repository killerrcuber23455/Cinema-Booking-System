// BUG-18: the id for a new showing must come after every showing in the database, past ones included (owner: divyesh)
// the site only loads future showings, so before the fix an old showing's id was given again and the save failed
using CinemaBooking.DataStructures;
using CinemaBooking.Models;
using CinemaBooking.Services;
using CinemaBooking.Tests.Fakes;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CinemaBooking.Tests
{
    [TestClass]
    public class ShowingStoreNextIdTests
    {
        private static ShowingStore StoreFor(FakeDatabase database, ShowingTable table)
        {
            return new ShowingStore(database, new ShowingAdminService(table, film_id => true), table);
        }

        private static Showing ShowingAt(int id, DateTime starts_at)
        {
            return new Showing(id, 1, 1, starts_at, 200m, new SeatGrid(8, 12));
        }

        [TestMethod]
        public void NextShowingId_OnlyPastShowingsInTheDatabase_IsAfterThem()
        {
            FakeDatabase database = new FakeDatabase();
            database.SaveShowing(ShowingAt(1, DateTime.Now.AddHours(-5)));
            database.SaveShowing(ShowingAt(5, DateTime.Now.AddDays(-2)));

            // the program loaded only future showings, so its table is empty
            int next_id = StoreFor(database, new ShowingTable()).NextShowingId();

            Assert.AreEqual(6, next_id);
        }

        [TestMethod]
        public void NextShowingId_ProgramHasAHigherId_IsAfterTheProgramsOne()
        {
            FakeDatabase database = new FakeDatabase();
            database.SaveShowing(ShowingAt(5, DateTime.Now.AddDays(-2)));
            ShowingTable table = new ShowingTable();
            table.AddShowing(ShowingAt(20, DateTime.Now.AddDays(1)));

            Assert.AreEqual(21, StoreFor(database, table).NextShowingId());
        }

        [TestMethod]
        public void NextShowingId_NoShowingsAnywhere_IsOne()
        {
            Assert.AreEqual(1, StoreFor(new FakeDatabase(), new ShowingTable()).NextShowingId());
        }

        [TestMethod]
        public void NextShowingId_DatabaseDown_UsesTheProgramsIds()
        {
            FakeDatabase database = new FakeDatabase();
            database.SaveShowing(ShowingAt(50, DateTime.Now.AddDays(-2)));
            database.ThrowOnLoad = true;
            ShowingTable table = new ShowingTable();
            table.AddShowing(ShowingAt(7, DateTime.Now.AddDays(1)));

            Assert.AreEqual(8, StoreFor(database, table).NextShowingId());
        }

        [TestMethod]
        public void GetHighestShowingId_DefaultVersion_CountsPastShowings()
        {
            FakeDatabase database = new FakeDatabase();
            database.SaveShowing(ShowingAt(3, DateTime.Now.AddDays(-1)));
            database.SaveShowing(ShowingAt(9, DateTime.Now.AddDays(-3)));
            database.SaveShowing(ShowingAt(4, DateTime.Now.AddDays(2)));

            CinemaBooking.Data.IDatabase as_interface = database;
            Assert.AreEqual(9, as_interface.GetHighestShowingId());
        }
    }
}
