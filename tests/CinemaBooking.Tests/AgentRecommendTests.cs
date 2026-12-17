// the recommend_films arm: the recommender of card 486 used by the chat (card 515) (owner: divyesh)
// the graph is built from the catalogue and the bookings in the fake database, so no sql and no ai
using CinemaBooking.Agent;
using CinemaBooking.DataStructures;
using CinemaBooking.Models;
using CinemaBooking.Services;
using CinemaBooking.Tests.Fakes;

namespace CinemaBooking.Tests;

[TestClass]
public class AgentRecommendTests
{
    // films: 1 Action 0, 2 Action 0, 3 Drama 0, 4 Action 18, 5 Western 0 (no other western, nobody booked it)
    // showings: 11 of film 1, 13 of film 3, 14 of film 4
    // member 100 booked films 1 and 3, so 1 and 3 are booked together
    private readonly FakeDatabase _database = new FakeDatabase();
    private readonly FakeUserRepository _users = new FakeUserRepository();

    private Tools MakeTools()
    {
        HashTable<int, Film> films = new HashTable<int, Film>();
        films.Add(1, new Film(1, "Harbour Lights", "Action", 2025, 100, 0, "a film", ""));
        films.Add(2, new Film(2, "Cane Fire", "Action", 2024, 110, 0, "a film", ""));
        films.Add(3, new Film(3, "Last Voyage", "Drama", 2023, 95, 0, "a film", ""));
        films.Add(4, new Film(4, "Night Cane", "Action", 2022, 90, 18, "a film", ""));
        films.Add(5, new Film(5, "Dust Road", "Western", 2021, 105, 0, "a film", ""));

        ShowingTable showings = new ShowingTable();
        DateTime later = DateTime.Today.AddDays(2).AddHours(20);
        showings.AddShowing(new Showing(11, 1, 1, later, 200m, new SeatGrid(8, 12)));
        showings.AddShowing(new Showing(13, 3, 1, later.AddHours(1), 200m, new SeatGrid(8, 12)));
        showings.AddShowing(new Showing(14, 4, 2, later, 200m, new SeatGrid(8, 12)));

        _database.SaveBooking(new Booking(0, "CB-AAAAAA", 11, 100, "", "", "", new[] { "A1" }, 200m, 20, 0, BookingStatus.Confirmed, DateTime.Now));
        _database.SaveBooking(new Booking(0, "CB-BBBBBB", 13, 100, "", "", "", new[] { "A1" }, 200m, 20, 0, BookingStatus.Confirmed, DateTime.Now));

        return new Tools(new FilmService(films), new ShowingService(showings), new BookingService(_database, showings), _database, _users);
    }

    private static AgentInput[] Input(string name, string value)
    {
        return new AgentInput[] { new AgentInput(name, value) };
    }

    [TestMethod]
    public void ListArms_HasRecommendFilmsWithFilmIdAndTitle()
    {
        foreach (ArmInfo arm in MakeTools().ListArms())
        {
            if (arm.Name == "recommend_films")
            {
                CollectionAssert.AreEqual(new[] { "film_id", "title" }, arm.InputNames);
                return;
            }
        }
        Assert.Fail("recommend_films is missing");
    }

    // film 1: film 3 is booked with it (1), films 2 and 4 have the same genre (3), film 4 is rated 18 so a guest never gets it
    [TestMethod]
    public void Recommend_ByFilmId_GivesTheNearestFilmsFirst()
    {
        string result = MakeTools().Run("recommend_films", Input("film_id", "1"), new AgentSession(Role.Guest, null));

        string[] lines = result.Split('\n');
        Assert.AreEqual(2, lines.Length, result);
        StringAssert.StartsWith(lines[0], "3 | Last Voyage | Drama | rated 0");
        StringAssert.StartsWith(lines[1], "2 | Cane Fire | Action | rated 0");
    }

    [TestMethod]
    public void Recommend_ByTitle_FindsTheFilmFirst()
    {
        string result = MakeTools().Run("recommend_films", Input("title", "harbour"), new AgentSession(Role.Guest, null));

        StringAssert.StartsWith(result, "3 | Last Voyage");
    }

    // a member with no film given gets films like the ones they booked, never one they booked
    [TestMethod]
    public void Recommend_MemberWithNoFilm_UsesTheirBookings()
    {
        string result = MakeTools().Run("recommend_films", new AgentInput[0],
            new AgentSession(Role.Customer, 100, null, DateTime.Today.AddYears(-30)));

        StringAssert.StartsWith(result, "2 | Cane Fire");
        Assert.IsFalse(result.Contains("Harbour Lights") || result.Contains("Last Voyage"), result);
    }

    // film 4 is rated 18: a guest with no date of birth is all ages, a 16 year old is too young, an adult and staff get it
    [TestMethod]
    public void Recommend_AgeLimit_FollowsTheSession()
    {
        Tools tools = MakeTools();
        AgentInput[] like_film_1 = Input("film_id", "1");

        Assert.IsFalse(tools.Run("recommend_films", like_film_1, new AgentSession(Role.Guest, null)).Contains("Night Cane"));
        Assert.IsFalse(tools.Run("recommend_films", like_film_1, new AgentSession(Role.Guest, null, null, DateTime.Today.AddYears(-16))).Contains("Night Cane"));
        StringAssert.Contains(tools.Run("recommend_films", like_film_1, new AgentSession(Role.Guest, null, null, DateTime.Today.AddYears(-30))), "Night Cane");
        StringAssert.Contains(tools.Run("recommend_films", like_film_1, new AgentSession(Role.Staff, null)), "Night Cane");
    }

    [TestMethod]
    public void Recommend_GuestWithNothingToStartFrom_IsBadInput()
    {
        Tools tools = MakeTools();

        StringAssert.StartsWith(tools.Run("recommend_films", new AgentInput[0], new AgentSession(Role.Guest, null)), "bad input");
        StringAssert.StartsWith(tools.Run("recommend_films", Input("title", "zzzz no such film"), new AgentSession(Role.Guest, null)), "bad input");
    }

    [TestMethod]
    public void Recommend_FilmWithNoNeighbours_SaysSo()
    {
        string result = MakeTools().Run("recommend_films", Input("film_id", "5"), new AgentSession(Role.Admin, null));

        Assert.AreEqual("no other films to recommend for this", result);
    }
}
