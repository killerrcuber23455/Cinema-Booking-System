// card 375: tests for the agent loop with the fake ai client, no real api and no network (owner: akilesh)
// they run against the real AgentLoop (card 410, shankar). the MemoryQueue tests need no loop.
using CinemaBooking.Agent;
using CinemaBooking.Data;
using CinemaBooking.DataStructures;
using CinemaBooking.Models;
using CinemaBooking.Services;
using CinemaBooking.Tests.Fakes;

namespace CinemaBooking.Tests;

[TestClass]
public class AgentLoopMemoryTests
{
    // far in the future, so the test never goes out of date
    private static readonly DateTime LATER = new DateTime(2099, 1, 5, 18, 0, 0);

    private FakeDatabase _database = null!;
    private FakeUserRepository _users = null!;
    private MemoryQueue _memory = null!;
    private Tools _tools = null!;

    [TestInitialize]
    public void Setup()
    {
        _database = new FakeDatabase();
        _users = new FakeUserRepository();
        _memory = new MemoryQueue();

        // film 3 is for all ages, so a guest with no date of birth can get a proposal for showing 2
        HashTable<int, Film> films = new HashTable<int, Film>();
        films.Add(3, new Film(3, "Matrix", "Sci-Fi", 1999, 136, 0, "a film", ""));
        ShowingTable showing_table = new ShowingTable();
        showing_table.AddShowing(new Showing(2, 3, 1, LATER, 200m, new SeatGrid(8, 12)));
        FilmService film_service = new FilmService(films);
        ShowingService showing_service = new ShowingService(showing_table);
        BookingService booking_service = new BookingService(_database, showing_table);
        _tools = new Tools(film_service, showing_service, booking_service, _database, _users);
    }

    private AgentLoop MakeLoop(FakeAiClient ai_client)
    {
        return new AgentLoop(ai_client, _tools, _memory, _users);
    }

    // short timeouts so the timeout test does not wait a whole minute
    private AgentLoop MakeLoop(FakeAiClient ai_client, int api_milliseconds, int total_milliseconds)
    {
        return new AgentLoop(ai_client, _tools, _memory, _users,
            TimeSpan.FromMilliseconds(api_milliseconds), TimeSpan.FromMilliseconds(total_milliseconds));
    }

    private static AgentSession Guest()
    {
        return new AgentSession(Role.Guest, null);
    }

    private static AiReply SearchFilms()
    {
        return AiReply.ArmCall("search_films", new AgentInput[] { new AgentInput("title", "matrix") });
    }

    private bool HasAudit(string action)
    {
        for (int index = 0; index < _users.AuditRows.Count; index++)
        {
            if (_users.AuditRows[index].Action == action)
            {
                return true;
            }
        }
        return false;
    }

    // AGENT-22
    [TestMethod]
    public async Task RunAsync_PlainTextReply_EndsAfterOneCall()
    {
        FakeAiClient ai_client = new FakeAiClient(AiReply.Ok("hello, how can I help?"));

        AgentResult result = await MakeLoop(ai_client).RunAsync("hi", Guest(), CancellationToken.None);

        Assert.AreEqual("hello, how can I help?", result.Text);
        Assert.IsNull(result.Proposal);
        Assert.AreEqual(1, ai_client.CallCount);
    }

    // AGENT-21: the fake asks for a tool every time, the last reply is repeated
    [TestMethod]
    public async Task RunAsync_AiAlwaysAsksForATool_StopsAtMaxSteps()
    {
        FakeAiClient ai_client = new FakeAiClient(SearchFilms());

        AgentResult result = await MakeLoop(ai_client).RunAsync("find films", Guest(), CancellationToken.None);

        Assert.AreEqual(AgentLoop.MAX_STEPS, ai_client.CallCount);
        Assert.IsFalse(string.IsNullOrWhiteSpace(result.Text));
        Assert.IsNull(result.Proposal);
    }

    // AGENT-25
    [TestMethod]
    public async Task RunAsync_ApiFails_ReturnsItsMessageAndWritesAudit()
    {
        FakeAiClient ai_client = new FakeAiClient(AiReply.Fail("the AI is busy, please wait a minute and try again"));

        AgentResult result = await MakeLoop(ai_client).RunAsync("hi", Guest(), CancellationToken.None);

        Assert.AreEqual("the AI is busy, please wait a minute and try again", result.Text);
        Assert.IsTrue(HasAudit("agent_api_failed"));
        Assert.AreEqual(1, ai_client.CallCount);
    }

    // AGENT-23
    [TestMethod]
    public async Task RunAsync_AiAnswersTooSlowly_StopsWithAMessage()
    {
        FakeAiClient ai_client = new FakeAiClient(AiReply.Ok("late"));
        ai_client.DelayMilliseconds = 3000;

        AgentResult result = await MakeLoop(ai_client, 200, 400).RunAsync("hi", Guest(), CancellationToken.None);

        Assert.AreNotEqual("late", result.Text);
        Assert.IsFalse(string.IsNullOrWhiteSpace(result.Text));
    }

    // AGENT-24, first half: cancelled before the first call
    [TestMethod]
    public async Task RunAsync_CancelledBeforeTheFirstCall_StopsAndWritesAudit()
    {
        FakeAiClient ai_client = new FakeAiClient(AiReply.Ok("never seen"));
        CancellationTokenSource source = new CancellationTokenSource();
        source.Cancel();

        AgentResult result = await MakeLoop(ai_client).RunAsync("hi", Guest(), source.Token);

        StringAssert.Contains(result.Text, "stopped");
        Assert.AreEqual(0, ai_client.CallCount);
        Assert.IsTrue(HasAudit("agent_cancelled"));
    }

    // AGENT-33: after a proposal the loop must not ask the ai again
    [TestMethod]
    public async Task RunAsync_ReplyAsksToPrepareABooking_StopsWithoutAskingAgain()
    {
        AiReply prepare = AiReply.ArmCall("prepare_booking", new AgentInput[]
        {
            new AgentInput("showing_id", "2"),
            new AgentInput("seat_codes", "A1,A2")
        });
        FakeAiClient ai_client = new FakeAiClient(prepare, SearchFilms());

        await MakeLoop(ai_client).RunAsync("book A1 and A2", Guest(), CancellationToken.None);

        Assert.IsNotNull(_tools.LastProposal);
        Assert.AreEqual(1, ai_client.CallCount);
    }

    // AGENT-40
    [TestMethod]
    public void MemoryQueue_TwelveMessages_KeepsTheLastTenOldestFirst()
    {
        MemoryQueue memory = new MemoryQueue();
        for (int number = 1; number <= 12; number++)
        {
            Assert.IsTrue(memory.Add("user", "message " + number));
        }

        AgentMessage[] all = memory.ListAll();

        Assert.AreEqual(MemoryQueue.MEMORY_SIZE, memory.Count);
        Assert.AreEqual(10, all.Length);
        Assert.AreEqual("message 3", all[0].Text);
        Assert.AreEqual("message 12", all[9].Text);
    }

    // AGENT-41
    [TestMethod]
    public void MemoryQueue_Clear_EmptiesIt()
    {
        MemoryQueue memory = new MemoryQueue();
        memory.Add("user", "one");
        memory.Add("assistant", "two");

        memory.Clear();

        Assert.AreEqual(0, memory.Count);
        Assert.AreEqual(0, memory.ListAll().Length);
    }

    [TestMethod]
    public void MemoryQueue_EmptyRoleOrText_IsRefused()
    {
        MemoryQueue memory = new MemoryQueue();

        Assert.IsFalse(memory.Add("", "text"));
        Assert.IsFalse(memory.Add("user", "  "));
        Assert.AreEqual(0, memory.Count);
    }
}
