// a member pays part of a booking with points, 100 points take Rs 50 off (card 330) (owner: divyesh)
// written before the code, so they fail first (red) and pass after (green)
// the order comes from docs/design/loyalty-rules.md: tier discount, then points, and points are earned on what is left
using CinemaBooking.DataStructures;
using CinemaBooking.Models;
using CinemaBooking.Services;
using CinemaBooking.Tests.Fakes;

namespace CinemaBooking.Tests;

[TestClass]
public class BookingPointsUseTests
{
    private const int SHOWING_ID = 1;
    private const int CHEAP_SHOWING_ID = 2;

    private FakeDatabase _database = null!;
    private BookingService _booking_service = null!;
    private int _member_id;

    // showing 1 at Rs 200 a seat, showing 2 at Rs 40, and a Standard member with 300 points
    [TestInitialize]
    public void Setup()
    {
        _database = new FakeDatabase();
        _database.SaveFilm(new Film(1, "Harbour Lights", "Drama", 2025, 100, 0, "a film", ""));
        ShowingTable showings = new ShowingTable();
        showings.CreateShowing(SHOWING_ID, 1, 1, new DateTime(2026, 12, 1, 18, 0, 0), 200m, 8, 12);
        showings.CreateShowing(CHEAP_SHOWING_ID, 1, 2, new DateTime(2026, 12, 1, 18, 0, 0), 40m, 8, 12);
        _booking_service = new BookingService(_database, showings, () => new DateTime(2026, 11, 1));

        _member_id = _database.SaveMember(new Member(0, "Ann", "ann@x.com", "5712 3456", Tier.Standard, 0, 0, new DateTime(1990, 1, 1)));
        _database.UpdateMemberPoints(_member_id, 300, 300, Tier.Standard);
    }

    private bool BookAsMember(int showing_id, int points_to_use, out Booking? booking, out string error_message)
    {
        return _booking_service.BookSeats(Role.Customer, _member_id, "", "", "", showing_id, new string[] { "C5" },
            points_to_use, null, out booking, out error_message);
    }

    private Member ReadMember()
    {
        Member? member = _database.GetMemberById(_member_id);
        Assert.IsNotNull(member);
        return member!;
    }

    [TestMethod]
    public void BookSeats_Use200Points_TakesRs100OffAndEarnsOnWhatIsLeft()
    {
        bool is_booked = BookAsMember(SHOWING_ID, 200, out Booking? booking, out string message);

        Assert.IsTrue(is_booked, message);
        Assert.IsNotNull(booking);
        Assert.AreEqual(100m, booking!.Total);
        Assert.AreEqual(200, booking.PointsUsed);
        Assert.AreEqual(10, booking.PointsEarned, "Rs 100 paid gives 10 points");
        Assert.AreEqual(110, ReadMember().Points, "300 - 200 used + 10 earned");
    }

    [TestMethod]
    public void BookSeats_SilverMember_TierDiscountFirstThenPoints()
    {
        _database.UpdateMemberPoints(_member_id, 300, 300, Tier.Silver);

        bool is_booked = BookAsMember(SHOWING_ID, 100, out Booking? booking, out string message);

        Assert.IsTrue(is_booked, message);
        Assert.AreEqual(140m, booking!.Total, "Rs 200, 5% off is Rs 190, then Rs 50 off");
        Assert.AreEqual(17, booking.PointsEarned, "14 x 1.25 rounded down");
    }

    [TestMethod]
    public void BookSeats_NoPoints_StaysTheSame()
    {
        bool is_booked = BookAsMember(SHOWING_ID, 0, out Booking? booking, out string message);

        Assert.IsTrue(is_booked, message);
        Assert.AreEqual(200m, booking!.Total);
        Assert.AreEqual(0, booking.PointsUsed);
        Assert.AreEqual(320, ReadMember().Points);
    }

    [TestMethod]
    [DataRow(150, "points can only be used in multiples of 100")]
    [DataRow(400, "you do not have that many points")]
    [DataRow(-100, "points to use cannot be negative")]
    public void BookSeats_BadPoints_IsRefusedAndNothingChanges(int points_to_use, string expected)
    {
        bool is_booked = BookAsMember(SHOWING_ID, points_to_use, out Booking? booking, out string message);

        Assert.IsFalse(is_booked);
        Assert.IsNull(booking);
        Assert.AreEqual(expected, message);
        Assert.AreEqual(300, ReadMember().Points);
    }

    [TestMethod]
    public void BookSeats_PointsWorthMoreThanTheTotal_IsRefused()
    {
        bool is_booked = BookAsMember(CHEAP_SHOWING_ID, 100, out Booking? booking, out string message);

        Assert.IsFalse(is_booked);
        Assert.AreEqual("the points discount cannot be more than the amount to pay", message);
        Assert.AreEqual(300, ReadMember().Points);
    }

    [TestMethod]
    public void BookSeats_GuestWithPoints_IsRefused()
    {
        bool is_booked = _booking_service.BookSeats(Role.Guest, null, "Bob", "bob@x.com", "5712 0000", SHOWING_ID,
            new string[] { "C5" }, 100, new DateTime(1990, 1, 1), out Booking? booking, out string message);

        Assert.IsFalse(is_booked);
        Assert.AreEqual(BookingService.ONLY_MEMBERS_POINTS_TEXT, message);
    }

    [TestMethod]
    public void CancelBooking_GivesThePointsUsedBack()
    {
        Assert.IsTrue(BookAsMember(SHOWING_ID, 200, out Booking? booking, out string message), message);

        bool is_cancelled = _booking_service.CancelBooking(Role.Customer, _member_id, "", booking!.Reference, out message);

        Assert.IsTrue(is_cancelled, message);
        Assert.AreEqual(300, ReadMember().Points, "the 200 used come back and the 10 earned go");
    }
}
