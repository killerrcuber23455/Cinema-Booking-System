// tests for changing the price of a showing, the database first and then the program (card 510) (owner: divyesh)
// written before the code, so they fail first (red) and pass after (green)
using CinemaBooking.DataStructures;
using CinemaBooking.Models;
using CinemaBooking.Services;
using CinemaBooking.Tests.Fakes;

namespace CinemaBooking.Tests;

[TestClass]
public class ShowingStorePriceTests
{
    private static readonly DateTime SIX_THIRTY = new DateTime(2099, 12, 1, 18, 30, 0);

    private FakeDatabase _database = null!;
    private ShowingTable _table = null!;
    private ShowingStore _store = null!;

    // film 1 with showing 10 at Rs 250, in the program and in the database
    [TestInitialize]
    public void Setup()
    {
        _database = new FakeDatabase();
        _table = new ShowingTable();
        ShowingAdminService service = new ShowingAdminService(_table, film_id => film_id == 1);
        _store = new ShowingStore(_database, service, _table);
        Assert.IsTrue(_store.AddShowing(10, 1, 1, SIX_THIRTY, 250m, Role.Admin, out _));
    }

    private decimal PriceInDatabase(int showing_id)
    {
        ShowingTable table = new ShowingTable();
        _database.LoadShowings(table);
        Showing? showing = table.FindShowing(showing_id);
        return showing == null ? -1m : showing.Price;
    }

    [TestMethod]
    public void ChangePrice_Admin_ChangesTheProgramAndTheDatabase()
    {
        bool is_changed = _store.ChangePrice(10, 200m, Role.Admin, out string message);

        Assert.IsTrue(is_changed, message);
        Assert.AreEqual("", message);
        Assert.AreEqual(200m, _table.FindShowing(10)!.Price);
        Assert.AreEqual(200m, PriceInDatabase(10));
    }

    [TestMethod]
    [DataRow(Role.Staff)]
    [DataRow(Role.Customer)]
    [DataRow(Role.Guest)]
    public void ChangePrice_NotAdmin_ChangesNothing(Role role)
    {
        bool is_changed = _store.ChangePrice(10, 200m, role, out string message);

        Assert.IsFalse(is_changed);
        Assert.AreEqual(ShowingStore.ONLY_ADMIN_PRICE_TEXT, message);
        Assert.AreEqual(250m, _table.FindShowing(10)!.Price);
        Assert.AreEqual(250m, PriceInDatabase(10));
    }

    [TestMethod]
    [DataRow(0)]
    [DataRow(-50)]
    public void ChangePrice_ZeroOrLess_ChangesNothing(int price)
    {
        bool is_changed = _store.ChangePrice(10, price, Role.Admin, out string message);

        Assert.IsFalse(is_changed);
        Assert.AreEqual(ShowingStore.PRICE_ABOVE_ZERO_TEXT, message);
        Assert.AreEqual(250m, _table.FindShowing(10)!.Price);
    }

    [TestMethod]
    public void ChangePrice_UnknownShowing_SaysSo()
    {
        bool is_changed = _store.ChangePrice(99, 200m, Role.Admin, out string message);

        Assert.IsFalse(is_changed);
        Assert.AreEqual("showing 99 does not exist", message);
    }

    [TestMethod]
    public void ChangePrice_DatabaseSaysNo_KeepsTheOldPriceInTheProgram()
    {
        _database.PriceSaveFails = true;

        bool is_changed = _store.ChangePrice(10, 200m, Role.Admin, out string message);

        Assert.IsFalse(is_changed);
        Assert.AreEqual(ShowingStore.PRICE_FAILED_TEXT, message);
        Assert.AreEqual(250m, _table.FindShowing(10)!.Price);
        Assert.AreEqual(250m, PriceInDatabase(10));
    }
}
