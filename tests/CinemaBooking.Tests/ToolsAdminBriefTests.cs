// tests for the admin brief, the schedule suggestion and the recent activity arms (card 514, owner: kushal)
// they use fakes for the report queries and the audit log and never call the real api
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
    public class ToolsAdminBriefTests
    {
        private const string REFUSED = "this is not allowed for your role";

        // far in the future, so these tests never go out of date
        private static readonly DateTime LATER = new DateTime(2099, 1, 5, 18, 0, 0);

        private class BriefFakeDatabase : FakeDatabase, IDatabase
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

        private class AuditFakeUserRepository : FakeUserRepository, IUserRepository
        {
            public AuditLogEntry[] Entries = new AuditLogEntry[0];
            public int LastCount;

            public AuditLogEntry[] GetRecentAudit(int count)
            {
                LastCount = count;
                return Entries;
            }
        }

        private readonly HashTable<int, Film> _films = new HashTable<int, Film>();
        private readonly ShowingTable _showing_table = new ShowingTable();
        private readonly BriefFakeDatabase _database = new BriefFakeDatabase();
        private readonly AuditFakeUserRepository _user_repository = new AuditFakeUserRepository();
        private ShowingAdminService? _admin_service;

        // two films and one showing of Jaws (id 2) on screen 1 at LATER, priced Rs 200
        private Tools MakeTools()
        {
            _films.Add(1, new Film(1, "Star Wars", "Sci-Fi", 1977, 121, 12, "a film", ""));
            _films.Add(3, new Film(3, "Jaws", "Thriller", 1975, 124, 12, "a film", ""));
            _showing_table.AddShowing(new Showing(2, 3, 1, LATER, 200m, new SeatGrid(8, 12)));
            _admin_service = new ShowingAdminService(_showing_table, film_id => _films.Find(film_id) != null);

            return new Tools(new FilmService(_films), new ShowingService(_showing_table),
                new BookingService(_database, _showing_table), _database, _user_repository, _admin_service);
        }

        private string Run(Tools tools, string arm, Role role)
        {
            return tools.Run(arm, new AgentInput[0], new AgentSession(role, null, 1));
        }

        private AuditRow LastAudit()
        {
            return _user_repository.AuditRows[_user_repository.AuditRows.Count - 1];
        }

        [TestMethod]
        public void DailyBrief_ShowsTheMoneyTakenToday()
        {
            Tools tools = MakeTools();
            _database.SalesRows = new FilmSales[] { new FilmSales(1, 12, 2400m), new FilmSales(3, 4, 800m) };

            string result = Run(tools, "daily_brief", Role.Admin);

            Assert.StartsWith("money taken today: Rs 3200.00 for 16 seats", result);
        }

        [TestMethod]
        public void DailyBrief_ListsASoldOutShowing()
        {
            Tools tools = MakeTools();
            DateTime day = new DateTime(2026, 12, 14);
            _database.OccupancyRows = new ShowingOccupancy[] { new ShowingOccupancy(3, 1, 2, day.AddHours(20), 96, 96) };

            string result = Run(tools, "daily_brief", Role.Admin);

            Assert.Contains("sold out | 3 | Star Wars | screen 2 | 2026-12-14 20:00 | 96/96 (100%)", result);
            Assert.DoesNotContain("quiet | 3 |", result);
        }

        [TestMethod]
        public void DailyBrief_ListsOnlyShowingsUnderTenPercentAsQuiet()
        {
            Tools tools = MakeTools();
            DateTime day = new DateTime(2026, 12, 14);
            _database.OccupancyRows = new ShowingOccupancy[]
            {
                new ShowingOccupancy(1, 3, 1, day.AddHours(14), 9, 96),
                new ShowingOccupancy(2, 3, 1, day.AddHours(18), 10, 96),
                new ShowingOccupancy(4, 1, 1, day.AddHours(20), 48, 96)
            };

            string result = Run(tools, "daily_brief", Role.Admin);

            Assert.Contains("quiet | 1 | Jaws | screen 1 | 2026-12-14 14:00 | 9/96 (9%)", result);
            Assert.DoesNotContain("quiet | 2 |", result);
            Assert.DoesNotContain("quiet | 4 |", result);
        }

        [TestMethod]
        public void DailyBrief_WithNoShowings_SaysSo()
        {
            Tools tools = MakeTools();

            string result = Run(tools, "daily_brief", Role.Admin);

            Assert.Contains("no showings today", result);
        }

        [TestMethod]
        public void DailyBrief_AsksForTodayOnly()
        {
            Tools tools = MakeTools();

            Run(tools, "daily_brief", Role.Admin);

            Assert.AreEqual(DateTime.Today, _database.LastFrom);
            Assert.AreEqual(DateTime.Today.AddDays(1), _database.LastTo);
        }
        // a showing of Jaws (id 2, screen 1) that was 93% full, at the given time
        private void AddBusyJaws(DateTime starts_at)
        {
            _database.OccupancyRows = new ShowingOccupancy[] { new ShowingOccupancy(2, 3, 1, starts_at, 90, 96) };
        }

        [TestMethod]
        public void SuggestShowing_ProposesTheBusiestFilmOneWeekLater()
        {
            Tools tools = MakeTools();
            AddBusyJaws(LATER.AddDays(-14));

            string result = Run(tools, "suggest_showing", Role.Admin);

            Assert.StartsWith("proposal: Jaws on screen 1 at 2098-12-29 18:00 for Rs 200.00", result);
            Assert.IsNotNull(tools.LastShowingProposal);
            Assert.AreEqual(3, tools.LastShowingProposal.FilmId);
        }

        [TestMethod]
        public void SuggestShowing_SavesNothing()
        {
            Tools tools = MakeTools();
            AddBusyJaws(LATER.AddDays(-14));
            int before = _admin_service!.ListShowings().Length;

            Run(tools, "suggest_showing", Role.Admin);

            Assert.AreEqual(before, _admin_service.ListShowings().Length);
        }

        [TestMethod]
        public void SuggestShowing_NeverSuggestsATimeThatClashes()
        {
            Tools tools = MakeTools();
            AddBusyJaws(LATER.AddDays(-7));

            string result = Run(tools, "suggest_showing", Role.Admin);

            Assert.StartsWith("proposal: Jaws on screen 1 at 2099-01-12 18:00", result);
            Assert.DoesNotContain("2099-01-05", result);
        }

        [TestMethod]
        public void SuggestShowing_LooksAtTheLastSevenDays()
        {
            Tools tools = MakeTools();

            Run(tools, "suggest_showing", Role.Admin);

            Assert.AreEqual(DateTime.Today.AddDays(-7), _database.LastFrom);
            Assert.AreEqual(DateTime.Today, _database.LastTo);
        }

        [TestMethod]
        public void SuggestShowing_WhenNothingWasBusyEnough_ProposesNothing()
        {
            Tools tools = MakeTools();
            _database.OccupancyRows = new ShowingOccupancy[] { new ShowingOccupancy(2, 3, 1, LATER.AddDays(-14), 50, 96) };

            string result = Run(tools, "suggest_showing", Role.Admin);

            Assert.StartsWith("no suggestion", result);
            Assert.IsNull(tools.LastShowingProposal);
        }

        [TestMethod]
        public void SuggestShowing_WithNoShowingsLastWeek_ProposesNothing()
        {
            Tools tools = MakeTools();

            string result = Run(tools, "suggest_showing", Role.Admin);

            Assert.StartsWith("no suggestion", result);
            Assert.IsNull(tools.LastShowingProposal);
        }

        [TestMethod]
        public void SuggestShowing_WhenNoPriceIsKnownForTheFilm_ProposesNothing()
        {
            Tools tools = MakeTools();
            _database.OccupancyRows = new ShowingOccupancy[] { new ShowingOccupancy(99, 1, 1, LATER.AddDays(-14), 90, 96) };

            string result = Run(tools, "suggest_showing", Role.Admin);

            Assert.StartsWith("no suggestion", result);
            Assert.IsNull(tools.LastShowingProposal);
        }
        [TestMethod]
        public void RecentActivity_AsksForTwentyEntries()
        {
            Tools tools = MakeTools();

            Run(tools, "recent_activity", Role.Admin);

            Assert.AreEqual(20, _user_repository.LastCount);
        }

        [TestMethod]
        public void RecentActivity_ShowsTimeUserAndActionOnly()
        {
            Tools tools = MakeTools();
            _user_repository.Entries = new AuditLogEntry[]
            {
                new AuditLogEntry(5, "login_ok", "email a@b.com password=hunter2", new DateTime(2026, 12, 11, 9, 30, 0)),
                new AuditLogEntry(null, "login_failed", "email c@d.com", new DateTime(2026, 12, 11, 9, 10, 0))
            };

            string result = Run(tools, "recent_activity", Role.Admin);
            string[] lines = result.Split('\n');

            Assert.HasCount(2, lines);
            Assert.AreEqual("2026-12-11 09:30 | user 5 | login_ok", lines[0]);
            Assert.AreEqual("2026-12-11 09:10 | nobody | login_failed", lines[1]);
            Assert.DoesNotContain("hunter2", result);
            Assert.DoesNotContain("a@b.com", result);
            Assert.DoesNotContain("c@d.com", result);
        }

        [TestMethod]
        public void RecentActivity_WithNoEntries_SaysSo()
        {
            Tools tools = MakeTools();

            string result = Run(tools, "recent_activity", Role.Admin);

            Assert.AreEqual("no activity yet", result);
        }

        [TestMethod]
        [DataRow("daily_brief", Role.Guest)]
        [DataRow("daily_brief", Role.Customer)]
        [DataRow("daily_brief", Role.Staff)]
        [DataRow("suggest_showing", Role.Guest)]
        [DataRow("suggest_showing", Role.Customer)]
        [DataRow("suggest_showing", Role.Staff)]
        [DataRow("recent_activity", Role.Guest)]
        [DataRow("recent_activity", Role.Customer)]
        [DataRow("recent_activity", Role.Staff)]
        public void AdminArms_AreRefusedForEveryOtherRole(string arm, Role role)
        {
            Tools tools = MakeTools();

            string result = Run(tools, arm, role);

            Assert.Contains(REFUSED, result);
            Assert.AreEqual("agent_denied", LastAudit().Action);
            Assert.AreEqual(0, _user_repository.LastCount);
            Assert.AreEqual(default(DateTime), _database.LastFrom);
        }

        [TestMethod]
        [DataRow("daily_brief")]
        [DataRow("suggest_showing")]
        [DataRow("recent_activity")]
        public void AdminArms_WriteOneAuditRowPerCall(string arm)
        {
            Tools tools = MakeTools();
            int before = _user_repository.AuditRows.Count;

            Run(tools, arm, Role.Admin);

            Assert.AreEqual(before + 1, _user_repository.AuditRows.Count);
            Assert.AreEqual("agent_done", LastAudit().Action);
            Assert.StartsWith(arm, LastAudit().Details);
        }
    }
}