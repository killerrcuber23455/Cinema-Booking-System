// tests for card 518: the end time of a showing in list_showings and prepare_booking (owner: shankar)
// written before the code (red). the end is worked out in C# from the start and the length of the film, never by the ai.
// the three guard tests pass on purpose: the old parts of the lines must stay as they are
using CinemaBooking.Agent;
using CinemaBooking.DataStructures;
using CinemaBooking.Models;
using CinemaBooking.Services;
using CinemaBooking.Tests.Fakes;
using System.Globalization;

namespace CinemaBooking.Tests;

[TestClass]
public class ShowingEndTimeTests
{
    private const int FILM_ID = 3;
    private const string FILM_TITLE = "Gamma Film";
    private static readonly DateTime TODAY = DateTime.Today;

    private HashTable<int, Film> _films = null!;
    private ShowingTable _showing_table = null!;
    private FakeDatabase _database = null!;
    private FakeUserRepository _users = null!;
    private Tools _tools = null!;
    private int _member_id;

    [TestInitialize]
    public void Setup()
    {
        _films = new HashTable<int, Film>();
        _showing_table = new ShowingTable();
        _database = new FakeDatabase();
        _users = new FakeUserRepository();

        _member_id = _database.SaveMember(new Member(0, "Ann Lee", "ann@example.com", "57123456", Tier.Standard, 0, 0, new DateTime(2026, 1, 1)));

        _tools = new Tools(new FilmService(_films), new ShowingService(_showing_table),
            new BookingService(_database, _showing_table), _database, _users);
    }

    private void AddFilm(int minutes)
    {
        _films.Add(FILM_ID, new Film(FILM_ID, FILM_TITLE, "Drama", 2020, minutes, 12, "x", ""));
    }

    private void AddShowing(int showing_id, DateTime starts_at)
    {
        _showing_table.AddShowing(new Showing(showing_id, FILM_ID, 1, starts_at, 200m, new SeatGrid(8, 12)));
    }

    private static DateTime Tomorrow(int hour, int minute)
    {
        return TODAY.AddDays(1).AddHours(hour).AddMinutes(minute);
    }

    private AgentSession Member()
    {
        return new AgentSession(Role.Customer, _member_id, 7);
    }

    private string ListShowings()
    {
        AgentInput[] inputs = { new AgentInput("film_id", FILM_ID.ToString()) };
        return _tools.Run("list_showings", inputs, Member());
    }

    private string Prepare(int showing_id)
    {
        AgentInput[] inputs = { new AgentInput("showing_id", showing_id.ToString()), new AgentInput("seat_codes", "A1") };
        return _tools.Run("prepare_booking", inputs, Member());
    }

    // list_showings: the end time (red)

    [TestMethod]
    [DataRow(19, 30, 128, "ends 21:38")]
    [DataRow(10, 0, 90, "ends 11:30")]
    [DataRow(22, 15, 45, "ends 23:00")]
    [DataRow(23, 0, 60, "ends 00:00 the next day")]
    [DataRow(23, 30, 100, "ends 01:10 the next day")]
    public void ListShowings_ShowsWhenTheShowingEnds(int hour, int minute, int film_minutes, string expected)
    {
        AddFilm(film_minutes);
        AddShowing(1, Tomorrow(hour, minute));

        string result = ListShowings();

        Assert.IsTrue(result.Contains(expected), "expected '" + expected + "' in: " + result);
    }

    // prepare_booking: the end time (red)

    [TestMethod]
    public void PrepareBooking_ShowsWhenTheShowingEnds()
    {
        AddFilm(128);
        AddShowing(1, Tomorrow(19, 30));

        string result = Prepare(1);

        Assert.IsTrue(result.Contains("ends 21:38"), result);
    }

    [TestMethod]
    public void PrepareBooking_EndAfterMidnight_SaysTheNextDay()
    {
        AddFilm(100);
        AddShowing(1, Tomorrow(23, 30));

        string result = Prepare(1);

        Assert.IsTrue(result.Contains("ends 01:10 the next day"), result);
    }

    // the old parts stay as they are (guards)

    [TestMethod]
    public void ListShowings_KeepsTheIdScreenStartAndPrice()
    {
        AddFilm(128);
        AddShowing(1, Tomorrow(19, 30));
        string start_text = Tomorrow(19, 30).ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);

        string result = ListShowings();

        Assert.IsTrue(result.Contains("1 | screen 1 | " + start_text + " | Rs 200.00"), result);
    }

    [TestMethod]
    public void PrepareBooking_StillMakesTheProposalWithTheSameStart()
    {
        AddFilm(128);
        AddShowing(1, Tomorrow(19, 30));
        string start_text = Tomorrow(19, 30).ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);

        string result = Prepare(1);

        Assert.IsTrue(result.StartsWith("proposal, not booked yet: " + FILM_TITLE + " | " + start_text), result);
        Assert.IsNotNull(_tools.LastProposal);
    }

    // the day after is clear from the start time, so the line does not repeat the date (Divyesh)
    [TestMethod]
    public void ListShowings_EndAfterMidnight_DoesNotRepeatTheDate()
    {
        AddFilm(100);
        AddShowing(1, Tomorrow(23, 30));
        string next_date = TODAY.AddDays(2).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        string result = ListShowings();

        Assert.IsFalse(result.Contains(next_date), result);
    }
}
