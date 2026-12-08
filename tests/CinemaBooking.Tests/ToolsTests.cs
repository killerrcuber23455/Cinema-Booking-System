// tests for the arms of the ai agent, they use the fakes and never call the real api (owner: shankar)
using CinemaBooking.Agent;
using CinemaBooking.DataStructures;
using CinemaBooking.Models;
using CinemaBooking.Services;
using CinemaBooking.Tests.Fakes;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CinemaBooking.Tests
{
    [TestClass]
    public class ToolsTests
    {
        private const string REFUSED_TEXT = "this is not allowed for your role";

        private readonly HashTable<int, Film> _films = new HashTable<int, Film>();
        private readonly FakeUserRepository _user_repository = new FakeUserRepository();
        private readonly ShowingTable _showing_table = new ShowingTable();

        private void AddFilm(int film_id, string title, string genre)
        {
            _films.Add(film_id, new Film(film_id, title, genre, 2020, 120, 12, "a film", ""));
        }

        // three films, then the tools built on the real services and the fakes
        private Tools MakeTools()
        {
            AddFilm(1, "Star Wars", "Sci-Fi");
            AddFilm(2, "A Star Is Born", "Drama");
            AddFilm(3, "Jaws", "Thriller");

            FakeDatabase database = new FakeDatabase();

            return new Tools(new FilmService(_films), new ShowingService(_showing_table),
                new BookingService(database, _showing_table), database, _user_repository);
        }

        private static string Search(Tools tools, params AgentInput[] inputs)
        {
            return tools.Run("search_films", inputs, new AgentSession(Role.Guest, null));
        }

        [TestMethod]
        [DataRow(Role.Guest)]
        [DataRow(Role.Customer)]
        [DataRow(Role.Staff)]
        [DataRow(Role.Admin)]
        public void Run_SearchFilms_EveryRole_IsAllowed(Role role)
        {
            Tools tools = MakeTools();
            AgentInput[] inputs = { new AgentInput("title", "jaws") };

            string result = tools.Run("search_films", inputs, new AgentSession(role, null));

            Assert.AreEqual("3 | Jaws | Thriller", result);
        }

        [TestMethod]
        public void Run_SearchFilms_PartTitleAnyCase_FindsBoth()
        {
            string result = Search(MakeTools(), new AgentInput("title", "sTaR"));

            Assert.IsTrue(result.Contains("1 | Star Wars | Sci-Fi"));
            Assert.IsTrue(result.Contains("2 | A Star Is Born | Drama"));
            Assert.IsFalse(result.Contains("Jaws"));
        }

        [TestMethod]
        public void Run_SearchFilms_PartGenreOnly_Finds()
        {
            string result = Search(MakeTools(), new AgentInput("genre", "SCI"));

            Assert.AreEqual("1 | Star Wars | Sci-Fi", result);
        }

        [TestMethod]
        public void Run_SearchFilms_TitleAndGenre_GenreMustMatchFully()
        {
            Tools tools = MakeTools();

            string full_genre = Search(tools, new AgentInput("title", "star"), new AgentInput("genre", "drama"));
            string part_genre = Search(tools, new AgentInput("title", "star"), new AgentInput("genre", "dra"));

            Assert.AreEqual("2 | A Star Is Born | Drama", full_genre);
            Assert.AreEqual("no films found", part_genre);
        }

        [TestMethod]
        public void Run_SearchFilms_NoInputs_ListsAllFilms()
        {
            string result = Search(MakeTools());

            Assert.AreEqual(3, result.Split('\n').Length);
        }

        [TestMethod]
        public void Run_SearchFilms_NullInputList_ListsAllFilms()
        {
            string result = MakeTools().Run("search_films", null!, new AgentSession(Role.Guest, null));

            Assert.AreEqual(3, result.Split('\n').Length);
        }

        [TestMethod]
        public void Run_SearchFilms_NullValueAndExtraName_AreIgnored()
        {
            string result = Search(MakeTools(), new AgentInput("title", null!), new AgentInput("author", "x"));

            Assert.AreEqual(3, result.Split('\n').Length);
        }

        [TestMethod]
        public void Run_SearchFilms_NoMatch_SaysNoFilmsFound()
        {
            string result = Search(MakeTools(), new AgentInput("title", "zzz"));

            Assert.AreEqual("no films found", result);
        }

        [TestMethod]
        public void Run_SearchFilms_TwelveFilms_ShowsTenAndCountsTheRest()
        {
            Tools tools = MakeTools();

            for (int film_id = 4; film_id <= 12; film_id++)
            {
                AddFilm(film_id, "Film " + film_id, "Drama");
            }

            string[] lines = Search(tools).Split('\n');

            Assert.AreEqual(11, lines.Length);
            Assert.AreEqual("and 2 more", lines[10]);
        }

        [TestMethod]
        [DataRow("delete_film")]
        [DataRow("")]
        public void Run_UnknownArm_IsRefusedAndAudited(string arm_name)
        {
            string result = MakeTools().Run(arm_name, new AgentInput[0], new AgentSession(Role.Admin, null, 1));

            Assert.AreEqual(REFUSED_TEXT, result);
            Assert.AreEqual(1, _user_repository.AuditRows.Count);
            Assert.AreEqual("agent_denied", _user_repository.AuditRows[0].Action);
            Assert.AreEqual("unknown arm", _user_repository.AuditRows[0].Details);
        }

        [TestMethod]
        public void Run_SearchFilms_RoleThatDoesNotExist_IsRefused()
        {
            string result = MakeTools().Run("search_films", new AgentInput[0], new AgentSession((Role)99, null));

            Assert.AreEqual(REFUSED_TEXT, result);
            Assert.AreEqual("agent_denied", _user_repository.AuditRows[0].Action);
            Assert.AreEqual("search_films", _user_repository.AuditRows[0].Details);
        }

        [TestMethod]
        public void Run_SearchFilms_SignedIn_WritesAuditRowWithUserId()
        {
            AgentInput[] inputs = { new AgentInput("title", "star") };

            MakeTools().Run("search_films", inputs, new AgentSession(Role.Customer, 5, 7));

            Assert.AreEqual(1, _user_repository.AuditRows.Count);
            Assert.AreEqual(7, _user_repository.AuditRows[0].UserId);
            Assert.AreEqual("agent_done", _user_repository.AuditRows[0].Action);
            Assert.AreEqual("search_films, 2 films", _user_repository.AuditRows[0].Details);
        }

        [TestMethod]
        public void Run_SearchFilms_Guest_AuditUserIdIsNull()
        {
            Search(MakeTools());

            Assert.IsNull(_user_repository.AuditRows[0].UserId);
        }

        [TestMethod]
        public void Run_SearchFilms_TypedEmailAndPhone_NotInResultOrAudit()
        {
            string result = Search(MakeTools(), new AgentInput("title", "ann@example.com 57123456"));

            Assert.IsFalse(result.Contains("ann@example.com"));
            Assert.IsFalse(result.Contains("57123456"));
            Assert.IsFalse(_user_repository.AuditRows[0].Details.Contains("ann@example.com"));
            Assert.IsFalse(_user_repository.AuditRows[0].Details.Contains("57123456"));
        }

        // far in the future, so these tests never go out of date
        private static readonly DateTime LATER = new DateTime(2099, 1, 5, 18, 0, 0);
        private const string BAD_FILM_ID = "bad input: film_id must be a number";

        private void AddShowing(int showing_id, int film_id, DateTime starts_at)
        {
            _showing_table.AddShowing(new Showing(showing_id, film_id, 1, starts_at, 200m, new SeatGrid(8, 12)));
        }

        private static string ListShowings(Tools tools, string film_id)
        {
            AgentInput[] inputs = { new AgentInput("film_id", film_id) };
            return tools.Run("list_showings", inputs, new AgentSession(Role.Guest, null));
        }

        [TestMethod]
        [DataRow(Role.Guest)]
        [DataRow(Role.Customer)]
        [DataRow(Role.Staff)]
        [DataRow(Role.Admin)]
        public void Run_ListShowings_EveryRole_IsAllowed(Role role)
        {
            Tools tools = MakeTools();
            AddShowing(2, 3, LATER);
            AgentInput[] inputs = { new AgentInput("film_id", "3") };

            string result = tools.Run("list_showings", inputs, new AgentSession(role, null));

            Assert.AreEqual("2 | screen 1 | 2099-01-05 18:00 | Rs 200.00", result);
        }

        [TestMethod]
        public void Run_ListShowings_TwoShowings_EarliestFirstAndOnlyThatFilm()
        {
            Tools tools = MakeTools();
            AddShowing(5, 1, LATER.AddDays(1));
            AddShowing(6, 1, LATER);
            AddShowing(7, 3, LATER);

            string result = ListShowings(tools, "1");

            Assert.AreEqual("6 | screen 1 | 2099-01-05 18:00 | Rs 200.00\n5 | screen 1 | 2099-01-06 18:00 | Rs 200.00", result);
        }

        [TestMethod]
        public void Run_ListShowings_StartedShowing_IsLeftOut()
        {
            Tools tools = MakeTools();
            AddShowing(1, 3, new DateTime(2020, 1, 1, 18, 0, 0));
            AddShowing(2, 3, LATER);

            string result = ListShowings(tools, "3");

            Assert.AreEqual("2 | screen 1 | 2099-01-05 18:00 | Rs 200.00", result);
        }

        [TestMethod]
        public void Run_ListShowings_FilmWithoutShowings_SaysNone()
        {
            string result = ListShowings(MakeTools(), "2");

            Assert.AreEqual("no showings found", result);
        }

        [TestMethod]
        [DataRow("")]
        [DataRow("abc")]
        [DataRow("0")]
        [DataRow("-3")]
        [DataRow("2.5")]
        public void Run_ListShowings_BadFilmId_IsRefusedAndAudited(string film_id)
        {
            string result = ListShowings(MakeTools(), film_id);

            Assert.AreEqual(BAD_FILM_ID, result);
            Assert.AreEqual("agent_bad_input", _user_repository.AuditRows[0].Action);
            Assert.AreEqual("list_showings", _user_repository.AuditRows[0].Details);
        }

        [TestMethod]
        public void Run_ListShowings_NoInputs_IsBadInput()
        {
            string result = MakeTools().Run("list_showings", new AgentInput[0], new AgentSession(Role.Guest, null));

            Assert.AreEqual(BAD_FILM_ID, result);
        }

        [TestMethod]
        public void Run_ListShowings_TwelveShowings_ShowsTenAndCountsTheRest()
        {
            Tools tools = MakeTools();

            for (int showing_id = 1; showing_id <= 12; showing_id++)
            {
                AddShowing(showing_id, 3, LATER.AddDays(showing_id));
            }

            string[] lines = ListShowings(tools, "3").Split('\n');

            Assert.HasCount(11, lines);
            Assert.AreEqual("and 2 more", lines[10]);
        }

        [TestMethod]
        public void Run_ListShowings_RoleThatDoesNotExist_IsRefused()
        {
            AgentInput[] inputs = { new AgentInput("film_id", "3") };

            string result = MakeTools().Run("list_showings", inputs, new AgentSession((Role)99, null));

            Assert.AreEqual(REFUSED_TEXT, result);
            Assert.AreEqual("list_showings", _user_repository.AuditRows[0].Details);
        }

        [TestMethod]
        public void Run_ListShowings_SignedIn_WritesAuditRow()
        {
            Tools tools = MakeTools();
            AddShowing(2, 3, LATER);
            AgentInput[] inputs = { new AgentInput("film_id", "3") };

            tools.Run("list_showings", inputs, new AgentSession(Role.Customer, 5, 7));

            Assert.AreEqual(7, _user_repository.AuditRows[0].UserId);
            Assert.AreEqual("agent_done", _user_repository.AuditRows[0].Action);
            Assert.AreEqual("list_showings, 1 showings", _user_repository.AuditRows[0].Details);
        }

        [TestMethod]
        public void Run_ListShowings_TypedEmail_NotInResultOrAudit()
        {
            string result = ListShowings(MakeTools(), "ann@example.com");

            Assert.AreEqual(BAD_FILM_ID, result);
            Assert.DoesNotContain("ann@example.com", result);
            Assert.DoesNotContain("ann@example.com", _user_repository.AuditRows[0].Details);
        }

        //check_free_seats
        private const string BAD_SHOWING_ID = "bad input: showing_id must be a number";

        // small 2 by 3 screen keeps the expected seat lists short
        private void AddSmallShowing(int showing_id, DateTime starts_at, params string[] taken_seats)
        {
            SeatGrid grid = new SeatGrid(2, 3);
            if (taken_seats.Length > 0)
            {
                grid.BookSeats(taken_seats);
            }
            _showing_table.AddShowing(new Showing(showing_id, 1, 1, starts_at, 200m, grid));
        }

        private static string CheckFreeSeats(Tools tools, string showing_id)
        {
            AgentInput[] inputs = { new AgentInput("showing_id", showing_id) };
            return tools.Run("check_free_seats", inputs, new AgentSession(Role.Guest, null));
        }

        [TestMethod]
        [DataRow(Role.Guest)]
        [DataRow(Role.Customer)]
        [DataRow(Role.Staff)]
        [DataRow(Role.Admin)]
        public void Run_CheckFreeSeats_EveryRole_IsAllowed(Role role)
        {
            AddSmallShowing(4, LATER);
            Tools tools = MakeTools();
            AgentInput[] inputs = { new AgentInput("showing_id", "4") };

            string result = tools.Run("check_free_seats", inputs, new AgentSession(role, null));

            Assert.AreEqual("6 free: A1, A2, A3, B1, B2, B3", result);
        }

        [TestMethod]
        public void Run_CheckFreeSeats_TakenSeats_AreLeftOut()
        {
            AddSmallShowing(4, LATER, "A1", "B2");

            string result = CheckFreeSeats(MakeTools(), "4");

            Assert.AreEqual("4 free: A2, A3, B1, B3", result);
        }

        [TestMethod]
        public void Run_CheckFreeSeats_SoldOut_SaysNoFreeSeats()
        {
            AddSmallShowing(4, LATER, "A1", "A2", "A3", "B1", "B2", "B3");

            Assert.AreEqual("no free seats", CheckFreeSeats(MakeTools(), "4"));
        }

        [TestMethod]
        public void Run_CheckFreeSeats_UnknownShowing_SaysNotFound()
        {
            Assert.AreEqual("showing not found", CheckFreeSeats(MakeTools(), "99"));
        }

        [TestMethod]
        public void Run_CheckFreeSeats_StartedShowing_SaysStarted()
        {
            AddSmallShowing(4, new DateTime(2020, 1, 5, 18, 0, 0));

            Assert.AreEqual("this showing has already started", CheckFreeSeats(MakeTools(), "4"));
        }

        [TestMethod]
        [DataRow("")]
        [DataRow("abc")]
        [DataRow("0")]
        [DataRow("-3")]
        [DataRow("2.5")]
        public void Run_CheckFreeSeats_BadShowingId_IsRefusedAndAudited(string showing_id)
        {
            string result = CheckFreeSeats(MakeTools(), showing_id);

            Assert.AreEqual(BAD_SHOWING_ID, result);
            Assert.AreEqual("agent_bad_input", _user_repository.AuditRows[0].Action);
            Assert.AreEqual("check_free_seats", _user_repository.AuditRows[0].Details);
        }

        [TestMethod]
        public void Run_CheckFreeSeats_NoInputs_IsBadInput()
        {
            string result = MakeTools().Run("check_free_seats", new AgentInput[0], new AgentSession(Role.Guest, null));

            Assert.AreEqual(BAD_SHOWING_ID, result);
        }

        [TestMethod]
        public void Run_CheckFreeSeats_RoleThatDoesNotExist_IsRefused()
        {
            AddSmallShowing(4, LATER);
            AgentInput[] inputs = { new AgentInput("showing_id", "4") };

            string result = MakeTools().Run("check_free_seats", inputs, new AgentSession((Role)99, null));

            Assert.AreEqual(REFUSED_TEXT, result);
            Assert.AreEqual("check_free_seats", _user_repository.AuditRows[0].Details);
        }

        [TestMethod]
        public void Run_CheckFreeSeats_SignedIn_WritesAuditRow()
        {
            AddSmallShowing(4, LATER, "A1");
            AgentInput[] inputs = { new AgentInput("showing_id", "4") };

            MakeTools().Run("check_free_seats", inputs, new AgentSession(Role.Customer, 3, 7));

            Assert.AreEqual(1, _user_repository.AuditRows.Count);
            Assert.AreEqual(7, _user_repository.AuditRows[0].UserId);
            Assert.AreEqual("agent_done", _user_repository.AuditRows[0].Action);
            Assert.AreEqual("check_free_seats, 5 free", _user_repository.AuditRows[0].Details);
        }

        [TestMethod]
        public void Run_CheckFreeSeats_TypedEmail_NotInResultOrAudit()
        {
            string result = CheckFreeSeats(MakeTools(), "ann@example.com");

            Assert.AreEqual(BAD_SHOWING_ID, result);
            Assert.IsFalse(_user_repository.AuditRows[0].Details.Contains("ann@example.com"));
        }

        [TestMethod]
        public void Run_CheckFreeSeats_FullSizeScreen_ListsEverySeat()
        {
            AddShowing(4, 1, LATER);

            string result = CheckFreeSeats(MakeTools(), "4");

            Assert.IsTrue(result.StartsWith("96 free: A1, A2, "));
            Assert.IsTrue(result.EndsWith(", H11, H12"));
        }

        [TestMethod]
        public void GetFreeSeats_GivesFreeCodesRowByRow()
        {
            AddSmallShowing(4, LATER, "A2");

            string[]? free_seats = new ShowingService(_showing_table).GetFreeSeats(4);

            CollectionAssert.AreEqual(new string[] { "A1", "A3", "B1", "B2", "B3" }, free_seats);
        }

        [TestMethod]
        public void GetFreeSeats_SoldOut_IsEmpty()
        {
            AddSmallShowing(4, LATER, "A1", "A2", "A3", "B1", "B2", "B3");

            string[]? free_seats = new ShowingService(_showing_table).GetFreeSeats(4);

            CollectionAssert.AreEqual(new string[0], free_seats);
        }

        [TestMethod]
        public void GetFreeSeats_UnknownShowing_IsNull()
        {
            Assert.IsNull(new ShowingService(_showing_table).GetFreeSeats(99));
        }

    }
}