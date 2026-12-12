// the agent opens a page of the site for the person, only from a fixed list (card 523) (owner: divyesh)
// written before the code, so they fail first (red) and pass after (green)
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
    public class AgentOpenPageTests
    {
        private const string OPEN_PAGE = "open_page";

        // far in the future, so these tests never go out of date
        private static readonly DateTime LATER = new DateTime(2099, 1, 5, 18, 0, 0);

        private readonly HashTable<int, Film> _films = new HashTable<int, Film>();
        private readonly ShowingTable _showing_table = new ShowingTable();
        private readonly FakeDatabase _database = new FakeDatabase();
        private readonly FakeUserRepository _user_repository = new FakeUserRepository();

        // film 3 and its showing 2
        private Tools MakeTools()
        {
            _films.Add(3, new Film(3, "Jaws", "Thriller", 1975, 124, 12, "a film", ""));
            _showing_table.AddShowing(new Showing(2, 3, 1, LATER, 200m, new SeatGrid(8, 12)));

            return new Tools(new FilmService(_films), new ShowingService(_showing_table), new BookingService(_database, _showing_table),
                _database, _user_repository);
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

        private static AgentInput[] Page(string page, params AgentInput[] more)
        {
            AgentInput[] inputs = new AgentInput[more.Length + 1];
            inputs[0] = new AgentInput("page", page);
            for (int index = 0; index < more.Length; index++)
            {
                inputs[index + 1] = more[index];
            }
            return inputs;
        }

        // ---------- pages on the list ----------

        [TestMethod]
        public void OpenPage_WhatsOn_GivesTheFilmsPage()
        {
            Tools tools = MakeTools();

            tools.Run(OPEN_PAGE, Page("whats_on"), SessionFor(Role.Guest));

            Assert.IsNotNull(tools.LastPage);
            Assert.AreEqual("/films.html", tools.LastPage.Url);
        }

        [TestMethod]
        public void OpenPage_WhatsOnWithASearch_PutsTheTitleInTheAddress()
        {
            Tools tools = MakeTools();

            tools.Run(OPEN_PAGE, Page("whats_on", new AgentInput("title", "jaws 2")), SessionFor(Role.Guest));

            Assert.IsNotNull(tools.LastPage);
            Assert.AreEqual("/films.html?title=jaws%202", tools.LastPage.Url);
        }

        [TestMethod]
        public void OpenPage_Film_GivesThatFilmsPage()
        {
            Tools tools = MakeTools();

            tools.Run(OPEN_PAGE, Page("film", new AgentInput("film_id", "3")), SessionFor(Role.Customer));

            Assert.IsNotNull(tools.LastPage);
            Assert.AreEqual("/film.html?id=3", tools.LastPage.Url);
        }

        [TestMethod]
        public void OpenPage_FilmThatDoesNotExist_IsRefusedAndOpensNothing()
        {
            Tools tools = MakeTools();

            string result = tools.Run(OPEN_PAGE, Page("film", new AgentInput("film_id", "99")), SessionFor(Role.Guest));

            Assert.IsNull(tools.LastPage);
            StringAssert.Contains(result, "film");
        }

        [TestMethod]
        public void OpenPage_SeatMapWithSuggestedSeats_PicksThemInTheAddress()
        {
            Tools tools = MakeTools();

            tools.Run(OPEN_PAGE, Page("seat_map", new AgentInput("showing_id", "2"), new AgentInput("seat_codes", "c5, c6")), SessionFor(Role.Guest));

            Assert.IsNotNull(tools.LastPage);
            Assert.AreEqual("/seats.html?showing=2&seats=C5,C6", tools.LastPage.Url);
        }

        [TestMethod]
        public void OpenPage_SeatMapWithoutSeats_OpensTheMapWithNothingPicked()
        {
            Tools tools = MakeTools();

            tools.Run(OPEN_PAGE, Page("seat_map", new AgentInput("showing_id", "2")), SessionFor(Role.Guest));

            Assert.IsNotNull(tools.LastPage);
            Assert.AreEqual("/seats.html?showing=2", tools.LastPage.Url);
        }

        [TestMethod]
        [DataRow("C5;DROP")]
        [DataRow("ZZ99")]
        [DataRow("A1,A2,A3,A4,A5,A6,A7")]
        public void OpenPage_SeatMapWithBadSeats_IsRefusedAndOpensNothing(string seats)
        {
            Tools tools = MakeTools();

            tools.Run(OPEN_PAGE, Page("seat_map", new AgentInput("showing_id", "2"), new AgentInput("seat_codes", seats)), SessionFor(Role.Guest));

            Assert.IsNull(tools.LastPage);
        }

        [TestMethod]
        public void OpenPage_SeatMapOfAShowingThatDoesNotExist_IsRefused()
        {
            Tools tools = MakeTools();

            tools.Run(OPEN_PAGE, Page("seat_map", new AgentInput("showing_id", "77")), SessionFor(Role.Guest));

            Assert.IsNull(tools.LastPage);
        }

        [TestMethod]
        public void OpenPage_SignInAndCreateAccount_OpenTheWelcomePanels()
        {
            Tools tools = MakeTools();

            tools.Run(OPEN_PAGE, Page("sign_in"), SessionFor(Role.Guest));
            Assert.IsNotNull(tools.LastPage);
            Assert.AreEqual("/?open=signin", tools.LastPage.Url);

            tools.Run(OPEN_PAGE, Page("create_account"), SessionFor(Role.Guest));
            Assert.IsNotNull(tools.LastPage);
            Assert.AreEqual("/?open=signup", tools.LastPage.Url);
        }

        [TestMethod]
        public void OpenPage_MyBookings_OnlyForAMember()
        {
            Tools tools = MakeTools();

            tools.Run(OPEN_PAGE, Page("my_bookings"), SessionFor(Role.Customer));
            Assert.IsNotNull(tools.LastPage);
            Assert.AreEqual("/bookings.html", tools.LastPage.Url);

            tools.Run(OPEN_PAGE, Page("my_bookings"), SessionFor(Role.Guest));
            Assert.IsNull(tools.LastPage);
        }

        // ---------- the admin pages ----------

        [TestMethod]
        public void OpenPage_AdminPage_OpensForTheAdmin()
        {
            Tools tools = MakeTools();

            tools.Run(OPEN_PAGE, Page("admin_showings"), SessionFor(Role.Admin));

            Assert.IsNotNull(tools.LastPage);
            Assert.AreEqual("/admin.html#showings", tools.LastPage.Url);
        }

        [TestMethod]
        [DataRow(Role.Guest)]
        [DataRow(Role.Customer)]
        [DataRow(Role.Staff)]
        public void OpenPage_AdminPage_IsRefusedForEveryOtherRole(Role role)
        {
            Tools tools = MakeTools();

            tools.Run(OPEN_PAGE, Page("admin_overview"), SessionFor(role));

            Assert.IsNull(tools.LastPage);
        }

        [TestMethod]
        public void OpenPage_FrontDesk_OpensForStaffButNotForAMember()
        {
            Tools tools = MakeTools();

            tools.Run(OPEN_PAGE, Page("front_desk"), SessionFor(Role.Staff));
            Assert.IsNotNull(tools.LastPage);
            Assert.AreEqual("/admin.html#desk", tools.LastPage.Url);

            tools.Run(OPEN_PAGE, Page("front_desk"), SessionFor(Role.Customer));
            Assert.IsNull(tools.LastPage);
        }

        // ---------- anything not on the list ----------

        [TestMethod]
        [DataRow("https://example.com")]
        [DataRow("/admin.html")]
        [DataRow("javascript:alert(1)")]
        [DataRow("")]
        public void OpenPage_PageNotOnTheList_IsRefusedAndOpensNothing(string page)
        {
            Tools tools = MakeTools();

            string result = tools.Run(OPEN_PAGE, Page(page), SessionFor(Role.Admin));

            Assert.IsNull(tools.LastPage);
            StringAssert.Contains(result, "not on the list");
        }

        [TestMethod]
        public void Run_AnotherArmAfterOpenPage_ClearsThePage()
        {
            Tools tools = MakeTools();
            tools.Run(OPEN_PAGE, Page("whats_on"), SessionFor(Role.Guest));

            tools.Run("search_films", new AgentInput[] { new AgentInput("title", "Jaws") }, SessionFor(Role.Guest));

            Assert.IsNull(tools.LastPage);
        }

        [TestMethod]
        public void ListArms_HasOpenPageWithItsInputs()
        {
            ArmInfo? found = null;
            foreach (ArmInfo arm in MakeTools().ListArms())
            {
                if (arm.Name == OPEN_PAGE)
                {
                    found = arm;
                }
            }

            Assert.IsNotNull(found, "the ai should be told about open_page");
            CollectionAssert.AreEquivalent(new string[] { "page", "film_id", "showing_id", "seat_codes", "title" }, found.InputNames);
        }

        // ---------- the loop ----------

        [TestMethod]
        public async Task Loop_OpenPage_StopsAndGivesThePageToTheWindow()
        {
            Tools tools = MakeTools();
            FakeAiClient ai = new FakeAiClient(
                AiReply.ArmCall(OPEN_PAGE, Page("film", new AgentInput("film_id", "3"))),
                AiReply.Ok("this should not be asked"));
            AgentLoop loop = new AgentLoop(ai, tools, new MemoryQueue(), _user_repository);

            AgentResult result = await loop.RunAsync("take me to Jaws", SessionFor(Role.Guest), CancellationToken.None);

            Assert.IsNotNull(result.Page);
            Assert.AreEqual("/film.html?id=3", result.Page.Url);
            Assert.AreEqual(1, ai.CallCount);
        }
    }
}
