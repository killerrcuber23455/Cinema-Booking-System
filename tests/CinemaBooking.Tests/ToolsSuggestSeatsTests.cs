// tests for the suggest_seats arm: up to 3 blocks of seats, ranked, never a taken seat, saves nothing (owner: shankar)
// written before the code for card 511, so they fail first (red) and pass after (green)
// they use the fakes and never call the real api
using CinemaBooking.Agent;
using CinemaBooking.DataStructures;
using CinemaBooking.Models;
using CinemaBooking.Services;
using CinemaBooking.Tests.Fakes;

namespace CinemaBooking.Tests;

[TestClass]
public class ToolsSuggestSeatsTests
{
    private const string BAD_SHOWING_ID = "bad input: showing_id must be a number";
    private const string BAD_SEAT_COUNT = "bad input: seat_count must be a number from 1 to 6";
    private const string NO_SHOWING = "bad input: this showing does not exist";
    private const string NO_SEATS = "no seats together";
    private const string REFUSED_TEXT = "this is not allowed for your role";

    private static readonly DateTime LATER = new DateTime(2099, 1, 5, 18, 0, 0);
    private static readonly DateTime PAST = new DateTime(2020, 1, 5, 18, 0, 0);

    private readonly HashTable<int, Film> _films = new HashTable<int, Film>();
    private readonly FakeUserRepository _user_repository = new FakeUserRepository();
    private readonly ShowingTable _showing_table = new ShowingTable();

    private SeatGrid AddShowing(int showing_id, DateTime starts_at, SeatGrid grid)
    {
        _showing_table.AddShowing(new Showing(showing_id, 1, 1, starts_at, 200m, grid));
        return grid;
    }

    private Tools MakeTools()
    {
        FakeDatabase database = new FakeDatabase();

        return new Tools(new FilmService(_films), new ShowingService(_showing_table),
            new BookingService(database, _showing_table), database, _user_repository);
    }

    private static string Suggest(Tools tools, string showing_id, string seat_count)
    {
        AgentInput[] inputs = { new AgentInput("showing_id", showing_id), new AgentInput("seat_count", seat_count) };
        return tools.Run("suggest_seats", inputs, new AgentSession(Role.Guest, null));
    }

    [TestMethod]
    public void Run_SuggestSeats_TwoSeats_GivesTheThreeBestBlocks()
    {
        AddShowing(4, LATER, new SeatGrid(8, 12));

        string result = Suggest(MakeTools(), "4", "2");

        // D6 D7 and E6 E7 tie on the score, the earlier row wins, only the first line is the better spot
        Assert.AreEqual("D6, D7 | together, with space, better spot\n"
            + "E6, E7 | together, with space\n"
            + "D5, D6 | together, with space", result);
    }

    [TestMethod]
    public void Run_SuggestSeats_ThreeSeats_GivesTheThreeBestBlocks()
    {
        AddShowing(4, LATER, new SeatGrid(8, 12));

        string result = Suggest(MakeTools(), "4", "3");

        Assert.AreEqual("D5, D6, D7 | together, with space, better spot\n"
            + "D6, D7, D8 | together, with space\n"
            + "E5, E6, E7 | together, with space", result);
    }

    [TestMethod]
    public void Run_SuggestSeats_OneSeat_IsAllowed()
    {
        AddShowing(4, LATER, new SeatGrid(8, 12));

        string result = Suggest(MakeTools(), "4", "1");

        Assert.AreEqual("D6 | together, with space, better spot\n"
            + "D7 | together, with space\n"
            + "E6 | together, with space", result);
    }

    // the biggest block is seats 4 to 9, so six seats fit only there
    [TestMethod]
    public void Run_SuggestSeats_SixSeats_UsesTheMiddleBlockOfEachRow()
    {
        AddShowing(4, LATER, new SeatGrid(8, 12));

        string result = Suggest(MakeTools(), "4", "6");

        Assert.AreEqual("D4, D5, D6, D7, D8, D9 | together, with space, better spot\n"
            + "E4, E5, E6, E7, E8, E9 | together, with space\n"
            + "C4, C5, C6, C7, C8, C9 | together, with space", result);
    }

    // D5 and D8 are taken, so D6 D7 has no free seat on both sides: no "with space" for it
    [TestMethod]
    public void Run_SuggestSeats_BlockWithoutSpace_DoesNotSaySoButCanBeTheBetterSpot()
    {
        SeatGrid grid = AddShowing(4, LATER, new SeatGrid(8, 12));
        Assert.IsTrue(grid.BookSeats(new string[] { "D5", "D8" }));

        string result = Suggest(MakeTools(), "4", "2");

        Assert.AreEqual("D6, D7 | together, better spot\n"
            + "E6, E7 | together, with space\n"
            + "E5, E6 | together, with space", result);
    }

    [TestMethod]
    public void Run_SuggestSeats_NeverSuggestsATakenSeat()
    {
        SeatGrid grid = AddShowing(4, LATER, new SeatGrid(8, 12));
        Assert.IsTrue(grid.BookSeats(new string[] { "D6", "D7", "E6", "E7" }));

        string result = Suggest(MakeTools(), "4", "2");
        string[] lines = result.Split('\n');

        Assert.AreEqual(3, lines.Length);

        for (int line_index = 0; line_index < lines.Length; line_index++)
        {
            string[] seats = lines[line_index].Split(" | ")[0].Split(", ");

            for (int seat_index = 0; seat_index < seats.Length; seat_index++)
            {
                Assert.IsTrue(grid.IsSeatFree(seats[seat_index]), lines[line_index]);
            }
        }
    }

    // the arm only suggests, the person books through prepare_booking and the details page
    [TestMethod]
    public void Run_SuggestSeats_SavesNothing()
    {
        SeatGrid grid = AddShowing(4, LATER, new SeatGrid(8, 12));
        Assert.IsTrue(grid.BookSeats(new string[] { "A1" }));
        Tools tools = MakeTools();

        Suggest(tools, "4", "2");

        CollectionAssert.AreEqual(new string[] { "A1" }, grid.ListTakenSeats());
        Assert.IsNull(tools.LastProposal);
        Assert.AreEqual(1, _user_repository.AuditRows.Count);
    }

    [TestMethod]
    public void Run_SuggestSeats_OnlyOneBlock_GivesOneLine()
    {
        AddShowing(4, LATER, new SeatGrid(1, 12));

        string result = Suggest(MakeTools(), "4", "6");

        Assert.AreEqual("A4, A5, A6, A7, A8, A9 | together, with space, better spot", result);
    }

    [TestMethod]
    public void Run_SuggestSeats_NoBlockFits_SaysNoSeatsTogether()
    {
        SeatGrid grid = AddShowing(4, LATER, new SeatGrid(1, 12));
        Assert.IsTrue(grid.BookSeats(new string[] { "A6" }));

        Assert.AreEqual(NO_SEATS, Suggest(MakeTools(), "4", "6"));
    }

    [TestMethod]
    public void Run_SuggestSeats_BadSeatCount_IsBadInputAndAudited()
    {
        AddShowing(4, LATER, new SeatGrid(8, 12));
        Tools tools = MakeTools();
        string[] bad_counts = { "0", "7", "-1", "two", "", "2.5" };

        for (int index = 0; index < bad_counts.Length; index++)
        {
            Assert.AreEqual(BAD_SEAT_COUNT, Suggest(tools, "4", bad_counts[index]), "count '" + bad_counts[index] + "'");
        }

        Assert.AreEqual(bad_counts.Length, _user_repository.AuditRows.Count);
        Assert.AreEqual("agent_bad_input", _user_repository.AuditRows[0].Action);
        Assert.AreEqual("suggest_seats", _user_repository.AuditRows[0].Details);
    }

    [TestMethod]
    public void Run_SuggestSeats_MissingOrBadShowingId_IsBadInput()
    {
        AddShowing(4, LATER, new SeatGrid(8, 12));
        Tools tools = MakeTools();
        AgentSession guest = new AgentSession(Role.Guest, null);

        Assert.AreEqual(BAD_SHOWING_ID, tools.Run("suggest_seats", new AgentInput[0], guest));
        Assert.AreEqual(BAD_SHOWING_ID, Suggest(tools, "abc", "2"));
        Assert.AreEqual(BAD_SHOWING_ID, Suggest(tools, "0", "2"));
        Assert.AreEqual(BAD_SEAT_COUNT, tools.Run("suggest_seats", new AgentInput[] { new AgentInput("showing_id", "4") }, guest));
    }

    [TestMethod]
    public void Run_SuggestSeats_UnknownShowing_IsBadInput()
    {
        Assert.AreEqual(NO_SHOWING, Suggest(MakeTools(), "99", "2"));
        Assert.AreEqual("agent_bad_input", _user_repository.AuditRows[0].Action);
        Assert.AreEqual("suggest_seats", _user_repository.AuditRows[0].Details);
    }

    [TestMethod]
    public void Run_SuggestSeats_StartedShowing_SaysStarted()
    {
        AddShowing(4, PAST, new SeatGrid(8, 12));

        Assert.AreEqual("this showing has already started", Suggest(MakeTools(), "4", "2"));
    }

    [TestMethod]
    public void Run_SuggestSeats_EveryRole_IsAllowed()
    {
        AddShowing(4, LATER, new SeatGrid(8, 12));
        Tools tools = MakeTools();
        Role[] roles = { Role.Guest, Role.Customer, Role.Staff, Role.Admin };
        AgentInput[] inputs = { new AgentInput("showing_id", "4"), new AgentInput("seat_count", "2") };

        for (int index = 0; index < roles.Length; index++)
        {
            string result = tools.Run("suggest_seats", inputs, new AgentSession(roles[index], null));

            Assert.AreEqual("D6, D7 | together, with space, better spot", result.Split('\n')[0], roles[index].ToString());
        }
    }

    [TestMethod]
    public void Run_SuggestSeats_RoleThatDoesNotExist_IsRefused()
    {
        AddShowing(4, LATER, new SeatGrid(8, 12));
        AgentInput[] inputs = { new AgentInput("showing_id", "4"), new AgentInput("seat_count", "2") };

        string result = MakeTools().Run("suggest_seats", inputs, new AgentSession((Role)99, null));

        Assert.AreEqual(REFUSED_TEXT, result);
        Assert.AreEqual("suggest_seats", _user_repository.AuditRows[0].Details);
    }

    [TestMethod]
    public void Run_SuggestSeats_SignedIn_WritesAuditRow()
    {
        AddShowing(4, LATER, new SeatGrid(8, 12));
        AgentInput[] inputs = { new AgentInput("showing_id", "4"), new AgentInput("seat_count", "2") };

        MakeTools().Run("suggest_seats", inputs, new AgentSession(Role.Customer, 3, 7));

        Assert.AreEqual(1, _user_repository.AuditRows.Count);
        Assert.AreEqual(7, _user_repository.AuditRows[0].UserId);
        Assert.AreEqual("agent_done", _user_repository.AuditRows[0].Action);
        Assert.AreEqual("suggest_seats, 3 suggestions", _user_repository.AuditRows[0].Details);
    }

    [TestMethod]
    public void ListArms_IncludesSuggestSeatsWithItsTwoInputs()
    {
        ArmInfo[] arms = MakeTools().ListArms();
        ArmInfo? found = null;

        for (int index = 0; index < arms.Length; index++)
        {
            if (arms[index].Name == "suggest_seats")
            {
                found = arms[index];
            }
        }

        Assert.IsNotNull(found);
        Assert.AreEqual(2, found.InputNames.Length);
        Assert.AreEqual("showing_id", found.InputNames[0]);
        Assert.AreEqual("seat_count", found.InputNames[1]);
        Assert.AreNotEqual("", found.Description);
    }
}
