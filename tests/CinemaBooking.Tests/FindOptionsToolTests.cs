// tests for card 470: the find_options arm, films and showings by genre, day and price in one call (owner: shankar)
// written before the code (red). the arm only reads: no proposal, no seat taken, nothing booked
// the guard test passes on purpose: whats_on must keep working
using System.Globalization;
using CinemaBooking.Agent;
using CinemaBooking.DataStructures;
using CinemaBooking.Models;
using CinemaBooking.Services;
using CinemaBooking.Tests.Fakes;

namespace CinemaBooking.Tests;

[TestClass]
public class FindOptionsToolTests
{
    private const string FIND_OPTIONS = "find_options";

    private HashTable<int, Film> _films = null!;
    private ShowingTable _showing_table = null!;
    private FakeDatabase _database = null!;
    private FakeUserRepository _users = null!;
    private Tools _tools = null!;
    private DateTime _day;
    private string _tomorrow = "";

    // tomorrow: 1 Jaws Thriller 18:00 Rs 150, 2 Jaws 21:00 Rs 250, 3 Heat Thriller 20:00 Rs 200, 4 Up Animation 17:00 Rs 100
    // in three days: 5 Jaws 18:00 Rs 150
    [TestInitialize]
    public void Setup()
    {
        _films = new HashTable<int, Film>();
        _showing_table = new ShowingTable();
        _database = new FakeDatabase();
        _users = new FakeUserRepository();
        _day = DateTime.Today.AddDays(1);
        _tomorrow = _day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        _films.Add(1, new Film(1, "Jaws", "Thriller", 1975, 120, 12, "a film", ""));
        _films.Add(2, new Film(2, "Heat", "Thriller", 1995, 170, 15, "a film", ""));
        _films.Add(3, new Film(3, "Up", "Animation", 2009, 96, 0, "a film", ""));

        AddShowing(1, 1, _day.AddHours(18), 150m);
        AddShowing(2, 1, _day.AddHours(21), 250m);
        AddShowing(3, 2, _day.AddHours(20), 200m);
        AddShowing(4, 3, _day.AddHours(17), 100m);
        AddShowing(5, 1, DateTime.Today.AddDays(3).AddHours(18), 150m);

        _tools = new Tools(new FilmService(_films), new ShowingService(_showing_table),
            new BookingService(_database, _showing_table), _database, _users);
    }

    private void AddShowing(int id, int film_id, DateTime starts_at, decimal price)
    {
        _showing_table.AddShowing(new Showing(id, film_id, 1, starts_at, price, new SeatGrid(8, 12)));
    }

    // the line the arm must show: the day, then the same text whats_on gives
    private string Line(int showing_id, string title)
    {
        return _tomorrow + " | " + showing_id + " | " + title + " | ";
    }

    private string Find(string genre, string date, string days, string max_price, Role role = Role.Guest)
    {
        AgentInput[] inputs = new AgentInput[]
        {
            new AgentInput("genre", genre), new AgentInput("date", date),
            new AgentInput("days", days), new AgentInput("max_price", max_price)
        };
        return _tools.Run(FIND_OPTIONS, inputs, new AgentSession(role, null));
    }

    // the right films and showings (red)

    [TestMethod]
    public void Find_GenreAndDay_ReturnsThatGenresShowingsOfThatDayOnly()
    {
        string result = Find("Thriller", _tomorrow, "", "");

        Assert.IsTrue(result.Contains(Line(1, "Jaws")), result);
        Assert.IsTrue(result.Contains(Line(2, "Jaws")), result);
        Assert.IsTrue(result.Contains(Line(3, "Heat")), result);
        Assert.IsFalse(result.Contains("Up"), result);
        Assert.IsFalse(result.Contains("5 | Jaws"), result);
    }

    [TestMethod]
    public void Find_NoGenre_ReturnsEveryFilmOfThatDay()
    {
        string result = Find("", _tomorrow, "", "");

        Assert.IsTrue(result.Contains(Line(1, "Jaws")), result);
        Assert.IsTrue(result.Contains(Line(3, "Heat")), result);
        Assert.IsTrue(result.Contains(Line(4, "Up")), result);
    }

    [TestMethod]
    public void Find_MaxPrice_KeepsShowingsAtOrBelowThePrice()
    {
        string result = Find("", _tomorrow, "", "200");

        Assert.IsTrue(result.Contains(Line(1, "Jaws")), result);
        Assert.IsTrue(result.Contains(Line(3, "Heat")), result);
        Assert.IsTrue(result.Contains(Line(4, "Up")), result);
        Assert.IsFalse(result.Contains(Line(2, "Jaws")), result);
    }

    [TestMethod]
    public void Find_SevenDays_AlsoReturnsLaterDays()
    {
        string result = Find("Thriller", _tomorrow, "7", "");

        Assert.IsTrue(result.Contains(Line(1, "Jaws")), result);
        Assert.IsTrue(result.Contains(" | 5 | Jaws | "), result);
    }

    [TestMethod]
    public void Find_Result_IsSortedByStartTime()
    {
        string result = Find("", _tomorrow, "", "");

        int up = result.IndexOf(Line(4, "Up"), StringComparison.Ordinal);
        int jaws = result.IndexOf(Line(1, "Jaws"), StringComparison.Ordinal);
        int heat = result.IndexOf(Line(3, "Heat"), StringComparison.Ordinal);
        Assert.IsTrue(up >= 0 && up < jaws && jaws < heat, result);
    }

    [TestMethod]
    public void Find_NothingMatches_SaysSo()
    {
        string result = Find("Western", _tomorrow, "", "");

        Assert.IsTrue(result.Contains("no showings found"), result);
    }

    [TestMethod]
    public void Find_MoreThanTenMatches_ShowsTenAndCountsTheRest()
    {
        for (int index = 0; index < 12; index++)
        {
            AddShowing(100 + index, 1, _day.AddHours(9).AddMinutes(index), 90m);
        }

        string result = Find("Thriller", _tomorrow, "", "");

        Assert.IsTrue(result.Contains("and 5 more"), result);
    }

    // the rules from the review: case, equal price, ten lines, same start, started, the dates (red)

    [TestMethod]
    [DataRow("thriller")]
    [DataRow("THRILLER")]
    public void Find_Genre_IgnoresCase(string genre)
    {
        string result = Find(genre, _tomorrow, "", "");

        Assert.IsTrue(result.Contains(Line(1, "Jaws")), result);
        Assert.IsTrue(result.Contains(Line(3, "Heat")), result);
        Assert.IsFalse(result.Contains(Line(4, "Up")), result);
    }

    [TestMethod]
    public void Find_PriceEqualToMaxPrice_IsIncluded()
    {
        string result = Find("", _tomorrow, "", "150");

        Assert.IsTrue(result.Contains(Line(1, "Jaws")), result);
        Assert.IsTrue(result.Contains(Line(4, "Up")), result);
        Assert.IsFalse(result.Contains(Line(3, "Heat")), result);
    }

    [TestMethod]
    public void Find_ElevenMatches_ShowsTenLinesAndOneMore()
    {
        for (int index = 0; index < 8; index++)
        {
            AddShowing(100 + index, 1, _day.AddHours(9).AddMinutes(index), 90m);
        }

        string result = Find("Thriller", _tomorrow, "", "");

        Assert.IsTrue(result.Contains("and 1 more"), result);
        int line_count = 0;
        int place = result.IndexOf(_tomorrow + " | ", StringComparison.Ordinal);
        while (place >= 0)
        {
            line_count++;
            place = result.IndexOf(_tomorrow + " | ", place + 1, StringComparison.Ordinal);
        }
        Assert.AreEqual(10, line_count, result);
    }

    [TestMethod]
    public void Find_ShowingsAtTheSameTime_AreSortedById()
    {
        AddShowing(31, 1, _day.AddHours(23), 90m);
        AddShowing(30, 2, _day.AddHours(23), 90m);

        string result = Find("Thriller", _tomorrow, "", "");

        int first = result.IndexOf(Line(30, "Heat"), StringComparison.Ordinal);
        int second = result.IndexOf(Line(31, "Jaws"), StringComparison.Ordinal);
        Assert.IsTrue(first >= 0 && first < second, result);
    }

    [TestMethod]
    public void Find_ShowingThatHasStarted_IsLeftOut()
    {
        AddShowing(200, 1, DateTime.Now.AddMinutes(-30), 90m);
        string today = DateTime.Today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        string result = Find("Thriller", today, "", "");

        Assert.IsTrue(result.Contains("no showings found"), result);
        Assert.IsFalse(result.Contains(" | 200 | Jaws | "), result);
    }

    [TestMethod]
    public void Find_DateInThePast_IsBadInput()
    {
        string yesterday = DateTime.Today.AddDays(-1).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        string result = Find("", yesterday, "", "");

        Assert.IsTrue(result.Contains("bad input"), result);
    }

    // whats_on allows 14 days ahead, so find_options must behave the same
    [TestMethod]
    public void Find_DateMoreThanFourteenDaysAhead_IsBadInput()
    {
        string too_far = DateTime.Today.AddDays(15).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        string result = Find("", too_far, "", "");

        Assert.IsTrue(result.Contains("bad input"), result);
    }

    // it only reads (red)

    [TestMethod]
    public void Find_OnlyReads_NoProposalAndNoSeatTaken()
    {
        string result = Find("Thriller", _tomorrow, "", "");

        Assert.IsTrue(result.Contains(Line(1, "Jaws")), result);
        Assert.IsNull(_tools.LastProposal);
        Assert.IsNull(_tools.LastShowingProposal);
        Assert.IsNull(_tools.LastPriceProposal);
        Showing[] all = _showing_table.ListAll();
        for (int index = 0; index < all.Length; index++)
        {
            Assert.AreEqual(0, all[index].SeatGrid.ListTakenSeats().Length);
        }
    }

    // bad input and roles (red)

    [TestMethod]
    [DataRow("", "tomorrow", "", "")]
    [DataRow("", "", "9", "")]
    [DataRow("", "", "0", "")]
    [DataRow("", "", "", "abc")]
    [DataRow("", "", "", "0")]
    [DataRow("", "", "", "-3")]
    public void Find_BadInput_IsRefusedWithBadInput(string genre, string date, string days, string max_price)
    {
        string result = Find(genre, date, days, max_price);

        Assert.IsTrue(result.Contains("bad input"), result);
    }

    [TestMethod]
    [DataRow(Role.Guest)]
    [DataRow(Role.Customer)]
    [DataRow(Role.Staff)]
    [DataRow(Role.Admin)]
    public void Find_EveryRole_IsAllowed(Role role)
    {
        string result = Find("Thriller", _tomorrow, "", "", role);

        Assert.IsTrue(result.Contains(Line(1, "Jaws")), result);
    }

    // what must stay as it is (guard)

    [TestMethod]
    public void WhatsOn_StillWorks()
    {
        string result = _tools.Run("whats_on", new AgentInput[] { new AgentInput("date", _tomorrow) }, new AgentSession(Role.Guest, null));

        Assert.IsTrue(result.Contains("Jaws"), result);
    }
}
