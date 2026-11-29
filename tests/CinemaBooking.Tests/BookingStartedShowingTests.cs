// tests for refusing a booking on a showing that has already started, card 403 (owner: divyesh)
// written before the code, so they fail first (red) and pass after (green). the clock is given, so no test waits for a time
using CinemaBooking.DataStructures;
using CinemaBooking.Models;
using CinemaBooking.Services;
using CinemaBooking.Tests.Fakes;

namespace CinemaBooking.Tests;

[TestClass]
public class BookingStartedShowingTests
{
    private const int SHOWING_ID = 1;
    private static readonly DateTime STARTS_AT = new DateTime(2026, 12, 1, 18, 0, 0);

    private FakeDatabase _database = null!;
    private ShowingTable _showings = null!;
    private int _member_id;

    [TestInitialize]
    public void Setup()
    {
        _database = new FakeDatabase();
        _showings = new ShowingTable();
        _showings.CreateShowing(SHOWING_ID, 1, 1, STARTS_AT, 250m, 8, 12);
        _member_id = _database.SaveMember(new Member(0, "Ann", "ann@x.com", "5712 3456", Tier.Standard, 0, 0, new DateTime(2026, 1, 1)));
    }

    // books seat C5 as the member when the clock says "now"
    private bool Book(DateTime now, out string error_message)
    {
        BookingService service = new BookingService(_database, _showings, () => now);

        return service.BookSeats(Role.Customer, _member_id, "", "", "", SHOWING_ID,
            new string[] { "C5" }, 0, out Booking? booking, out error_message);
    }

    private bool SeatIsFree()
    {
        return _showings.FindShowing(SHOWING_ID)!.SeatGrid.IsSeatFree("C5");
    }

    [TestMethod]
    public void BookSeats_ShowingStartedTenMinutesAgo_IsRefusedWithAMessage()
    {
        bool is_booked = Book(STARTS_AT.AddMinutes(10), out string error_message);

        Assert.IsFalse(is_booked);
        Assert.AreEqual("this showing has already started", error_message);
    }

    [TestMethod]
    public void BookSeats_ShowingStartsThisVeryMinute_IsRefused()
    {
        // the film page says "started" at exactly the start time, so booking agrees with it
        bool is_booked = Book(STARTS_AT, out string error_message);

        Assert.IsFalse(is_booked);
        Assert.AreEqual("this showing has already started", error_message);
    }

    [TestMethod]
    public void BookSeats_RefusedShowing_LeavesTheSeatFree()
    {
        Book(STARTS_AT.AddMinutes(10), out string error_message);

        Assert.IsTrue(SeatIsFree());
    }

    [TestMethod]
    public void BookSeats_OneMinuteBeforeTheStart_IsBooked()
    {
        bool is_booked = Book(STARTS_AT.AddMinutes(-1), out string error_message);

        Assert.IsTrue(is_booked, error_message);
        Assert.IsFalse(SeatIsFree());
    }

    [TestMethod]
    public void BookSeats_ShowingTomorrow_IsBooked()
    {
        bool is_booked = Book(STARTS_AT.AddDays(-1), out string error_message);

        Assert.IsTrue(is_booked, error_message);
    }
}
