// tests for the admin only arms of the agent: occupancy, sales, members and a new showing (card 509, owner: kushal)
// they use a fake database with the two report queries and never call the real api
using CinemaBooking.Agent;
using CinemaBooking.Data;
using CinemaBooking.DataStructures;
using CinemaBooking.Models;
using CinemaBooking.Services;
using CinemaBooking.Tests.Fakes;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CinemaBooking.Tests
{
    [TestClass]
    public class ToolsAdminArmsTests
    {
        private const string REFUSED = "this is not allowed for your role";

        // far in the future, so these tests never go out of date
        private static readonly DateTime LATER = new DateTime(2099, 1, 5, 18, 0, 0);
        private static readonly string[] ADMIN_ARMS = { "showing_occupancy", "sales_summary", "find_members", "prepare_showing" };

        // the fake database with the two report queries, it keeps the dates the arm asked for
        private class ReportFakeDatabase : FakeDatabase, IDatabase
        {
            public ShowingOccupancy[] OccupancyRows = new ShowingOccupancy[0];
            public FilmSales[] SalesRows = new FilmSales[0];
            public DateTime LastFrom;
            public DateTime LastTo;

            public ShowingOccupancy[] GetShowingOccupancy(DateTime from_time, DateTime to_time)
            {
                LastFrom = from_time;
                LastTo = to_time;
                return OccupancyRows;
            }

            public FilmSales[] GetFilmSales(DateTime from_time, DateTime to_time)
            {
                LastFrom = from_time;
                LastTo = to_time;
                return SalesRows;
            }
        }

        private readonly HashTable<int, Film> _films = new HashTable<int, Film>();
        private readonly ShowingTable _showing_table = new ShowingTable();
        private readonly ReportFakeDatabase _database = new ReportFakeDatabase();
        private readonly FakeUserRepository _user_repository = new FakeUserRepository();

        // two films and one showing of Jaws on screen 1 at LATER
        private Tools MakeTools()
        {
            _films.Add(1, new Film(1, "Star Wars", "Sci-Fi", 1977, 121, 12, "a film", ""));
            _films.Add(3, new Film(3, "Jaws", "Thriller", 1975, 124, 12, "a film", ""));
            _showing_table.AddShowing(new Showing(2, 3, 1, LATER, 200m, new SeatGrid(8, 12)));
            ShowingAdminService admin = new ShowingAdminService(_showing_table, film_id => _films.Find(film_id) != null);

            return new Tools(new FilmService(_films), new ShowingService(_showing_table),
                new BookingService(_database, _showing_table), _database, _user_repository, admin);
        }

        private string RunAsAdmin(Tools tools, string arm, params AgentInput[] inputs)
        {
            return tools.Run(arm, inputs, new AgentSession(Role.Admin, null, 1));
        }

        private static AgentInput Input(string name, string value)
        {
            return new AgentInput(name, value);
        }

        private AuditRow LastAudit()
        {
            return _user_repository.AuditRows[_user_repository.AuditRows.Count - 1];
        }

        private void AddOccupancyRows()
        {
            DateTime day = new DateTime(2026, 12, 14);
            _database.OccupancyRows = new ShowingOccupancy[]
            {
                new ShowingOccupancy(1, 3, 1, day.AddHours(14), 48, 96),
                new ShowingOccupancy(2, 3, 1, day.AddHours(18), 10, 96),
                new ShowingOccupancy(3, 1, 2, day.AddHours(20), 96, 96)
            };
        }

        [TestMethod]
        public void ShowingOccupancy_ListsTheEmptiestShowingFirst()
        {
            Tools tools = MakeTools();
            AddOccupancyRows();

            string[] lines = RunAsAdmin(tools, "showing_occupancy", Input("from", "2026-12-14"), Input("to", "2026-12-14")).Split('\n');

            Assert.HasCount(3, lines);
            Assert.AreEqual("2 | Jaws | screen 1 | 2026-12-14 18:00 | 10/96 (10%)", lines[0]);
            Assert.AreEqual("1 | Jaws | screen 1 | 2026-12-14 14:00 | 48/96 (50%)", lines[1]);
            Assert.AreEqual("3 | Star Wars | screen 2 | 2026-12-14 20:00 | 96/96 (100%)", lines[2]);
        }

        [TestMethod]
        public void ShowingOccupancy_AsksForTheWholeDaysFromAndTo()
        {
            Tools tools = MakeTools();

            RunAsAdmin(tools, "showing_occupancy", Input("from", "2026-12-14"), Input("to", "2026-12-15"));

            Assert.AreEqual(new DateTime(2026, 12, 14), _database.LastFrom);
            Assert.AreEqual(new DateTime(2026, 12, 16), _database.LastTo);
        }

        [TestMethod]
        public void ShowingOccupancy_NoRows_SaysSo()
        {
            string result = RunAsAdmin(MakeTools(), "showing_occupancy", Input("from", "2026-12-14"), Input("to", "2026-12-14"));

            Assert.AreEqual("no showings found", result);
        }

        [TestMethod]
        [DataRow("14-12-2026", "2026-12-15")]
        [DataRow("2026-12-15", "2026-12-14")]
        [DataRow("2026-10-01", "2026-12-14")]
        [DataRow("", "")]
        public void ShowingOccupancy_BadDates_AreBadInput(string from, string to)
        {
            string result = RunAsAdmin(MakeTools(), "showing_occupancy", Input("from", from), Input("to", to));

            Assert.StartsWith("bad input", result);
            Assert.AreEqual("agent_bad_input", LastAudit().Action);
        }

        [TestMethod]
        public void SalesSummary_ListsTheBestFilmFirstWithATotal()
        {
            Tools tools = MakeTools();
            _database.SalesRows = new FilmSales[] { new FilmSales(1, 4, 800m), new FilmSales(3, 12, 2400m) };

            string[] lines = RunAsAdmin(tools, "sales_summary", Input("from", "2026-12-14"), Input("to", "2026-12-14")).Split('\n');

            Assert.HasCount(3, lines);
            Assert.AreEqual("Jaws | 12 seats | Rs 2400.00", lines[0]);
            Assert.AreEqual("Star Wars | 4 seats | Rs 800.00", lines[1]);
            Assert.AreEqual("total | 16 seats | Rs 3200.00", lines[2]);
        }

        [TestMethod]
        public void SalesSummary_AsksForTheWholeDaysFromAndTo()
        {
            Tools tools = MakeTools();

            RunAsAdmin(tools, "sales_summary", Input("from", "2026-12-01"), Input("to", "2026-12-07"));

            Assert.AreEqual(new DateTime(2026, 12, 1), _database.LastFrom);
            Assert.AreEqual(new DateTime(2026, 12, 8), _database.LastTo);
        }

        [TestMethod]
        public void SalesSummary_NoRows_SaysSo()
        {
            Assert.AreEqual("no sales found", RunAsAdmin(MakeTools(), "sales_summary", Input("from", "2026-12-14"), Input("to", "2026-12-14")));
        }

        [TestMethod]
        public void SalesSummary_BadDates_AreBadInput()
        {
            string result = RunAsAdmin(MakeTools(), "sales_summary", Input("from", "2026-12-15"), Input("to", "2026-12-14"));

            Assert.StartsWith("bad input", result);
        }

        private void AddMembers()
        {
            _database.SaveMember(new Member(0, "Ann Lee", "ann.lee@example.com", "5551111", Tier.Gold, 120, 450, DateTime.Now));
            _database.SaveMember(new Member(0, "Bob Ray", "bob.ray@example.com", "5552222", Tier.Standard, 10, 10, DateTime.Now));
            _database.SaveMember(new Member(0, "Anna Cole", "anna.cole@example.com", "5553333", Tier.Silver, 60, 150, DateTime.Now));
        }

        [TestMethod]
        public void FindMembers_ByTier_ListsOnlyThatTier()
        {
            Tools tools = MakeTools();
            AddMembers();

            string result = RunAsAdmin(tools, "find_members", Input("tier", "Gold"));

            Assert.Contains("| Ann Lee | Gold | 120 points", result);
            Assert.DoesNotContain("Bob Ray", result);
            Assert.DoesNotContain("Anna Cole", result);
        }

        [TestMethod]
        public void FindMembers_ByPartOfName_AnyCase()
        {
            Tools tools = MakeTools();
            AddMembers();

            string result = RunAsAdmin(tools, "find_members", Input("name", "ANN"));

            Assert.Contains("Ann Lee", result);
            Assert.Contains("Anna Cole", result);
            Assert.DoesNotContain("Bob Ray", result);
        }

        [TestMethod]
        public void FindMembers_TierAndName_BothMustMatch()
        {
            Tools tools = MakeTools();
            AddMembers();

            string result = RunAsAdmin(tools, "find_members", Input("tier", "Silver"), Input("name", "ann"));

            Assert.Contains("Anna Cole", result);
            Assert.DoesNotContain("Ann Lee", result);
        }

        [TestMethod]
        public void FindMembers_NoInputs_ListsEveryMember()
        {
            Tools tools = MakeTools();
            AddMembers();

            Assert.HasCount(3, RunAsAdmin(tools, "find_members").Split('\n'));
        }

        [TestMethod]
        public void FindMembers_UnknownTier_IsBadInput()
        {
            Assert.StartsWith("bad input", RunAsAdmin(MakeTools(), "find_members", Input("tier", "Platinum")));
        }

        [TestMethod]
        public void FindMembers_NoMatch_SaysSo()
        {
            Tools tools = MakeTools();
            AddMembers();

            Assert.AreEqual("no members found", RunAsAdmin(tools, "find_members", Input("name", "zzz")));
        }

        [TestMethod]
        public void FindMembers_NeverShowsEmailOrPhone()
        {
            Tools tools = MakeTools();
            AddMembers();

            string result = RunAsAdmin(tools, "find_members");

            Assert.DoesNotContain("@", result);
            Assert.DoesNotContain("555", result);
        }

        private static AgentInput[] ShowingInputs(string film_id, string screen_id, string starts_at, string price)
        {
            return new AgentInput[] { Input("film_id", film_id), Input("screen_id", screen_id), Input("starts_at", starts_at), Input("price", price) };
        }

        [TestMethod]
        public void PrepareShowing_GoodInputs_GivesAProposalAndSavesNothing()
        {
            Tools tools = MakeTools();

            string result = RunAsAdmin(tools, "prepare_showing", ShowingInputs("3", "2", "2099-01-06 20:00", "150"));

            Assert.Contains("proposal: Jaws on screen 2 at 2099-01-06 20:00 for Rs 150.00", result);
            Assert.Contains("nothing is saved", result);
            Assert.AreEqual(1, _showing_table.Count);
            Assert.IsNotNull(tools.LastShowingProposal);
            Assert.AreEqual(3, tools.LastShowingProposal.FilmId);
            Assert.AreEqual(2, tools.LastShowingProposal.ScreenId);
            Assert.AreEqual(new DateTime(2099, 1, 6, 20, 0, 0), tools.LastShowingProposal.StartsAt);
            Assert.AreEqual(150m, tools.LastShowingProposal.Price);
        }

        [TestMethod]
        public void PrepareShowing_SameScreenAndTime_IsRefusedWithoutAProposal()
        {
            Tools tools = MakeTools();

            string result = RunAsAdmin(tools, "prepare_showing", ShowingInputs("3", "1", "2099-01-05 18:00", "150"));

            Assert.Contains("screen 1 already has a showing at 2099-01-05 18:00", result);
            Assert.IsNull(tools.LastShowingProposal);
            Assert.AreEqual(1, _showing_table.Count);
        }

        [TestMethod]
        [DataRow("99", "1", "2099-01-06 20:00", "150")]
        [DataRow("3", "1", "2099-01-06 20:00", "0")]
        [DataRow("3", "1", "2099-01-06 20:00", "-5")]
        [DataRow("3", "1", "2099-01-06 20:00", "cheap")]
        [DataRow("3", "1", "2000-01-01 10:00", "150")]
        [DataRow("3", "1", "tomorrow", "150")]
        [DataRow("3", "x", "2099-01-06 20:00", "150")]
        [DataRow("x", "1", "2099-01-06 20:00", "150")]
        public void PrepareShowing_BadInputs_AreBadInputAndSaveNothing(string film_id, string screen_id, string starts_at, string price)
        {
            Tools tools = MakeTools();

            string result = RunAsAdmin(tools, "prepare_showing", ShowingInputs(film_id, screen_id, starts_at, price));

            Assert.StartsWith("bad input", result);
            Assert.IsNull(tools.LastShowingProposal);
            Assert.AreEqual(1, _showing_table.Count);
        }

        private AgentInput[] GoodInputs(string arm)
        {
            if (arm == "prepare_showing")
            {
                return ShowingInputs("3", "2", "2099-01-06 20:00", "150");
            }
            if (arm == "find_members")
            {
                return new AgentInput[0];
            }
            return new AgentInput[] { Input("from", "2026-12-14"), Input("to", "2026-12-14") };
        }

        [TestMethod]
        [DataRow(Role.Guest)]
        [DataRow(Role.Customer)]
        [DataRow(Role.Staff)]
        public void AdminArms_EveryOtherRole_IsRefusedAndLogged(Role role)
        {
            Tools tools = MakeTools();

            for (int i = 0; i < ADMIN_ARMS.Length; i++)
            {
                string result = tools.Run(ADMIN_ARMS[i], GoodInputs(ADMIN_ARMS[i]), new AgentSession(role, null, 7));

                Assert.AreEqual(REFUSED, result);
                Assert.AreEqual("agent_denied", LastAudit().Action);
                Assert.AreEqual(ADMIN_ARMS[i], LastAudit().Details);
            }
            Assert.IsNull(tools.LastShowingProposal);
        }

        [TestMethod]
        public void AdminArms_Admin_EveryCallIsInTheAuditLog()
        {
            Tools tools = MakeTools();
            AddOccupancyRows();

            for (int i = 0; i < ADMIN_ARMS.Length; i++)
            {
                string result = RunAsAdmin(tools, ADMIN_ARMS[i], GoodInputs(ADMIN_ARMS[i]));

                Assert.AreNotEqual(REFUSED, result);
                Assert.AreEqual("agent_done", LastAudit().Action);
                Assert.StartsWith(ADMIN_ARMS[i], LastAudit().Details);
            }
        }
    }
}
