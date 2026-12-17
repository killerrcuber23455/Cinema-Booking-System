// card 519: the clash warning, the double_feature arm and the my_bookings arm (owner: akilesh)
// red first: none of these exist in Tools yet. a Showing has no end time, so the end is the start plus the DurationMinutes of its film.
// the names below are the contract the tests ask for, they are not in the card, so Shankar and Divyesh must agree:
//   prepare_booking   a member whose other booking overlaps the new showing gets a line with the word "overlap",
//                     the title of the other film and the time it ends (HH:mm). a showing that starts exactly when the other ends does not overlap
//   double_feature    date (yyyy-MM-dd) -> lines with two films, the second starts 15 to 45 minutes after the first ends (both ends included),
//                     no overlap. nothing found: a message that contains "no double feature"
//   my_bookings       no input, members only. the upcoming bookings of the member: film, time, seats and reference
using CinemaBooking.Agent;
using CinemaBooking.DataStructures;
using CinemaBooking.Models;
using CinemaBooking.Services;
using CinemaBooking.Tests.Fakes;

namespace CinemaBooking.Tests;

[TestClass]
public class AgentExtrasTests
{
    private const string REFUSED_TEXT = "this is not allowed for your role";
    private static readonly DateTime TODAY = DateTime.Today;

    private HashTable<int, Film> _films = null!;
    private ShowingTable _showing_table = null!;
    private FakeDatabase _database = null!;
    private FakeUserRepository _users = null!;
    private Tools _tools = null!;
    private int _member_id;
    private int _other_member_id;

    [TestInitialize]
    public void Setup()
    {
        _films = new HashTable<int, Film>();
        _showing_table = new ShowingTable();
        _database = new FakeDatabase();
        _users = new FakeUserRepository();

        AddFilm(1, "Alpha Film", 120);
        AddFilm(2, "Bravo Film", 100);

        _member_id = _database.SaveMember(new Member(0, "Ann Lee", "ann@example.com", "57123456", Tier.Standard, 0, 0, new DateTime(2026, 1, 1)));
        _other_member_id = _database.SaveMember(new Member(0, "Bob Ray", "bob@example.com", "57111111", Tier.Standard, 0, 0, new DateTime(2026, 1, 1)));

        _tools = new Tools(new FilmService(_films), new ShowingService(_showing_table),
            new BookingService(_database, _showing_table), _database, _users);
    }

    private void AddFilm(int film_id, string title, int minutes)
    {
        _films.Add(film_id, new Film(film_id, title, "Drama", 2020, minutes, 12, "x", ""));
    }

    private void AddShowing(int showing_id, int film_id, DateTime starts_at)
    {
        _showing_table.AddShowing(new Showing(showing_id, film_id, 1, starts_at, 200m, new SeatGrid(8, 12)));
    }

    private void AddBooking(string reference, int showing_id, int member_id, string seat, BookingStatus status = BookingStatus.Confirmed)
    {
        _database.SaveBooking(new Booking(0, reference, showing_id, member_id, "Member", "m@example.com", "57000000",
            new string[] { seat }, 200m, 0, 0, status, new DateTime(2026, 11, 20, 10, 0, 0)));
    }

    private AgentSession Member()
    {
        return new AgentSession(Role.Customer, _member_id, 7);
    }

    private static AgentSession Guest()
    {
        return new AgentSession(Role.Guest, null);
    }

    private static DateTime Tomorrow(int hour, int minute)
    {
        return TODAY.AddDays(1).AddHours(hour).AddMinutes(minute);
    }

    // ---------- clash warning ----------

    private string Prepare(AgentSession session, int showing_id)
    {
        AgentInput[] inputs = { new AgentInput("showing_id", showing_id.ToString()), new AgentInput("seat_codes", "A1") };
        return _tools.Run("prepare_booking", inputs, session);
    }

    // the member has Alpha Film tomorrow from 18:00 to 20:00 (120 minutes)
    private void MemberHasAlphaTomorrowAt18()
    {
        AddShowing(20, 1, Tomorrow(18, 0));
        AddBooking("CB-OWN-0001", 20, _member_id, "B1");
    }

    // a proposal really came back and it has no clash warning. a refusal text would also lack the word overlap
    private static void AssertNoClash(string result)
    {
        Assert.IsTrue(result.StartsWith("proposal"), result);
        Assert.IsFalse(result.ToLower().Contains("overlap"), result);
    }

    // CLASH-01
    [TestMethod]
    public void Prepare_AnotherBookingOverlaps_WarnsWithTheOtherFilmAndItsEndTime()
    {
        MemberHasAlphaTomorrowAt18();
        AddShowing(21, 2, Tomorrow(19, 0));

        string result = Prepare(Member(), 21);

        StringAssert.Contains(result.ToLower(), "overlap");
        StringAssert.Contains(result, "Alpha Film");
        StringAssert.Contains(result, "20:00");
        Assert.IsNotNull(_tools.LastProposal, "the warning does not stop the proposal, the member decides");
    }

    // CLASH-02: starts after the other film ends
    [TestMethod]
    public void Prepare_NextShowingStartsAfterTheOtherEnds_NoWarning()
    {
        MemberHasAlphaTomorrowAt18();
        AddShowing(22, 2, Tomorrow(20, 30));

        AssertNoClash(Prepare(Member(), 22));
    }

    // CLASH-03: starts exactly when the other film ends, that is not an overlap
    [TestMethod]
    public void Prepare_NextShowingStartsExactlyWhenTheOtherEnds_NoWarning()
    {
        MemberHasAlphaTomorrowAt18();
        AddShowing(23, 2, Tomorrow(20, 0));

        AssertNoClash(Prepare(Member(), 23));
    }

    // CLASH-04: a cancelled booking does not block anything
    [TestMethod]
    public void Prepare_OverlapsOnlyACancelledBooking_NoWarning()
    {
        AddShowing(25, 1, Tomorrow(18, 0));
        AddBooking("CB-OWN-0002", 25, _member_id, "B1", BookingStatus.Cancelled);
        AddShowing(26, 2, Tomorrow(19, 0));

        AssertNoClash(Prepare(Member(), 26));
    }

    // CLASH-05: the bookings of another member are not the signed in member's business
    [TestMethod]
    public void Prepare_OverlapsOnlyAnotherMembersBooking_NoWarning()
    {
        AddShowing(27, 1, Tomorrow(18, 0));
        AddBooking("CB-OTHER-0001", 27, _other_member_id, "B1");
        AddShowing(28, 2, Tomorrow(19, 0));

        AssertNoClash(Prepare(Member(), 28));
    }

    // CLASH-06: a guest has no booking list, so nothing to compare and no warning
    [TestMethod]
    public void Prepare_Guest_NeverGetsAClashWarning()
    {
        MemberHasAlphaTomorrowAt18();
        AddShowing(21, 2, Tomorrow(19, 0));

        StringAssert.DoesNotMatch(Prepare(Guest(), 21).ToLower(), new System.Text.RegularExpressions.Regex("overlap"));
    }

    // ---------- double_feature ----------

    private string DoubleFeature(string date)
    {
        return _tools.Run("double_feature", new AgentInput[] { new AgentInput("date", date) }, Guest());
    }

    // true if one line of the answer has the first film and then the second film
    private static bool HasPair(string result, string first_title, string second_title)
    {
        string[] lines = result.Split('\n');
        for (int index = 0; index < lines.Length; index++)
        {
            int first_at = lines[index].IndexOf(first_title);
            int second_at = lines[index].IndexOf(second_title);
            if (first_at >= 0 && second_at > first_at)
            {
                return true;
            }
        }
        return false;
    }

    // two days from now. Alpha runs 14:00 to 15:40 (100 minutes). the other films all run 90 minutes
    private void BuildADayOfShowings()
    {
        AddFilm(10, "Alpha Day", 100);
        AddFilm(11, "Bravo Day", 90);
        AddFilm(12, "Charlie Day", 90);
        AddFilm(13, "Delta Day", 90);
        AddFilm(14, "Echo Day", 90);
        AddFilm(15, "Foxtrot Day", 90);
        AddFilm(16, "Golf Day", 90);
        DateTime day = TODAY.AddDays(2);
        AddShowing(40, 10, day.AddHours(14));
        AddShowing(41, 11, day.AddHours(16));                 // gap 20: pair
        AddShowing(42, 12, day.AddHours(16).AddMinutes(25));  // gap 45: pair, the longest allowed
        AddShowing(43, 13, day.AddHours(16).AddMinutes(26));  // gap 46: too long
        AddShowing(44, 14, day.AddHours(15).AddMinutes(55));  // gap 15: pair, the shortest allowed
        AddShowing(45, 15, day.AddHours(15).AddMinutes(54));  // gap 14: too short
        AddShowing(46, 16, day.AddHours(15));                 // starts before Alpha ends: overlap
    }

    // DOUBLE-01
    [TestMethod]
    public void DoubleFeature_GapOf15To45Minutes_IsPaired()
    {
        BuildADayOfShowings();

        string result = DoubleFeature(TODAY.AddDays(2).ToString("yyyy-MM-dd"));

        Assert.IsTrue(HasPair(result, "Alpha Day", "Bravo Day"), result);
        Assert.IsTrue(HasPair(result, "Alpha Day", "Charlie Day"), "gap of 45 minutes: " + result);
        Assert.IsTrue(HasPair(result, "Alpha Day", "Echo Day"), "gap of 15 minutes: " + result);
    }

    // DOUBLE-02: a gap under 15, over 45 or an overlap is never returned
    [TestMethod]
    public void DoubleFeature_GapTooShortTooLongOrOverlap_IsNeverPaired()
    {
        BuildADayOfShowings();

        string result = DoubleFeature(TODAY.AddDays(2).ToString("yyyy-MM-dd"));

        Assert.IsTrue(HasPair(result, "Alpha Day", "Bravo Day"), "the answer must have pairs at all: " + result);
        Assert.IsFalse(HasPair(result, "Alpha Day", "Delta Day"), "gap of 46 minutes: " + result);
        Assert.IsFalse(HasPair(result, "Alpha Day", "Foxtrot Day"), "gap of 14 minutes: " + result);
        Assert.IsFalse(HasPair(result, "Alpha Day", "Golf Day"), "overlap: " + result);
    }

    // DOUBLE-03: one showing alone is not a double feature, and the answer says so
    [TestMethod]
    public void DoubleFeature_DayWithOneShowing_SaysNoneFound()
    {
        AddFilm(10, "Alpha Day", 100);
        AddShowing(40, 10, TODAY.AddDays(4).AddHours(14));

        StringAssert.Contains(DoubleFeature(TODAY.AddDays(4).ToString("yyyy-MM-dd")).ToLower(), "no double feature");
    }

    // DOUBLE-04
    [TestMethod]
    [DataRow("tomorrow")]
    [DataRow("2026-13-45")]
    [DataRow("")]
    public void DoubleFeature_DateThatIsNotADate_IsBadInput(string date)
    {
        StringAssert.StartsWith(DoubleFeature(date), "bad input");
    }

    // ---------- my_bookings ----------

    private string MyBookings(AgentSession session)
    {
        return _tools.Run("my_bookings", new AgentInput[0], session);
    }

    // MYB-01: a guest has no bookings to list
    [TestMethod]
    public void MyBookings_Guest_IsRefused()
    {
        Assert.AreEqual(REFUSED_TEXT, MyBookings(Guest()));
    }

    // MYB-02, 03: own upcoming bookings with film, time, seats and reference. not the other member's, not past, not cancelled
    [TestMethod]
    public void MyBookings_Member_SeesOnlyOwnUpcomingBookings()
    {
        AddShowing(20, 1, Tomorrow(18, 0));
        AddShowing(30, 1, TODAY.AddDays(-2).AddHours(18));
        AddShowing(31, 2, TODAY.AddDays(2).AddHours(18));
        AddBooking("CB-OWN-0001", 20, _member_id, "B1");
        AddBooking("CB-PAST-0001", 30, _member_id, "C1");
        AddBooking("CB-CANCELLED-0001", 31, _member_id, "D1", BookingStatus.Cancelled);
        AddBooking("CB-OTHER-0001", 20, _other_member_id, "E1");

        string result = MyBookings(Member());

        StringAssert.Contains(result, "CB-OWN-0001");
        StringAssert.Contains(result, "Alpha Film");
        StringAssert.Contains(result, Tomorrow(18, 0).ToString("yyyy-MM-dd HH:mm"));
        StringAssert.Contains(result, "B1");
        Assert.IsFalse(result.Contains("CB-PAST-0001"), result);
        Assert.IsFalse(result.Contains("CB-CANCELLED-0001"), result);
        Assert.IsFalse(result.Contains("CB-OTHER-0001"), result);
    }

    // MYB-04
    [TestMethod]
    public void MyBookings_MemberWithNoBooking_SaysSo()
    {
        StringAssert.Contains(MyBookings(Member()).ToLower(), "no upcoming");
    }

    // MYB-05: the result holds no email and no phone number
    [TestMethod]
    public void MyBookings_Result_HasNoEmailAndNoPhoneNumber()
    {
        AddShowing(20, 1, Tomorrow(18, 0));
        AddBooking("CB-OWN-0001", 20, _member_id, "B1");

        string result = MyBookings(Member());

        Assert.IsTrue(result.Contains("CB-OWN-0001"), result);
        Assert.IsFalse(result.Contains("@"));
        Assert.IsFalse(result.Contains("57000000"));
    }
}
