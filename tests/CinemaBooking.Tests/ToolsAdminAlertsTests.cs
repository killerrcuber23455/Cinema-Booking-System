// tests for the admin problem alerts and the price suggestion arms (card 520, owner: kushal)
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
    public class ToolsAdminAlertsTests
    {
        private const string REFUSED = "this is not allowed for your role";

        // far in the future, so these tests never go out of date
        private static readonly DateTime LATER = new DateTime(2099, 1, 5, 18, 0, 0);

        private class AlertFakeDatabase : FakeDatabase, IDatabase
        {
            public ShowingOccupancy[] OccupancyRows = new ShowingOccupancy[0];
            public int CancelledThisWeek;
            public int CancelledLastWeek;
            public DateTime LastFrom;
            public DateTime LastTo;

            public ShowingOccupancy[] GetShowingOccupancy(DateTime from_time, DateTime to_time)
            {
                LastFrom = from_time;
                LastTo = to_time;
                return OccupancyRows;
            }

            // the arm asks for the last 7 days and then for the 7 days before that
            public int GetCancelledCount(DateTime from_time, DateTime to_time)
            {
                return to_time > DateTime.Now.AddDays(-1) ? CancelledThisWeek : CancelledLastWeek;
            }
        }

        private readonly HashTable<int, Film> _films = new HashTable<int, Film>();
        private readonly ShowingTable _showing_table = new ShowingTable();
        private readonly AlertFakeDatabase _database = new AlertFakeDatabase();
        private readonly FakeUserRepository _user_repository = new FakeUserRepository();
        private ShowingAdminService? _admin_service;

        // two films and one showing of Jaws (id 2) on screen 1 at LATER
        private Tools MakeTools(decimal price = 200m)
        {
            _films.Add(1, new Film(1, "Star Wars", "Sci-Fi", 1977, 121, 12, "a film", ""));
            _films.Add(3, new Film(3, "Jaws", "Thriller", 1975, 124, 12, "a film", ""));
            _showing_table.AddShowing(new Showing(2, 3, 1, LATER, price, new SeatGrid(8, 12)));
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
        public void ProblemAlerts_ListsShowingsWithNoBookings()
        {
            Tools tools = MakeTools();
            _database.OccupancyRows = new ShowingOccupancy[]
            {
                new ShowingOccupancy(1, 3, 1, LATER, 0, 96),
                new ShowingOccupancy(4, 1, 2, LATER.AddHours(2), 5, 96)
            };

            string result = Run(tools, "problem_alerts", Role.Admin);

            Assert.Contains("no bookings | 1 | Jaws | screen 1 | 2099-01-05 18:00 | 0/96", result);
            Assert.DoesNotContain("| 4 |", result);
        }

        [TestMethod]
        public void ProblemAlerts_WhenCancellationsAreUp_SaysSo()
        {
            Tools tools = MakeTools();
            _database.CancelledThisWeek = 5;
            _database.CancelledLastWeek = 2;

            string result = Run(tools, "problem_alerts", Role.Admin);

            Assert.Contains("cancellations are up: 5 this week, 2 last week", result);
            Assert.DoesNotContain("no problems found", result);
        }

        [TestMethod]
        [DataRow(2, 2)]
        [DataRow(1, 3)]
        [DataRow(0, 0)]
        public void ProblemAlerts_WhenCancellationsAreNotUp_SaysNothingAboutThem(int this_week, int last_week)
        {
            Tools tools = MakeTools();
            _database.CancelledThisWeek = this_week;
            _database.CancelledLastWeek = last_week;

            string result = Run(tools, "problem_alerts", Role.Admin);

            Assert.DoesNotContain("cancellations", result);
        }

        [TestMethod]
        public void ProblemAlerts_WhenNothingIsWrong_SaysSo()
        {
            Tools tools = MakeTools();
            _database.OccupancyRows = new ShowingOccupancy[] { new ShowingOccupancy(1, 3, 1, LATER, 12, 96) };

            string result = Run(tools, "problem_alerts", Role.Admin);

            Assert.AreEqual("no problems found", result);
        }

        [TestMethod]
        public void ProblemAlerts_LooksAtTheNextTwoDays()
        {
            Tools tools = MakeTools();

            Run(tools, "problem_alerts", Role.Admin);

            Assert.AreEqual(TimeSpan.FromDays(2), _database.LastTo - _database.LastFrom);
            Assert.IsTrue((DateTime.Now - _database.LastFrom).TotalSeconds < 60);
        }
        // a past showing of the film with the given seats sold, out of 96
        private void AddQuiet(int film_id, int seats_sold)
        {
            _database.OccupancyRows = new ShowingOccupancy[] { new ShowingOccupancy(10, film_id, 1, new DateTime(2026, 12, 1, 18, 0, 0), seats_sold, 96) };
        }

        [TestMethod]
        public void SuggestPrice_ProposesALowerPriceForAQuietFilm()
        {
            Tools tools = MakeTools();
            AddQuiet(3, 8);

            string result = Run(tools, "suggest_price", Role.Admin);

            Assert.StartsWith("price proposal, not changed yet: Jaws | showing 2 | 2099-01-05 18:00 | from Rs 200.00 to Rs 160.00 | 8% full over the last two weeks", result);
            Assert.IsNotNull(tools.LastPriceProposal);
            Assert.AreEqual(2, tools.LastPriceProposal.ShowingId);
            Assert.AreEqual(200m, tools.LastPriceProposal.OldPrice);
            Assert.AreEqual(160m, tools.LastPriceProposal.NewPrice);
        }

        [TestMethod]
        public void SuggestPrice_ChangesNothing()
        {
            Tools tools = MakeTools();
            AddQuiet(3, 8);

            Run(tools, "suggest_price", Role.Admin);

            Assert.AreEqual(200m, _admin_service!.ListShowings()[0].Price);
        }

        [TestMethod]
        [DataRow(14, true)]
        [DataRow(15, false)]
        [DataRow(60, false)]
        public void SuggestPrice_OnlyAFilmUnderFifteenPercentFullGetsAProposal(int seats_sold, bool expect_proposal)
        {
            Tools tools = MakeTools();
            AddQuiet(3, seats_sold);

            string result = Run(tools, "suggest_price", Role.Admin);

            Assert.AreEqual(expect_proposal, tools.LastPriceProposal != null);
            Assert.AreEqual(expect_proposal, result.StartsWith("price proposal"));
            if (!expect_proposal)
            {
                Assert.StartsWith("no suggestion", result);
            }
        }

        [TestMethod]
        public void SuggestPrice_NeverSuggestsAPriceThatIsNotLower()
        {
            Tools tools = MakeTools(1m);
            AddQuiet(3, 8);

            string result = Run(tools, "suggest_price", Role.Admin);

            Assert.StartsWith("no suggestion", result);
            Assert.IsNull(tools.LastPriceProposal);
        }

        [TestMethod]
        public void SuggestPrice_WhenTheFilmHasNoUpcomingShowing_ProposesNothing()
        {
            Tools tools = MakeTools();
            AddQuiet(1, 4);

            string result = Run(tools, "suggest_price", Role.Admin);

            Assert.StartsWith("no suggestion", result);
            Assert.IsNull(tools.LastPriceProposal);
        }

        [TestMethod]
        public void SuggestPrice_TakesTheQuietestFilm()
        {
            Tools tools = MakeTools();
            _database.OccupancyRows = new ShowingOccupancy[]
            {
                new ShowingOccupancy(10, 1, 1, new DateTime(2026, 12, 1, 18, 0, 0), 12, 96),
                new ShowingOccupancy(11, 3, 1, new DateTime(2026, 12, 2, 18, 0, 0), 8, 96)
            };

            string result = Run(tools, "suggest_price", Role.Admin);

            Assert.StartsWith("price proposal, not changed yet: Jaws", result);
        }

        [TestMethod]
        public void SuggestPrice_AddsUpAllShowingsOfAFilm()
        {
            Tools tools = MakeTools();
            _database.OccupancyRows = new ShowingOccupancy[]
            {
                new ShowingOccupancy(10, 3, 1, new DateTime(2026, 12, 1, 18, 0, 0), 0, 96),
                new ShowingOccupancy(11, 3, 1, new DateTime(2026, 12, 2, 18, 0, 0), 28, 96)
            };

            string result = Run(tools, "suggest_price", Role.Admin);

            Assert.Contains("14% full over the last two weeks", result);
        }

        [TestMethod]
        public void SuggestPrice_LooksAtTheLastTwoWeeks()
        {
            Tools tools = MakeTools();

            Run(tools, "suggest_price", Role.Admin);

            Assert.AreEqual(DateTime.Today.AddDays(-14), _database.LastFrom);
            Assert.AreEqual(DateTime.Today, _database.LastTo);
        }
        [TestMethod]
        [DataRow("problem_alerts", Role.Guest)]
        [DataRow("problem_alerts", Role.Customer)]
        [DataRow("problem_alerts", Role.Staff)]
        [DataRow("suggest_price", Role.Guest)]
        [DataRow("suggest_price", Role.Customer)]
        [DataRow("suggest_price", Role.Staff)]
        public void AdminArms_AreRefusedForEveryOtherRole(string arm, Role role)
        {
            Tools tools = MakeTools();

            string result = Run(tools, arm, role);

            Assert.Contains(REFUSED, result);
            Assert.AreEqual("agent_denied", LastAudit().Action);
            Assert.AreEqual(default(DateTime), _database.LastFrom);
            Assert.IsNull(tools.LastPriceProposal);
        }

        [TestMethod]
        [DataRow("problem_alerts")]
        [DataRow("suggest_price")]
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