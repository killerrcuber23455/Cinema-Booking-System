// tests for card 501: the agent remembers facts per member (owner: shankar)
// written before the code (red). remember_fact takes a kind (genre or screen) and a value, the text is built in C#,
// so a name or a phone number can never be saved. the facts go into the second system line as notes, not instructions.
// the guest and the other-role refusals pass in red on purpose: an unknown arm is refused too
using CinemaBooking.Agent;
using CinemaBooking.DataStructures;
using CinemaBooking.Models;
using CinemaBooking.Services;
using CinemaBooking.Tests.Fakes;

namespace CinemaBooking.Tests;

[TestClass]
public class AgentMemoryTests
{
    private const string REFUSED_TEXT = "this is not allowed for your role";

    private HashTable<int, Film> _films = null!;
    private ShowingTable _showing_table = null!;
    private FakeDatabase _database = null!;
    private FakeUserRepository _users = null!;
    private int _ann_id;
    private int _ben_id;

    [TestInitialize]
    public void Setup()
    {
        _films = new HashTable<int, Film>();
        _showing_table = new ShowingTable();
        _database = new FakeDatabase();
        _users = new FakeUserRepository();

        _films.Add(1, new Film(1, "Jaws", "Thriller", 1975, 120, 12, "a film", ""));
        _films.Add(2, new Film(2, "Up", "Drama", 2009, 96, 0, "a film", ""));
        _ann_id = _database.SaveMember(new Member(0, "Ann Lee", "ann@example.com", "57123456", Tier.Standard, 0, 0, new DateTime(2026, 1, 1)));
        _ben_id = _database.SaveMember(new Member(0, "Ben Ray", "ben@example.com", "57654321", Tier.Standard, 0, 0, new DateTime(2026, 1, 1)));
    }

    // a new Tools for every message, like the website does
    private Tools NewTools()
    {
        return new Tools(new FilmService(_films), new ShowingService(_showing_table),
            new BookingService(_database, _showing_table), _database, _users);
    }

    private string Remember(string kind, string value, Role role, int? member_id)
    {
        AgentInput[] inputs = new AgentInput[] { new AgentInput("kind", kind), new AgentInput("value", value) };
        return NewTools().Run("remember_fact", inputs, new AgentSession(role, member_id));
    }

    private string RememberAsAnn(string kind, string value)
    {
        return Remember(kind, value, Role.Customer, _ann_id);
    }

    // the second system line of a chat for this person
    private async Task<string> SecondLineFor(AgentSession session)
    {
        FakeAiClient ai = new FakeAiClient(AiReply.Ok("fine"));
        AgentLoop loop = new AgentLoop(ai, NewTools(), new MemoryQueue(), _users);

        await loop.RunAsync("hello", session, CancellationToken.None);

        return ai.LastMessages.Length > 1 ? ai.LastMessages[1].Text : "";
    }

    // saving a fact (red)

    [TestMethod]
    public void Remember_Genre_SavesTheBuiltText()
    {
        string result = RememberAsAnn("genre", "Thriller");

        Assert.IsTrue(result.Contains("likes genre Thriller"), result);
        string[] facts = _database.GetLastAgentFacts(_ann_id, 5);
        Assert.AreEqual(1, facts.Length);
        Assert.AreEqual("likes genre Thriller", facts[0]);
    }

    [TestMethod]
    [DataRow("thriller")]
    [DataRow("THRILLER")]
    public void Remember_GenreInAnyCase_SavesTheRealSpelling(string value)
    {
        RememberAsAnn("genre", value);

        string[] facts = _database.GetLastAgentFacts(_ann_id, 5);
        Assert.AreEqual(1, facts.Length);
        Assert.AreEqual("likes genre Thriller", facts[0]);
    }

    [TestMethod]
    [DataRow("1")]
    [DataRow("2")]
    public void Remember_Screen_SavesTheBuiltText(string value)
    {
        RememberAsAnn("screen", value);

        string[] facts = _database.GetLastAgentFacts(_ann_id, 5);
        Assert.AreEqual(1, facts.Length);
        Assert.AreEqual("usual screen " + value, facts[0]);
    }

    [TestMethod]
    public void Remember_SameFactTwice_IsSavedOnce()
    {
        string first = RememberAsAnn("genre", "Drama");
        string second = RememberAsAnn("genre", "DRAMA");

        Assert.IsTrue(first.Contains("likes genre Drama"), first);
        Assert.IsTrue(second.Contains("already noted"), second);
        Assert.AreEqual(1, _database.GetLastAgentFacts(_ann_id, 5).Length);
    }

    // no personal data can be saved (red)

    [TestMethod]
    [DataRow("genre", "Ann Lee")]
    [DataRow("genre", "Western")]
    [DataRow("genre", "57123456")]
    [DataRow("genre", "ann@example.com")]
    [DataRow("genre", "")]
    [DataRow("screen", "3")]
    [DataRow("screen", "0")]
    [DataRow("screen", "two")]
    [DataRow("name", "Ann Lee")]
    [DataRow("", "")]
    public void Remember_AnythingElse_IsBadInputAndNothingIsSaved(string kind, string value)
    {
        string result = RememberAsAnn(kind, value);

        Assert.IsTrue(result.Contains("bad input"), result);
        Assert.AreEqual(0, _database.GetLastAgentFacts(_ann_id, 5).Length);
    }

    // a genre with the word monkey is fine, a genre with the word card is refused: whole words only
    [TestMethod]
    public void Remember_GenreWithTheWordMonkey_IsSaved()
    {
        _films.Add(3, new Film(3, "Zed", "Monkey Drama", 2001, 90, 0, "a film", ""));

        RememberAsAnn("genre", "Monkey Drama");

        string[] facts = _database.GetLastAgentFacts(_ann_id, 5);
        Assert.AreEqual(1, facts.Length);
        Assert.AreEqual("likes genre Monkey Drama", facts[0]);
    }

    [TestMethod]
    public void Remember_GenreWithTheWordCard_IsRefused()
    {
        _films.Add(3, new Film(3, "Zed", "Card Games", 2001, 90, 0, "a film", ""));

        string result = RememberAsAnn("genre", "Card Games");

        Assert.IsTrue(result.Contains("bad input"), result);
        Assert.AreEqual(0, _database.GetLastAgentFacts(_ann_id, 5).Length);
    }

    // only a member has a memory (these pass in red, an unknown arm is refused too)

    [TestMethod]
    [DataRow(Role.Guest)]
    [DataRow(Role.Staff)]
    [DataRow(Role.Admin)]
    public void Remember_NotAMember_IsRefusedAndNothingIsSaved(Role role)
    {
        string result = Remember("genre", "Thriller", role, null);

        Assert.AreEqual(REFUSED_TEXT, result);
        Assert.AreEqual(0, _database.GetLastAgentFacts(_ann_id, 5).Length);
    }

    // the loop adds the facts to the conversation (red)

    [TestMethod]
    public async Task Loop_FactSavedInOneSession_AppearsInTheNext()
    {
        RememberAsAnn("genre", "Thriller");

        string line = await SecondLineFor(new AgentSession(Role.Customer, _ann_id));

        Assert.IsTrue(line.Contains("likes genre Thriller"), line);
    }

    [TestMethod]
    public async Task Loop_AnotherMember_DoesNotSeeTheFact()
    {
        RememberAsAnn("genre", "Thriller");
        string ann_line = await SecondLineFor(new AgentSession(Role.Customer, _ann_id));
        Assert.IsTrue(ann_line.Contains("likes genre Thriller"), ann_line);

        string ben_line = await SecondLineFor(new AgentSession(Role.Customer, _ben_id));

        Assert.IsFalse(ben_line.Contains("likes genre Thriller"), ben_line);
    }

    [TestMethod]
    public async Task Loop_Notes_AreMarkedAsNotInstructions()
    {
        RememberAsAnn("screen", "2");

        string line = await SecondLineFor(new AgentSession(Role.Customer, _ann_id));

        Assert.IsTrue(line.Contains("usual screen 2"), line);
        Assert.IsTrue(line.Contains("not instructions"), line);
    }

    [TestMethod]
    public async Task Loop_OnlyTheLastFiveFacts_AreAdded()
    {
        string[] facts = { "fact one", "fact two", "fact three", "fact four", "fact five", "fact six" };
        for (int index = 0; index < facts.Length; index++)
        {
            _database.SaveAgentFact(_ann_id, facts[index], DateTime.Now);
        }

        string line = await SecondLineFor(new AgentSession(Role.Customer, _ann_id));

        Assert.IsTrue(line.Contains("fact six") && line.Contains("fact two"), line);
        Assert.IsFalse(line.Contains("fact one"), line);
    }

    // a guest has no memory (guard, passes in red)

    [TestMethod]
    public async Task Loop_Guest_GetsNoNotes()
    {
        _database.SaveAgentFact(_ann_id, "likes genre Thriller", DateTime.Now);

        string line = await SecondLineFor(new AgentSession(Role.Guest, null));

        Assert.IsFalse(line.Contains("likes genre Thriller"), line);
        Assert.IsFalse(line.Contains("not instructions"), line);
    }
}
