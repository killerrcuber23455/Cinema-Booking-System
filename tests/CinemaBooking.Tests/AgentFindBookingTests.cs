// card 375: the find_booking arm and who is allowed to see which booking (owner: akilesh)
// red first: Tools has no find_booking arm yet (card 373, shankar), so every test here is refused as an unknown arm.
// the rules come from section 2 of docs/design/ai-agent.md:
//   Guest: only a guest booking, and only with the matching email. Customer: only own bookings.
//   Staff and Admin: any booking. A wrong email, someone else's booking and an unknown reference all give the same "booking found with this reference".
using CinemaBooking.Agent;
using CinemaBooking.DataStructures;
using CinemaBooking.Models;
using CinemaBooking.Services;
using CinemaBooking.Tests.Fakes;

namespace CinemaBooking.Tests;

[TestClass]
public class AgentFindBookingTests
{
    private const string REFUSED_TEXT = "this is not allowed for your role";
    private const string NOT_FOUND = "booking found with this reference";
    private const string GUEST_REFERENCE = "CB-TEST01";
    private const string MEMBER_REFERENCE = "CB-TEST02";
    private const string OTHER_REFERENCE = "CB-TEST03";
    private const string GUEST_EMAIL = "kevin@example.com";
    private const string GUEST_PHONE = "5712 3456";
    private const string MEMBER_EMAIL = "ann@example.com";
    private const string MEMBER_PHONE = "5798 7654";

    private static readonly DateTime LATER = new DateTime(2099, 1, 5, 18, 0, 0);

    private FakeDatabase _database = null!;
    private FakeUserRepository _users = null!;
    private Tools _tools = null!;
    private int _member_id;
    private int _other_member_id;

    // film 3 Jaws with showing 2. a guest booking (A1), a booking of member 1 (B1) and a booking of member 2 (C1)
    [TestInitialize]
    public void Setup()
    {
        HashTable<int, Film> films = new HashTable<int, Film>();
        films.Add(3, new Film(3, "Jaws", "Thriller", 1975, 124, 12, "a shark", ""));
        ShowingTable showing_table = new ShowingTable();
        showing_table.AddShowing(new Showing(2, 3, 1, LATER, 200m, new SeatGrid(8, 12)));

        _database = new FakeDatabase();
        _users = new FakeUserRepository();
        _member_id = _database.SaveMember(new Member(0, "Ann Lee", MEMBER_EMAIL, MEMBER_PHONE, Tier.Standard, 0, 0, new DateTime(2026, 1, 1)));
        _other_member_id = _database.SaveMember(new Member(0, "Bob Ray", "bob@example.com", "5711 1111", Tier.Standard, 0, 0, new DateTime(2026, 1, 1)));

        _database.SaveBooking(new Booking(0, GUEST_REFERENCE, 2, null, "Kevin", GUEST_EMAIL, GUEST_PHONE,
            new string[] { "A1" }, 200m, 0, 0, BookingStatus.Confirmed, new DateTime(2026, 11, 20, 10, 0, 0)));
        _database.SaveBooking(new Booking(0, MEMBER_REFERENCE, 2, _member_id, "Ann Lee", MEMBER_EMAIL, MEMBER_PHONE,
            new string[] { "B1" }, 200m, 20, 0, BookingStatus.Confirmed, new DateTime(2026, 11, 20, 11, 0, 0)));
        _database.SaveBooking(new Booking(0, OTHER_REFERENCE, 2, _other_member_id, "Bob Ray", "bob@example.com", "5711 1111",
            new string[] { "C1" }, 200m, 20, 0, BookingStatus.Confirmed, new DateTime(2026, 11, 20, 12, 0, 0)));

        _tools = new Tools(new FilmService(films), new ShowingService(showing_table),
            new BookingService(_database, showing_table), _database, _users);
    }

    private string Find(AgentSession session, string reference, string email = "")
    {
        AgentInput[] inputs = { new AgentInput("reference", reference), new AgentInput("email", email) };
        return _tools.Run("find_booking", inputs, session);
    }

    private static AgentSession Guest()
    {
        return new AgentSession(Role.Guest, null);
    }

    private AgentSession Customer()
    {
        return new AgentSession(Role.Customer, _member_id, 7);
    }

    private static void AssertSummary(string result, string reference, string seat)
    {
        StringAssert.Contains(result, reference);
        StringAssert.Contains(result, "Jaws");
        StringAssert.Contains(result, seat);
        StringAssert.Contains(result, "Confirmed");
    }

    // AGENT-05: the arm exists for every role, an unknown reference is "booking found with this reference" and never the refusal text
    [TestMethod]
    [DataRow(Role.Guest)]
    [DataRow(Role.Customer)]
    [DataRow(Role.Staff)]
    [DataRow(Role.Admin)]
    public void FindBooking_EveryRole_IsAllowed(Role role)
    {
        string result = Find(new AgentSession(role, role == Role.Customer ? _member_id : (int?)null, 7), "CB-NOPE00", "x@example.com");

        Assert.AreNotEqual(REFUSED_TEXT, result);
        StringAssert.Contains(result, NOT_FOUND);
    }

    // AGENT-06
    [TestMethod]
    public void FindBooking_GuestWithTheRightEmail_GetsTheSummary()
    {
        AssertSummary(Find(Guest(), GUEST_REFERENCE, GUEST_EMAIL), GUEST_REFERENCE, "A1");
    }

    // AGENT-07: a wrong email says the same as an unknown reference, so nobody can test which references exist
    [TestMethod]
    public void FindBooking_GuestWithAWrongEmail_GetsTheSameAnswerAsAnUnknownReference()
    {
        string wrong_email = Find(Guest(), GUEST_REFERENCE, "someone@example.com");
        string unknown = Find(Guest(), "CB-NOPE00", "someone@example.com");

        StringAssert.Contains(wrong_email, NOT_FOUND);
        Assert.AreEqual(unknown, wrong_email);
    }

    // AGENT-08: a guest never sees a member booking, even with the member's right email
    [TestMethod]
    public void FindBooking_GuestOnAMemberBooking_IsNotFound()
    {
        string with_email = Find(Guest(), MEMBER_REFERENCE, MEMBER_EMAIL);
        string without_email = Find(Guest(), MEMBER_REFERENCE);

        StringAssert.Contains(with_email, NOT_FOUND);
        Assert.IsFalse(with_email.Contains("Jaws"));
        Assert.IsFalse(without_email.Contains("Jaws"));
    }

    // AGENT-09
    [TestMethod]
    public void FindBooking_CustomerOwnBooking_GetsTheSummary()
    {
        AssertSummary(Find(Customer(), MEMBER_REFERENCE), MEMBER_REFERENCE, "B1");
    }

    // AGENT-10: another member's booking is "booking found with this reference", the same as an unknown reference
    [TestMethod]
    public void FindBooking_CustomerOnSomeoneElsesBooking_IsNotFound()
    {
        string other = Find(Customer(), OTHER_REFERENCE);
        string unknown = Find(Customer(), "CB-NOPE00");

        StringAssert.Contains(other, NOT_FOUND);
        Assert.AreEqual(unknown, other);
    }

    // a customer has no right to a guest booking either, the right email does not change that
    [TestMethod]
    public void FindBooking_CustomerOnAGuestBookingWithItsEmail_IsNotFound()
    {
        string result = Find(Customer(), GUEST_REFERENCE, GUEST_EMAIL);

        StringAssert.Contains(result, NOT_FOUND);
    }

    // AGENT-11
    [TestMethod]
    [DataRow(Role.Staff)]
    [DataRow(Role.Admin)]
    public void FindBooking_StaffAndAdmin_FindAGuestAndAMemberBooking(Role role)
    {
        AgentSession session = new AgentSession(role, null, 8);

        AssertSummary(Find(session, GUEST_REFERENCE), GUEST_REFERENCE, "A1");
        AssertSummary(Find(session, MEMBER_REFERENCE), MEMBER_REFERENCE, "B1");
    }

    // AGENT-12: a role value that does not exist is refused
    [TestMethod]
    public void FindBooking_RoleThatDoesNotExist_IsRefused()
    {
        Assert.AreEqual(REFUSED_TEXT, Find(new AgentSession((Role)99, null), GUEST_REFERENCE, GUEST_EMAIL));
    }

    // AGENT-37: the result and the log hold no email and no phone number, for a member and for a guest booking
    [TestMethod]
    public void FindBooking_Result_HasNoEmailAndNoPhoneNumber()
    {
        AgentSession staff = new AgentSession(Role.Staff, null, 8);
        string guest_result = Find(staff, GUEST_REFERENCE);
        string member_result = Find(staff, MEMBER_REFERENCE);

        StringAssert.Contains(guest_result, GUEST_REFERENCE);
        StringAssert.Contains(member_result, MEMBER_REFERENCE);

        string all_text = guest_result + member_result;
        for (int index = 0; index < _users.AuditRows.Count; index++)
        {
            all_text += _users.AuditRows[index].Details;
        }

        Assert.IsFalse(all_text.Contains("@"));
        Assert.IsFalse(all_text.Contains("5712 3456"));
        Assert.IsFalse(all_text.Contains("57123456"));
        Assert.IsFalse(all_text.Contains("5798 7654"));
    }

    // AGENT-42: a guest asking the way staff would (a reference and no email) gets what the Find booking button gives a guest
    [TestMethod]
    public void FindBooking_GuestWithNoEmail_GetsWhatTheButtonGives()
    {
        string agent_answer = Find(Guest(), GUEST_REFERENCE);
        Booking? from_button = BookingLookup.Find(_database, GUEST_REFERENCE, "", out string button_error);

        Assert.IsNull(from_button);
        Assert.AreEqual(button_error, agent_answer);
        Assert.IsFalse(agent_answer.Contains("Jaws"));
    }

    // the arm only reads: no booking is changed or cancelled by looking it up
    [TestMethod]
    public void FindBooking_Reading_ChangesNothing()
    {
        Find(new AgentSession(Role.Admin, null, 8), GUEST_REFERENCE);

        Booking? still_there = _database.FindBooking(GUEST_REFERENCE);
        Assert.IsNotNull(still_there);
        Assert.AreEqual(BookingStatus.Confirmed, still_there.Status);
    }
}
