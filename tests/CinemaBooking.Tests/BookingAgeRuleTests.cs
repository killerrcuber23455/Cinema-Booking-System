// tests for the age rule inside the booking service, card 507 (owner: kushal)
// written before the code, so they fail first (red) and pass after (green). the clock is given, so no test waits for a time
using CinemaBooking.DataStructures;
using CinemaBooking.Models;
using CinemaBooking.Services;
using CinemaBooking.Tests.Fakes;

namespace CinemaBooking.Tests;

[TestClass]
public class BookingAgeRuleTests
{
    private const int SHOWING_ID = 1;
    private static readonly DateTime NOW = new DateTime(2026, 11, 1, 12, 0, 0);
    private static readonly DateTime STARTS_AT = new DateTime(2026, 12, 1, 18, 0, 0);

    private FakeDatabase _database = null!;
    private ShowingTable _showings = null!;

    [TestInitialize]
    public void Setup()
    {
        _database = new FakeDatabase();
        _showings = new ShowingTable();
        _showings.CreateShowing(SHOWING_ID, 1, 1, STARTS_AT, 250m, 8, 12);
    }

    // film 1 is the film of the showing, with the given age rating
    private void FilmRated(int age_rating)
    {
        _database.AddFilm(new Film(1, "Test Film", "Drama", 2024, 100, age_rating, "A film for the age tests.", "x.jpg"));
    }

    // a member saved with the given date of birth (or none), the id is returned
    private int MemberBorn(DateTime? date_of_birth)
    {
        int id = _database.SaveMember(new Member(0, "Ann", "ann@x.com", "5712 3456", Tier.Standard, 0, 0, new DateTime(2026, 1, 1)));
        _database.UpdateMemberDateOfBirth(id, date_of_birth);
        return id;
    }

    // books seat C5 as the member, date_sent is the date of birth the page sends with the booking
    private bool BookAsMember(int member_id, DateTime? date_sent, out string error_message)
    {
        BookingService service = new BookingService(_database, _showings, () => NOW);
        return service.BookSeats(Role.Customer, member_id, "", "", "", SHOWING_ID,
            new string[] { "C5" }, 0, date_sent, out Booking? booking, out error_message);
    }

    // books seat C5 as a guest, date_sent is the date of birth the guest typed
    private bool BookAsGuest(DateTime? date_sent, out string error_message)
    {
        BookingService service = new BookingService(_database, _showings, () => NOW);
        return service.BookSeats(Role.Guest, null, "Gary Guest", "gary@x.com", "5712 3456", SHOWING_ID,
            new string[] { "C5" }, 0, date_sent, out Booking? booking, out error_message);
    }
    [TestMethod]
    public void Member_Rating18_At17_IsRefusedAndTheSeatStaysFree()
    {
        FilmRated(18);
        int id = MemberBorn(NOW.AddYears(-18).AddDays(1));

        bool is_booked = BookAsMember(id, null, out string error_message);

        Assert.IsFalse(is_booked);
        Assert.AreEqual("this film is rated 18, you must be 18 or older to book it", error_message);
        Assert.IsTrue(_showings.FindShowing(SHOWING_ID)!.SeatGrid.IsSeatFree("C5"));
    }

    [TestMethod]
    public void Member_Rating18_At18OnTheBirthday_IsBooked()
    {
        FilmRated(18);
        int id = MemberBorn(NOW.AddYears(-18));
        Assert.IsTrue(BookAsMember(id, null, out string error_message), error_message);
    }

    [TestMethod]
    public void Member_NoDateOfBirth_Rating0_IsBooked()
    {
        FilmRated(0);
        int id = MemberBorn(null);
        Assert.IsTrue(BookAsMember(id, null, out string error_message), error_message);
    }

    [TestMethod]
    public void Member_NoDateOfBirth_Rating12_IsRefused()
    {
        FilmRated(12);
        int id = MemberBorn(null);
        Assert.IsFalse(BookAsMember(id, null, out string error_message));
        StringAssert.Contains(error_message, "date of birth");
    }

    [TestMethod]
    public void Member_TheAccountDateOfBirthCounts_NotTheOneSentWithTheBooking()
    {
        FilmRated(15);
        int id = MemberBorn(NOW.AddYears(-10));
        Assert.IsFalse(BookAsMember(id, NOW.AddYears(-40), out string error_message));
        StringAssert.Contains(error_message, "rated 15");
    }

    [TestMethod]
    public void Guest_Rating15_At14_IsRefused()
    {
        FilmRated(15);
        Assert.IsFalse(BookAsGuest(NOW.AddYears(-15).AddDays(1), out string error_message));
        Assert.AreEqual("this film is rated 15, you must be 15 or older to book it", error_message);
    }

    [TestMethod]
    public void Guest_Rating15_At15_IsBooked()
    {
        FilmRated(15);
        Assert.IsTrue(BookAsGuest(NOW.AddYears(-15), out string error_message), error_message);
    }

    [TestMethod]
    public void Guest_NoDateOfBirth_Rating15_IsRefused()
    {
        FilmRated(15);
        Assert.IsFalse(BookAsGuest(null, out string error_message));
        StringAssert.Contains(error_message, "date of birth");
    }

    [TestMethod]
    public void Guest_DateOfBirthInTheFuture_IsRefused()
    {
        FilmRated(12);
        Assert.IsFalse(BookAsGuest(NOW.AddDays(1), out string error_message));
        StringAssert.Contains(error_message, "future");
    }

    [TestMethod]
    public void Guest_Rating0_IsBookedWithoutDateOfBirth()
    {
        FilmRated(0);
        Assert.IsTrue(BookAsGuest(null, out string error_message), error_message);
    }
}