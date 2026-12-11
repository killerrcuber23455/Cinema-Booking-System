// tests for the find_booking arm of the ai agent, they use the fakes and never call the real api (owner: shankar)
using CinemaBooking.Agent;
using CinemaBooking.DataStructures;
using CinemaBooking.Models;
using CinemaBooking.Services;
using CinemaBooking.Tests.Fakes;
using Microsoft.CodeCoverage.Core.Reports.Coverage;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CinemaBooking.Tests
{
    [TestClass]
    public class FindBookingTests
    {
        private const string REF = "CB-ABC234";
        private const string EMAIL = "ann@example.com";
        private const string PHONE = "57123456";
        private const string NOT_YOURS = "no booking found with this reference";
        private const string BAD_REFERENCE = "bad input: reference must look like CB-ABC234";
        private const string FOUND = "booking CB-ABC234 | Jaws | 2099-01-05 18:00 | seats A1, A2 | Confirmed";
        private const string GUEST_NOT_FOUND = "No booking found with this reference and email";
        private const string GUEST_EMAIL_NEEDED = "Enter the email used for the booking";

        // far in the future, so these tests never go out of date
        private static readonly DateTime LATER = new DateTime(2099, 1, 5, 18, 0, 0);

        private readonly HashTable<int, Film> _films = new HashTable<int, Film>();
        private readonly ShowingTable _showing_table = new ShowingTable();
        private readonly FakeDatabase _database = new FakeDatabase();
        private readonly FakeUserRepository _user_repository = new FakeUserRepository();

        private Tools MakeTools()
        {
            _films.Add(3, new Film(3, "Jaws", "Thriller", 1975, 124, 12, "a film", ""));
            _showing_table.AddShowing(new Showing(2, 3, 1, LATER, 200m, new SeatGrid(8, 12)));

            return new Tools(new FilmService(_films), new ShowingService(_showing_table),
                new BookingService(_database, _showing_table), _database, _user_repository);
        }

        // a member id of null makes a guest booking
        private int AddBooking(int? member_id, int showing_id = 2)
        {
            string name = member_id.HasValue ? "" : "Ann Lee";
            string email = member_id.HasValue ? "" : EMAIL;
            string phone = member_id.HasValue ? "" : PHONE;

            return _database.SaveBooking(new Booking(0, REF, showing_id, member_id, name, email, phone,
                new string[] { "A1", "A2" }, 400m, 0, 0, BookingStatus.Confirmed, new DateTime(2026, 12, 1)));
        }

        private static string Find(Tools tools, AgentSession session, string reference, string email = "")
        {
            AgentInput[] inputs = { new AgentInput("reference", reference), new AgentInput("email", email) };
            return tools.Run("find_booking", inputs, session);
        }

        private static AgentSession Guest()
        {
            return new AgentSession(Role.Guest, null);
        }

        [TestMethod]
        public void Find_Guest_MatchingEmail_GivesSummary()
        {
            Tools tools = MakeTools();
            AddBooking(null);

            Assert.AreEqual(FOUND, Find(tools, Guest(), REF, EMAIL));
        }

        [TestMethod]
        public void Find_Guest_CapitalsAndSpaces_StillFound()
        {
            Tools tools = MakeTools();
            AddBooking(null);

            Assert.AreEqual(FOUND, Find(tools, Guest(), " cb-abc234 ", " ANN@Example.com "));
        }

        [TestMethod]
        public void Find_Guest_WrongEmail_IsNotFound()
        {
            Tools tools = MakeTools();
            AddBooking(null);

            Assert.AreEqual(BookingLookup.NOT_FOUND_TEXT, Find(tools, Guest(), REF, "bob@example.com"));
        }

        [TestMethod]
        public void Find_Guest_NoEmail_AsksForIt()
        {
            Tools tools = MakeTools();
            AddBooking(null);

            Assert.AreEqual(BookingLookup.EMAIL_TEXT, Find(tools, Guest(), REF));
        }

        [TestMethod]
        public void Find_Guest_MemberBooking_IsNotFound()
        {
            Tools tools = MakeTools();
            AddBooking(5);

            Assert.AreEqual(BookingLookup.NOT_FOUND_TEXT, Find(tools, Guest(), REF, EMAIL));
        }

        [TestMethod]
        public void Find_Customer_OwnBooking_IsFound()
        {
            Tools tools = MakeTools();
            AddBooking(5);

            Assert.AreEqual(FOUND, Find(tools, new AgentSession(Role.Customer, 5, 7), REF));
        }

        // a guest booking is not "theirs" either, even if the right email is typed
        [TestMethod]
        public void Find_Customer_NotTheirBooking_IsNotFound()
        {
            Tools tools = MakeTools();
            AddBooking(null);

            Assert.AreEqual(NOT_YOURS, Find(tools, new AgentSession(Role.Customer, 5, 7), REF, EMAIL));
        }

        [TestMethod]
        [DataRow(Role.Staff)]
        [DataRow(Role.Admin)]
        public void Find_StaffAndAdmin_FindAnyBooking(Role role)
        {
            Tools tools = MakeTools();
            AddBooking(5);

            Assert.AreEqual(FOUND, Find(tools, new AgentSession(role, null, 1), REF));
        }

        [TestMethod]
        public void Find_UnknownReference_IsNotFound()
        {
            Tools tools = MakeTools();

            Assert.AreEqual(NOT_YOURS, Find(tools, new AgentSession(Role.Staff, null, 1), "CB-ZZZ999"));
        }

        [TestMethod]
        public void Find_CancelledBooking_SaysCancelled()
        {
            Tools tools = MakeTools();
            _database.CancelBooking(AddBooking(null));

            string result = Find(tools, Guest(), REF, EMAIL);

            Assert.IsTrue(result.EndsWith("| Cancelled"), result);
        }

        // old showings are not loaded at start, the booking must still be shown
        [TestMethod]
        public void Find_ShowingNotLoaded_StillGivesSeats()
        {
            Tools tools = MakeTools();
            AddBooking(null, 77);

            Assert.AreEqual("booking CB-ABC234 | showing no longer listed | seats A1, A2 | Confirmed",
                Find(tools, Guest(), REF, EMAIL));
        }

        [TestMethod]
        [DataRow("")]
        [DataRow("abc")]
        [DataRow("ann@example.com")]
        public void Find_BadReference_IsRefusedAndAudited(string reference)
        {
            Assert.AreEqual(BAD_REFERENCE, Find(MakeTools(), Guest(), reference, EMAIL));
            Assert.AreEqual("agent_bad_input", _user_repository.AuditRows[0].Action);
            Assert.AreEqual("find_booking", _user_repository.AuditRows[0].Details);
        }

        [TestMethod]
        public void Find_ResultAndAudit_HoldNoPersonalDetails()
        {
            Tools tools = MakeTools();
            AddBooking(null);

            string all_text = Find(tools, Guest(), REF, EMAIL) + _user_repository.AuditRows[0].Details;

            Assert.IsTrue(all_text.Contains(REF), all_text);
            Assert.IsFalse(all_text.Contains(EMAIL));
            Assert.IsFalse(all_text.Contains(PHONE));
            Assert.IsFalse(all_text.Contains("Ann Lee"));
        }

        [TestMethod]
        public void Find_SignedIn_WritesAuditRow()
        {
            Tools tools = MakeTools();
            AddBooking(5);

            Find(tools, new AgentSession(Role.Customer, 5, 7), REF);

            Assert.AreEqual(1, _user_repository.AuditRows.Count);
            Assert.AreEqual(7, _user_repository.AuditRows[0].UserId);
            Assert.AreEqual("agent_done", _user_repository.AuditRows[0].Action);
            Assert.AreEqual("find_booking, CB-ABC234", _user_repository.AuditRows[0].Details);
        }

        [TestMethod]
        public void Find_RoleThatDoesNotExist_IsRefused()
        {
            Tools tools = MakeTools();
            AddBooking(null);

            string result = Find(tools, new AgentSession((Role)99, null), REF, EMAIL);

            Assert.AreEqual("this is not allowed for your role", result);
            Assert.AreEqual("find_booking", _user_repository.AuditRows[0].Details);
        }

    }
}