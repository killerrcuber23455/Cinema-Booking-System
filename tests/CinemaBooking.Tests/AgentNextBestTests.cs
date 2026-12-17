// card 513: next_best_showing, points_to_next_tier and the date range of list_showings (owner: akilesh)
// red first: Tools only has the first arms, so these are refused as unknown arms or give the old list_showings answer.
// the names below are the contract the tests ask for, they are not in the card, so Shankar and Divyesh must agree:
//   next_best_showing   showing_id, seat_count   -> the nearest other showing of the same film, then of the same genre,
//                       that still has seat_count seats together in one row. the answer starts like list_showings: "id | screen n | time | Rs price"
//                       nothing found: a clear message that contains "no showing"
//   points_to_next_tier showing_id, seat_codes   -> members only. points needed for the next tier and the points this booking earns.
//                       a Gold member is told they are at the top tier
//   list_showings       film_id, from, to        -> dates as yyyy-MM-dd. a range in the past, from after to, or longer than 14 days is "bad input"
using CinemaBooking.Agent;
using CinemaBooking.DataStructures;
using CinemaBooking.Models;
using CinemaBooking.Services;
using CinemaBooking.Tests.Fakes;

namespace CinemaBooking.Tests;

[TestClass]
public class AgentNextBestTests
{
    private const string REFUSED_TEXT = "this is not allowed for your role";

    private HashTable<int, Film> _films = null!;
    private ShowingTable _showing_table = null!;
    private FakeDatabase _database = null!;
    private FakeUserRepository _users = null!;
    private Tools _tools = null!;

    private static readonly DateTime TODAY = DateTime.Today;

    // films: 3 Jaws and 5 Alien (Thriller), 6 Heat (Action).
    // showings: 2 Jaws tomorrow 18:00, 7 Jaws tomorrow 20:00, 8 Jaws in 3 days, 9 Alien tomorrow 18:30, 10 Heat tomorrow 18:15
    [TestInitialize]
    public void Setup()
    {
        _films = new HashTable<int, Film>();
        _showing_table = new ShowingTable();
        _database = new FakeDatabase();
        _users = new FakeUserRepository();

        _films.Add(3, new Film(3, "Jaws", "Thriller", 1975, 124, 12, "a shark", ""));
        _films.Add(5, new Film(5, "Alien", "Thriller", 1979, 117, 15, "in space", ""));
        _films.Add(6, new Film(6, "Heat", "Action", 1995, 170, 15, "a heist", ""));

        AddShowing(2, 3, TODAY.AddDays(1).AddHours(18));
        AddShowing(7, 3, TODAY.AddDays(1).AddHours(20));
        AddShowing(8, 3, TODAY.AddDays(3).AddHours(18));
        AddShowing(9, 5, TODAY.AddDays(1).AddHours(18.5));
        AddShowing(10, 6, TODAY.AddDays(1).AddHours(18.25));

        _tools = new Tools(new FilmService(_films), new ShowingService(_showing_table),
            new BookingService(_database, _showing_table), _database, _users);
    }

    private void AddShowing(int showing_id, int film_id, DateTime starts_at)
    {
        _showing_table.AddShowing(new Showing(showing_id, film_id, 1, starts_at, 200m, new SeatGrid(8, 12)));
    }

    private static string[] AllSeats()
    {
        string[] codes = new string[96];
        for (int index = 0; index < codes.Length; index++)
        {
            codes[index] = (char)('A' + index / 12) + ((index % 12) + 1).ToString();
        }
        return codes;
    }

    // every seat of the showing is taken
    private void SoldOut(int showing_id)
    {
        Assert.IsTrue(_showing_table.GetGrid(showing_id)!.BookSeats(AllSeats()), "setup: sold out " + showing_id);
    }

    // only these seats stay free
    private void LeaveFree(int showing_id, params string[] free_codes)
    {
        string[] taken = new string[96 - free_codes.Length];
        int next = 0;
        string[] all = AllSeats();
        for (int index = 0; index < all.Length; index++)
        {
            if (Array.IndexOf(free_codes, all[index]) < 0)
            {
                taken[next] = all[index];
                next++;
            }
        }
        Assert.IsTrue(_showing_table.GetGrid(showing_id)!.BookSeats(taken), "setup: leave free " + showing_id);
    }

    private static AgentSession Guest()
    {
        return new AgentSession(Role.Guest, null);
    }

    private string NextBest(string showing_id, string seat_count)
    {
        AgentInput[] inputs = { new AgentInput("showing_id", showing_id), new AgentInput("seat_count", seat_count) };
        return _tools.Run("next_best_showing", inputs, Guest());
    }

    // ---------- next_best_showing ----------

    // sold out: the nearest other showing of the same film (7 is 2 hours later, 8 is 2 days later)
    [TestMethod]
    public void NextBest_SoldOut_GivesTheNearestShowingOfTheSameFilm()
    {
        SoldOut(2);

        string result = NextBest("2", "2");

        Assert.IsTrue(result.StartsWith("7 | "), result);
    }

    // the same film has no showing with room, so the same genre is tried (Alien is a Thriller, Heat is not)
    [TestMethod]
    public void NextBest_SameFilmFull_FallsBackToTheSameGenre()
    {
        SoldOut(2);
        SoldOut(7);
        SoldOut(8);

        string result = NextBest("2", "2");

        Assert.IsTrue(result.StartsWith("9 | "), result);
        StringAssert.Contains(result, "Alien");
    }

    // a showing that has two free seats that are not next to each other is not good enough for two seats
    [TestMethod]
    public void NextBest_ShowingWithOnlySeparateSeats_IsSkipped()
    {
        SoldOut(2);
        LeaveFree(7, "A1", "A3");

        string result = NextBest("2", "2");

        Assert.IsTrue(result.StartsWith("8 | "), result);
    }

    // a showing that has started is never offered
    [TestMethod]
    public void NextBest_ShowingThatHasStarted_IsNeverOffered()
    {
        SoldOut(2);
        AddShowing(11, 3, TODAY.AddDays(-1).AddHours(20));

        string result = NextBest("2", "2");

        Assert.IsFalse(result.StartsWith("11 | "), result);
        Assert.IsTrue(result.StartsWith("7 | "), result);
    }

    // nothing found: a clear message and no crash
    [TestMethod]
    public void NextBest_NothingHasRoom_SaysSo()
    {
        SoldOut(2);
        SoldOut(7);
        SoldOut(8);
        SoldOut(9);
        SoldOut(10);

        string result = NextBest("2", "2");

        StringAssert.Contains(result, "no showing");
    }

    [TestMethod]
    [DataRow("abc")]
    [DataRow("0")]
    [DataRow("-1")]
    [DataRow("")]
    public void NextBest_BadSeatCount_IsBadInput(string seat_count)
    {
        string result = NextBest("2", seat_count);

        StringAssert.StartsWith(result, "bad input");
        Assert.AreEqual("agent_bad_input", _users.AuditRows[0].Action);
    }

    [TestMethod]
    public void NextBest_UnknownShowing_SaysNotFound()
    {
        StringAssert.Contains(NextBest("999", "2"), "not found");
    }

    // ---------- points_to_next_tier ----------

    private string Points(AgentSession session, string showing_id = "2", string seat_codes = "A1,A2")
    {
        AgentInput[] inputs = { new AgentInput("showing_id", showing_id), new AgentInput("seat_codes", seat_codes) };
        return _tools.Run("points_to_next_tier", inputs, session);
    }

    private AgentSession Member(Tier tier, int lifetime_points)
    {
        int member_id = _database.SaveMember(new Member(0, "Ann Lee", "ann@example.com", "57123456",
            tier, lifetime_points, lifetime_points, new DateTime(2026, 1, 1)));
        return new AgentSession(Role.Customer, member_id, 7);
    }

    // a guest has no points, so the arm is refused
    [TestMethod]
    public void Points_Guest_IsRefused()
    {
        Assert.AreEqual(REFUSED_TEXT, Points(Guest()));
    }

    // Standard with 40 points needs 60 more for Silver. Rs 400 at one point for every Rs 10 earns 40
    [TestMethod]
    public void Points_StandardMember_NeedsPointsForSilverAndShowsWhatTheBookingEarns()
    {
        string result = Points(Member(Tier.Standard, 40));

        StringAssert.Contains(result, "60");
        StringAssert.Contains(result, "Silver");
        StringAssert.Contains(result, "40");
    }

    // Silver with 250 points needs 50 more for Gold. Rs 400 less 5 percent is Rs 380, at 1.25 points for Rs 10 earns 47
    [TestMethod]
    public void Points_SilverMember_NeedsPointsForGold()
    {
        string result = Points(Member(Tier.Silver, 250));

        StringAssert.Contains(result, "50");
        StringAssert.Contains(result, "Gold");
        StringAssert.Contains(result, "47");
    }

    // Gold has no next tier
    [TestMethod]
    public void Points_GoldMember_IsToldTheyAreAtTheTopTier()
    {
        string result = Points(Member(Tier.Gold, 400));

        StringAssert.Contains(result.ToLower(), "top tier");
    }

    [TestMethod]
    public void Points_MemberIdSentByTheAi_IsIgnored()
    {
        Member(Tier.Gold, 400);
        AgentInput[] inputs = { new AgentInput("showing_id", "2"), new AgentInput("seat_codes", "A1"),
            new AgentInput("member_id", "1") };

        string result = _tools.Run("points_to_next_tier", inputs, Guest());

        Assert.AreEqual(REFUSED_TEXT, result);
    }

    // ---------- list_showings with a date range ----------

    private string Range(string from, string to)
    {
        AgentInput[] inputs = { new AgentInput("film_id", "3"), new AgentInput("from", from), new AgentInput("to", to) };
        return _tools.Run("list_showings", inputs, Guest());
    }

    private static string Day(int days_from_today)
    {
        return TODAY.AddDays(days_from_today).ToString("yyyy-MM-dd");
    }

    // film 3 has showings tomorrow (2 and 7) and in 3 days (8)
    [TestMethod]
    public void ListShowings_Range_GivesOnlyTheShowingsInside()
    {
        string result = Range(Day(0), Day(2));

        StringAssert.Contains(result, "2 | ");
        StringAssert.Contains(result, "7 | ");
        Assert.IsFalse(result.Contains("8 | "), result);
    }

    [TestMethod]
    public void ListShowings_RangeWithNoShowing_SaysNoneFound()
    {
        StringAssert.Contains(Range(Day(5), Day(6)), "no showings found");
    }

    // the range is for the future: a range that is all in the past is refused
    [TestMethod]
    public void ListShowings_RangeInThePast_IsBadInput()
    {
        StringAssert.StartsWith(Range(Day(-3), Day(-1)), "bad input");
    }

    [TestMethod]
    public void ListShowings_FromAfterTo_IsBadInput()
    {
        StringAssert.StartsWith(Range(Day(5), Day(2)), "bad input");
    }

    // 14 days is the longest range, 15 is refused
    [TestMethod]
    public void ListShowings_RangeOf14Days_IsAccepted()
    {
        string result = Range(Day(0), Day(14));

        Assert.IsTrue(result.Contains("Jaws"), result);
        Assert.IsFalse(result.StartsWith("bad input"), result);
    }

    [TestMethod]
    public void ListShowings_RangeOf15Days_IsBadInput()
    {
        StringAssert.StartsWith(Range(Day(0), Day(15)), "bad input");
    }

    // the ai must turn "tomorrow evening" into dates, our code never reads words
    [TestMethod]
    [DataRow("tomorrow", "tomorrow evening")]
    [DataRow("2026-13-45", "2026-14-01")]
    public void ListShowings_RangeThatIsNotDates_IsBadInput(string from, string to)
    {
        string result = Range(from, to);

        StringAssert.StartsWith(result, "bad input");
        Assert.AreEqual("agent_bad_input", _users.AuditRows[0].Action);
    }
}
