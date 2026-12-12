// tests for card 512: the budget of prepare_booking (owner: shankar)
// written before the code (red). max_total is an optional input: a total above it never becomes a proposal.
// the three guard tests pass on purpose: a budget that is big enough, or no budget, changes nothing
using CinemaBooking.Agent;
using CinemaBooking.DataStructures;
using CinemaBooking.Models;
using CinemaBooking.Services;
using CinemaBooking.Tests.Fakes;

namespace CinemaBooking.Tests;

[TestClass]
public class PrepareBookingBudgetTests
{
    private const int FILM_ID = 3;
    private const int SHOWING_ID = 1;
    private static readonly DateTime LATER = new DateTime(2099, 1, 5, 18, 0, 0);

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

        _films.Add(FILM_ID, new Film(FILM_ID, "Jaws", "Thriller", 1975, 120, 12, "a film", ""));
        _showing_table.AddShowing(new Showing(SHOWING_ID, FILM_ID, 1, LATER, 200m, new SeatGrid(8, 12)));
        _member_id = _database.SaveMember(new Member(0, "Ann Lee", "ann@example.com", "57123456", Tier.Standard, 0, 0, new DateTime(2026, 1, 1)));

        _tools = new Tools(new FilmService(_films), new ShowingService(_showing_table),
            new BookingService(_database, _showing_table), _database, _users);
    }

    private AgentSession Member()
    {
        return new AgentSession(Role.Customer, _member_id, 7);
    }

    // two seats at Rs 200 each, so the total is Rs 400.00
    private string Prepare(string? max_total)
    {
        AgentInput[] inputs = max_total == null
            ? new AgentInput[] { new AgentInput("showing_id", SHOWING_ID.ToString()), new AgentInput("seat_codes", "A1,A2") }
            : new AgentInput[] { new AgentInput("showing_id", SHOWING_ID.ToString()), new AgentInput("seat_codes", "A1,A2"), new AgentInput("max_total", max_total) };

        return _tools.Run("prepare_booking", inputs, Member());
    }

    // a budget below the total (red)

    [TestMethod]
    public void MaxTotal_BelowTheTotal_MakesNoProposalAndSaysWhy()
    {
        string result = Prepare("300");

        Assert.IsNull(_tools.LastProposal);
        Assert.IsTrue(result.Contains("above the budget"), result);
        Assert.IsTrue(result.Contains("Rs 400.00"), result);
        Assert.IsTrue(result.Contains("Rs 300.00"), result);
    }

    [TestMethod]
    [DataRow("abc")]
    [DataRow("0")]
    [DataRow("-5")]
    public void MaxTotal_NotANumberAboveZero_IsBadInputAndMakesNoProposal(string max_total)
    {
        string result = Prepare(max_total);

        Assert.IsNull(_tools.LastProposal);
        Assert.IsTrue(result.Contains("bad input"), result);
    }

    // a budget that is enough, or none (guards)

    [TestMethod]
    public void MaxTotal_AboveTheTotal_StillMakesTheProposal()
    {
        string result = Prepare("500");

        Assert.IsNotNull(_tools.LastProposal);
        Assert.IsTrue(result.StartsWith("proposal, not booked yet"), result);
    }

    [TestMethod]
    public void MaxTotal_EqualToTheTotal_StillMakesTheProposal()
    {
        Prepare("400");

        Assert.IsNotNull(_tools.LastProposal);
    }

    [TestMethod]
    public void NoMaxTotal_WorksAsBefore()
    {
        string result = Prepare(null);

        Assert.IsNotNull(_tools.LastProposal);
        Assert.IsTrue(result.StartsWith("proposal, not booked yet"), result);
    }
}
