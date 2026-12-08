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

            ShowingTable showing_table = new ShowingTable();
            FakeDatabase database = new FakeDatabase();

            return new Tools(new FilmService(_films), new ShowingService(showing_table),
                new BookingService(database, showing_table), database, _user_repository);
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
    }
}