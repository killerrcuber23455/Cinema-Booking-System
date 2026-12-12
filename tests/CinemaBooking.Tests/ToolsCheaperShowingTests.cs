// tests for the cheaper or quieter showing hint a customer gets with a booking proposal (card 520, owner: kushal)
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
    public class ToolsCheaperShowingTests
    {
        // far in the future, so these tests never go out of date
        private static readonly DateTime LATER = new DateTime(2099, 1, 5, 18, 0, 0);
        private static readonly DateTime DAY = LATER.Date;
        private static readonly DateTime ADULT_BIRTHDAY = new DateTime(1990, 1, 1);

        private readonly HashTable<int, Film> _films = new HashTable<int, Film>();
        private readonly ShowingTable _showing_table = new ShowingTable();
        private readonly FakeDatabase _database = new FakeDatabase();
        private readonly FakeUserRepository _user_repository = new FakeUserRepository();

        // two films, and showing 2: Jaws on screen 1 at 18:00 for Rs 200, nothing sold
        private Tools MakeTools()
        {
            _films.Add(1, new Film(1, "Star Wars", "Sci-Fi", 1977, 121, 12, "a film", ""));
            _films.Add(3, new Film(3, "Jaws", "Thriller", 1975, 124, 12, "a film", ""));
            _database.AddFilm(_films.Find(1)!);
            _database.AddFilm(_films.Find(3)!);
            AddShowing(2, 3, LATER, 200m, 0);

            return new Tools(new FilmService(_films), new ShowingService(_showing_table),
                new BookingService(_database, _showing_table), _database, _user_repository);
        }

        // adds a showing on screen 1 of 96 seats with the first taken_seats seats already taken
        private void AddShowing(int showing_id, int film_id, DateTime starts_at, decimal price, int taken_seats)
        {
            SeatGrid grid = new SeatGrid(8, 12);
            if (taken_seats > 0)
            {
                string[] codes = new string[taken_seats];
                for (int index = 0; index < taken_seats; index++)
                {
                    codes[index] = ((char)('A' + index / 12)).ToString() + (index % 12 + 1);
                }
                grid.BookSeats(codes);
            }
            _showing_table.AddShowing(new Showing(showing_id, film_id, 1, starts_at, price, grid));
        }

        // asks for seat A1 of showing 2 as the given role
        private string Prepare(Tools tools, Role role, string seat_codes = "A1")
        {
            Member member = new Member(0, "Ann Lee", "ann@example.com", "57123456", Tier.Standard, 0, 0, new DateTime(2026, 1, 1));
            member.DateOfBirth = ADULT_BIRTHDAY;
            int member_id = _database.SaveMember(member);
            AgentSession session = role == Role.Customer
                ? new AgentSession(role, member_id, 7, ADULT_BIRTHDAY)
                : new AgentSession(role, null, 7, ADULT_BIRTHDAY);

            AgentInput[] inputs = { new AgentInput("showing_id", "2"), new AgentInput("seat_codes", seat_codes) };
            return tools.Run("prepare_booking", inputs, session);
        }

        [TestMethod]
        public void Hint_ACheaperAndQuieterShowing_IsListed()
        {
            Tools tools = MakeTools();
            AddShowing(3, 3, DAY.AddHours(14), 150m, 0);

            string result = Prepare(tools, Role.Customer);

            Assert.Contains("also that day: the 14:00 is Rs 50 cheaper and quieter (showing 3)", result);
        }

        [TestMethod]
        public void Hint_ACheaperShowingThatIsBusy_SaysOnlyCheaper()
        {
            Tools tools = MakeTools();
            AddShowing(5, 3, DAY.AddHours(12), 150m, 60);

            string result = Prepare(tools, Role.Customer);

            Assert.Contains("the 12:00 is Rs 50 cheaper (showing 5)", result);
            Assert.DoesNotContain("quieter", result);
        }

        [TestMethod]
        public void Hint_AQuieterShowingAtTheSamePrice_SaysOnlyQuieter()
        {
            Tools tools = MakeTools();
            AddShowing(6, 3, DAY.AddHours(10), 200m, 0);

            string result = Prepare(tools, Role.Customer);

            Assert.Contains("the 10:00 is quieter (showing 6)", result);
            Assert.DoesNotContain("cheaper", result);
        }

        [TestMethod]
        public void Hint_AShowingThatIsBusyAndNotCheaper_IsLeftOut()
        {
            Tools tools = MakeTools();
            AddShowing(4, 3, DAY.AddHours(20), 200m, 60);

            string result = Prepare(tools, Role.Customer);

            Assert.DoesNotContain("showing 4", result);
        }

        [TestMethod]
        public void Hint_AShowingOnAnotherDay_IsLeftOut()
        {
            Tools tools = MakeTools();
            AddShowing(8, 3, DAY.AddDays(1).AddHours(14), 100m, 0);

            string result = Prepare(tools, Role.Customer);

            Assert.DoesNotContain("showing 8", result);
        }

        [TestMethod]
        public void Hint_AnotherFilmOnTheSameDay_IsLeftOut()
        {
            Tools tools = MakeTools();
            AddShowing(9, 1, DAY.AddHours(14), 100m, 0);

            string result = Prepare(tools, Role.Customer);

            Assert.DoesNotContain("showing 9", result);
        }

        [TestMethod]
        public void Hint_AShowingWithoutFreeSeats_IsLeftOut()
        {
            Tools tools = MakeTools();
            AddShowing(7, 3, DAY.AddHours(14), 100m, 96);

            string result = Prepare(tools, Role.Customer);

            Assert.DoesNotContain("showing 7", result);
        }

        [TestMethod]
        public void Hint_TheProposedShowingItself_IsNeverListed()
        {
            Tools tools = MakeTools();

            string result = Prepare(tools, Role.Customer);

            Assert.DoesNotContain("also that day", result);
        }
        [TestMethod]
        [DataRow(Role.Guest)]
        [DataRow(Role.Staff)]
        [DataRow(Role.Admin)]
        public void Hint_IsOnlyForACustomer(Role role)
        {
            Tools tools = MakeTools();
            AddShowing(3, 3, DAY.AddHours(14), 150m, 0);

            string result = Prepare(tools, role);

            Assert.StartsWith("proposal, not booked yet", result);
            Assert.DoesNotContain("also that day", result);
        }

        [TestMethod]
        public void Hint_ListsAtMostThreeShowings()
        {
            Tools tools = MakeTools();
            for (int hour = 9; hour <= 12; hour++)
            {
                AddShowing(10 + hour, 3, DAY.AddHours(hour), 100m, 0);
            }

            string result = Prepare(tools, Role.Customer);

            Assert.AreEqual(3, result.Split("also that day").Length - 1);
        }

        [TestMethod]
        public void Hint_ListsTheEarlierShowingFirst()
        {
            Tools tools = MakeTools();
            AddShowing(3, 3, DAY.AddHours(14), 150m, 0);
            AddShowing(6, 3, DAY.AddHours(10), 150m, 0);

            string result = Prepare(tools, Role.Customer);

            Assert.IsTrue(result.IndexOf("the 10:00") >= 0);
            Assert.IsTrue(result.IndexOf("the 10:00") < result.IndexOf("the 14:00"));
        }

        [TestMethod]
        public void Hint_DoesNotChangeTheProposal()
        {
            Tools tools = MakeTools();
            AddShowing(3, 3, DAY.AddHours(14), 150m, 0);

            Prepare(tools, Role.Customer);

            Assert.IsNotNull(tools.LastProposal);
            Assert.AreEqual(2, tools.LastProposal.ShowingId);
            Assert.AreEqual(200m, tools.LastProposal.TotalPrice);
        }

        [TestMethod]
        public void Hint_IsNotAddedWhenTheProposalIsRefused()
        {
            Tools tools = MakeTools();
            AddShowing(3, 3, DAY.AddHours(14), 150m, 0);

            string result = Prepare(tools, Role.Customer, "Z99");

            Assert.DoesNotContain("also that day", result);
        }
    }
}