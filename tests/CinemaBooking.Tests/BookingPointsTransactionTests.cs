// tests that points move in the same step as the booking, and back in the same step as the cancel, card 464 (owner: kushal)
using CinemaBooking.DataStructures;
using CinemaBooking.Models;
using CinemaBooking.Services;
using CinemaBooking.Tests.Fakes;

namespace CinemaBooking.Tests;

[TestClass]
public class BookingPointsTransactionTests
{
    private const int SHOWING_ID = 1;

    private FakeDatabase _database = null!;
    private BookingService _booking_service = null!;
    private int _member_id;

    [TestInitialize]
    public void Setup()
    {
        _database = new FakeDatabase();
        ShowingTable showings = new ShowingTable();
        showings.CreateShowing(SHOWING_ID, 1, 1, new DateTime(2026, 12, 1, 18, 0, 0), 250m, 8, 12);
        _booking_service = new BookingService(_database, showings, () => new DateTime(2026, 11, 1));

        _member_id = _database.SaveMember(new Member(0, "Ann", "ann@x.com", "5712 3456", Tier.Standard, 0, 0, new DateTime(2026, 1, 1)));
    }

    // a confirmed booking of the member for one seat
    private Booking MakeMemberBooking(string reference, string seat, int points_earned, int points_used)
    {
        return new Booking(0, reference, SHOWING_ID, _member_id, "", "", "", new string[] { seat },
            250m, points_earned, points_used, BookingStatus.Confirmed, new DateTime(2026, 11, 1));
    }

    // the member as the database holds it now
    private Member ReadMember()
    {
        Member? member = _database.GetMemberById(_member_id);
        Assert.IsNotNull(member);
        return member!;
    }

    [TestMethod]
    public void SaveBooking_MemberBooking_AddsThePointsEarned()
    {
        int new_id = _database.SaveBooking(MakeMemberBooking("CB-AAA111", "C5", 25, 0));

        Assert.IsGreaterThan(0, new_id);
        Assert.AreEqual(25, ReadMember().Points);
        Assert.AreEqual(25, ReadMember().LifetimePoints);
    }

    [TestMethod]
    public void SaveBooking_TwoMemberBookings_AddsBoth()
    {
        _database.SaveBooking(MakeMemberBooking("CB-AAA111", "C5", 25, 0));
        _database.SaveBooking(MakeMemberBooking("CB-BBB222", "C6", 40, 0));

        Assert.AreEqual(65, ReadMember().Points);
        Assert.AreEqual(65, ReadMember().LifetimePoints);
    }

    [TestMethod]
    public void SaveBooking_PointsUsed_AreTakenFromPointsButNotFromLifetime()
    {
        _database.UpdateMemberPoints(_member_id, 100, 100, Tier.Standard);

        _database.SaveBooking(MakeMemberBooking("CB-AAA111", "C5", 10, 30));

        Assert.AreEqual(80, ReadMember().Points);
        Assert.AreEqual(110, ReadMember().LifetimePoints);
    }

    [TestMethod]
    public void SaveBooking_EnoughLifetimePoints_SetsTheNewTier()
    {
        _database.SaveBooking(MakeMemberBooking("CB-AAA111", "C5", 100000, 0));

        Assert.AreEqual(LoyaltyService.TierForLifetimePoints(100000), ReadMember().Tier);
    }
    [TestMethod]
    public void SaveBooking_SeatAlreadyTaken_LeavesThePointsUnchanged()
    {
        Booking guest_booking = new Booking(0, "CB-GUEST1", SHOWING_ID, null, "Bob", "bob@x.com", "5712 0000",
            new string[] { "C5" }, 250m, 0, 0, BookingStatus.Confirmed, new DateTime(2026, 11, 1));
        Assert.IsGreaterThan(0, _database.SaveBooking(guest_booking));

        int result = _database.SaveBooking(MakeMemberBooking("CB-AAA111", "C5", 25, 0));

        Assert.AreEqual(-1, result);
        Assert.AreEqual(0, ReadMember().Points);
        Assert.AreEqual(0, ReadMember().LifetimePoints);
    }

    [TestMethod]
    public void CancelBooking_MemberBooking_TakesBackThePointsEarned()
    {
        _database.UpdateMemberPoints(_member_id, 100, 100, Tier.Standard);
        int booking_id = _database.SaveBooking(MakeMemberBooking("CB-AAA111", "C5", 25, 0));
        Assert.AreEqual(125, ReadMember().Points);

        bool is_cancelled = _database.CancelBooking(booking_id);

        Assert.IsTrue(is_cancelled);
        Assert.AreEqual(100, ReadMember().Points);
        Assert.AreEqual(100, ReadMember().LifetimePoints);
    }

    [TestMethod]
    public void CancelBooking_PointsAlreadySpent_NeverGoBelowZero()
    {
        int booking_id = _database.SaveBooking(MakeMemberBooking("CB-AAA111", "C5", 50, 0));
        _database.UpdateMemberPoints(_member_id, 10, 10, Tier.Standard);

        _database.CancelBooking(booking_id);

        Assert.AreEqual(0, ReadMember().Points);
        Assert.AreEqual(0, ReadMember().LifetimePoints);
    }

    [TestMethod]
    public void BookSeats_AsMember_DoesNotCallUpdateMemberPoints()
    {
        bool is_booked = _booking_service.BookSeats(Role.Customer, _member_id, "", "", "", SHOWING_ID,
            new string[] { "C5" }, 0, out Booking? booking, out string error_message);

        Assert.IsTrue(is_booked, error_message);
        Assert.IsNotNull(booking);
        Assert.AreEqual(0, _database.UpdateMemberPointsCalls);
        Assert.AreEqual(booking!.PointsEarned, ReadMember().Points);
    }

    [TestMethod]
    public void BookSeats_TwoBookings_BothAreCountedInThePoints()
    {
        _booking_service.BookSeats(Role.Customer, _member_id, "", "", "", SHOWING_ID,
            new string[] { "C5" }, 0, out Booking? first, out string first_error);
        _booking_service.BookSeats(Role.Customer, _member_id, "", "", "", SHOWING_ID,
            new string[] { "C6" }, 0, out Booking? second, out string second_error);

        Assert.IsNotNull(first, first_error);
        Assert.IsNotNull(second, second_error);
        Assert.AreEqual(first!.PointsEarned + second!.PointsEarned, ReadMember().Points);
    }

    [TestMethod]
    public void CancelBooking_AsMember_GivesThePointsBackWithoutUpdateMemberPoints()
    {
        _booking_service.BookSeats(Role.Customer, _member_id, "", "", "", SHOWING_ID,
            new string[] { "C5" }, 0, out Booking? booking, out string book_error);
        Assert.IsNotNull(booking, book_error);

        bool is_cancelled = _booking_service.CancelBooking(Role.Customer, _member_id, "", booking!.Reference,
            out string cancel_error);

        Assert.IsTrue(is_cancelled, cancel_error);
        Assert.AreEqual(0, ReadMember().Points);
        Assert.AreEqual(0, ReadMember().LifetimePoints);
        Assert.AreEqual(0, _database.UpdateMemberPointsCalls);
    }

    [TestMethod]
    public void CancelBooking_DatabaseFails_ReturnsFalseWithAMessageAndChangesNothing()
    {
        _booking_service.BookSeats(Role.Customer, _member_id, "", "", "", SHOWING_ID,
            new string[] { "C5" }, 0, out Booking? booking, out string book_error);
        Assert.IsNotNull(booking, book_error);
        int points_before = ReadMember().Points;
        _database.ThrowOnCancelBooking = true;

        bool is_cancelled = _booking_service.CancelBooking(Role.Customer, _member_id, "", booking!.Reference,
            out string cancel_error);

        Assert.IsFalse(is_cancelled);
        Assert.AreEqual("the booking could not be cancelled, please try again", cancel_error);
        Assert.AreEqual(points_before, ReadMember().Points);
        Assert.AreEqual(BookingStatus.Confirmed, _database.FindBooking(booking.Reference)!.Status);
    }}