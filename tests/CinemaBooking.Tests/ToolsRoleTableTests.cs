// tests that every agent arm follows the role table: each arm for each role, and what is refused (owner: shankar)
// they use the fakes and never call the real api
using CinemaBooking.Agent;
using CinemaBooking.DataStructures;
using CinemaBooking.Models;
using CinemaBooking.Services;
using CinemaBooking.Tests.Fakes;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CinemaBooking.Tests
{
    [TestClass]
    public class ToolsRoleTableTests
    {
        private const string REFUSED = "this is not allowed for your role";
        private const string DENIED = "agent_denied";

        // far in the future, so these tests never go out of date
        private static readonly DateTime LATER = new DateTime(2099, 1, 5, 18, 0, 0);

        private static readonly string[] ARMS =
            { "search_films", "list_showings", "check_free_seats", "prepare_booking", "find_booking", "suggest_seats",
              "next_best_showing", "points_to_next_tier", "double_feature", "my_bookings", "member_benefit", "whats_on",
            "recommend_films", "open_page", "find_options", "remember_fact" };

        // arms that only a signed in member may use (card 513)
        private static bool IsMembersOnly(string arm)
        {
            return arm == "points_to_next_tier" || arm == "my_bookings" || arm == "remember_fact";
        }

        // arms that only a guest may use, a signed in member is never offered them (card 521, irwin)
        private static bool IsGuestsOnly(string arm)
        {
            return arm == "member_benefit";
        }

        private static readonly Role[] ROLES = { Role.Guest, Role.Customer, Role.Staff, Role.Admin };

        // the admin only arms of card 509, they have their own tests in ToolsAdminArmsTests
        private static readonly string[] ADMIN_ARMS = { "showing_occupancy", "sales_summary", "find_members", "prepare_showing", "daily_brief", "suggest_showing", "recent_activity", "problem_alerts", "suggest_price" };

        private readonly HashTable<int, Film> _films = new HashTable<int, Film>();
        private readonly ShowingTable _showing_table = new ShowingTable();
        private readonly FakeDatabase _database = new FakeDatabase();
        private readonly FakeUserRepository _user_repository = new FakeUserRepository();

        private Tools MakeTools()
        {
            _films.Add(3, new Film(3, "Jaws", "Thriller", 1975, 124, 12, "a film", ""));
            _showing_table.AddShowing(new Showing(2, 3, 1, LATER, 200m, new SeatGrid(8, 12)));

            return new Tools(new FilmService(_films), new ShowingService(_showing_table), new BookingService(_database, _showing_table),
                _database, _user_repository);
        }

        // good inputs for each arm, so a refusal can only come from the role check
        private static AgentInput[] InputsFor(string arm)
        {
            switch (arm)
            {
                case "search_films":
                    return new AgentInput[] { new AgentInput("title", "Jaws") };
                case "list_showings":
                    return new AgentInput[] { new AgentInput("film_id", "3") };
                case "check_free_seats":
                    return new AgentInput[] { new AgentInput("showing_id", "2") };
                case "prepare_booking":
                    return new AgentInput[] { new AgentInput("showing_id", "2"), new AgentInput("seat_codes", "A1") };
                case "next_best_showing":
                    return new AgentInput[] { new AgentInput("showing_id", "2"), new AgentInput("seat_count", "2") };
                case "points_to_next_tier":
                    return new AgentInput[] { new AgentInput("showing_id", "2"), new AgentInput("seat_codes", "A1") };
                case "double_feature":
                    return new AgentInput[] { new AgentInput("date", "2099-01-05") };
                case "my_bookings":
                    return new AgentInput[0];
                case "member_benefit":
                    return new AgentInput[] { new AgentInput("total", "250") };
                case "remember_fact":
                    return new AgentInput[] { new AgentInput("kind", "genre"), new AgentInput("value", "Thriller") };
                case "open_page":
                    return new AgentInput[] { new AgentInput("page", "whats_on") };
                default:
                    return new AgentInput[] { new AgentInput("reference", "CB-ABC234"), new AgentInput("email", "ann@example.com") };
            }
        }

        private static AgentSession SessionFor(Role role)
        {
            if (role == Role.Customer)
            {
                return new AgentSession(role, 5, 7);
            }
            if (role == Role.Staff || role == Role.Admin)
            {
                return new AgentSession(role, null, 1);
            }
            return new AgentSession(role, null);
        }

        private string LastAction()
        {
            return _user_repository.AuditRows[_user_repository.AuditRows.Count - 1].Action;
        }

        private string LastDetails()
        {
            return _user_repository.AuditRows[_user_repository.AuditRows.Count - 1].Details;
        }

        [TestMethod]
        public void Run_EveryArm_IsAllowedForEveryRole()
        {
            Tools tools = MakeTools();

            for (int arm_index = 0; arm_index < ARMS.Length; arm_index++)
            {
                for (int role_index = 0; role_index < ROLES.Length; role_index++)
                {
                    // a members only arm is checked in the next test
                    if (IsMembersOnly(ARMS[arm_index]) && ROLES[role_index] != Role.Customer)
                    {
                        continue;
                    }

                    // a guests only arm is checked in ToolsMemberBenefitTests (card 521)
                    if (IsGuestsOnly(ARMS[arm_index]) && ROLES[role_index] != Role.Guest)
                    {
                        continue;
                    }

                    tools.Run(ARMS[arm_index], InputsFor(ARMS[arm_index]), SessionFor(ROLES[role_index]));

                    Assert.AreNotEqual(DENIED, LastAction(), ARMS[arm_index] + " was refused for " + ROLES[role_index]);
                }
            }
        }

        // points_to_next_tier is for members only: guest, staff and admin are refused and it is logged (card 513)
        [TestMethod]
        public void Run_MembersOnlyArm_IsRefusedForEveryRoleButCustomer()
        {
            Tools tools = MakeTools();

            for (int arm_index = 0; arm_index < ARMS.Length; arm_index++)
            {
                if (!IsMembersOnly(ARMS[arm_index]))
                {
                    continue;
                }

                for (int role_index = 0; role_index < ROLES.Length; role_index++)
                {
                    string result = tools.Run(ARMS[arm_index], InputsFor(ARMS[arm_index]), SessionFor(ROLES[role_index]));

                    if (ROLES[role_index] == Role.Customer)
                    {
                        Assert.AreNotEqual(DENIED, LastAction(), ARMS[arm_index]);
                    }
                    else
                    {
                        Assert.AreEqual(REFUSED, result, ARMS[arm_index] + " for " + ROLES[role_index]);
                        Assert.AreEqual(DENIED, LastAction(), ARMS[arm_index] + " for " + ROLES[role_index]);
                    }
                }
            }
        }

        [TestMethod]
        public void Run_EveryArm_IsRefusedForARoleThatDoesNotExist()
        {
            Tools tools = MakeTools();

            for (int arm_index = 0; arm_index < ARMS.Length; arm_index++)
            {
                string result = tools.Run(ARMS[arm_index], InputsFor(ARMS[arm_index]), new AgentSession((Role)99, null));

                Assert.AreEqual(REFUSED, result, ARMS[arm_index]);
                Assert.AreEqual(DENIED, LastAction(), ARMS[arm_index]);
                Assert.AreEqual(ARMS[arm_index], LastDetails());
            }
        }

        [TestMethod]
        public void Run_ArmThatDoesNotExist_IsRefusedForEveryRole()
        {
            Tools tools = MakeTools();

            for (int role_index = 0; role_index < ROLES.Length; role_index++)
            {
                string result = tools.Run("cancel_booking", new AgentInput[0], SessionFor(ROLES[role_index]));

                Assert.AreEqual(REFUSED, result, ROLES[role_index].ToString());
                Assert.AreEqual(DENIED, LastAction(), ROLES[role_index].ToString());

                // the name came from the ai, so it is never copied into the log
                Assert.AreEqual("unknown arm", LastDetails());
            }
        }

        [TestMethod]
        public void Run_ArmName_IgnoresCapitalsAndSpaces()
        {
            Tools tools = MakeTools();

            tools.Run(" FIND_BOOKING ", InputsFor("find_booking"), SessionFor(Role.Guest));

            Assert.AreNotEqual(DENIED, LastAction());
        }

        [TestMethod]
        public void Run_EveryRefusal_WritesOneAuditRow()
        {
            Tools tools = MakeTools();

            tools.Run("find_booking", InputsFor("find_booking"), new AgentSession((Role)99, null));

            Assert.AreEqual(1, _user_repository.AuditRows.Count);
        }


        [TestMethod]
        public void ListArms_HasOneEntryForEveryArm()
        {
            Tools tools = MakeTools();

            ArmInfo[] arms = tools.ListArms();

            Assert.AreEqual(ARMS.Length + ADMIN_ARMS.Length, arms.Length);
            for (int admin_index = 0; admin_index < ADMIN_ARMS.Length; admin_index++)
            {
                Assert.AreEqual(ADMIN_ARMS[admin_index], arms[ARMS.Length + admin_index].Name);
            }
            for (int index = 0; index < ARMS.Length; index++)
            {
                Assert.AreEqual(ARMS[index], arms[index].Name);
                Assert.IsFalse(string.IsNullOrWhiteSpace(arms[index].Description), ARMS[index]);
            }
        }

        // the list the ai sees and the role table cannot drift apart
        [TestMethod]
        public void ListArms_EveryListedArm_IsKnownToTheRoleTable()
        {
            Tools tools = MakeTools();
            ArmInfo[] arms = tools.ListArms();

            for (int index = 0; index < arms.Length; index++)
            {
                // a guests only arm is run as a guest, an admin arm as an admin, every other arm as a customer
                Role role = IsGuestsOnly(arms[index].Name) ? Role.Guest : (Array.IndexOf(ADMIN_ARMS, arms[index].Name) >= 0 ? Role.Admin : Role.Customer);
                tools.Run(arms[index].Name, InputsFor(arms[index].Name), SessionFor(role));

                Assert.AreNotEqual(DENIED, LastAction(), arms[index].Name);
            }
        }
    }
}
