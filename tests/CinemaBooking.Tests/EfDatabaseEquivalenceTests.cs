// tests that EfDatabase gives the same answers as the ADO.NET Database on the TEST database (owner: kushal)
// the same read is made through both classes, and the films, screens, showings and members must match field by field
using CinemaBooking.Data;
using CinemaBooking.Data.Ef;
using CinemaBooking.DataStructures;
using CinemaBooking.Models;

namespace CinemaBooking.Tests;

// these tests share the TEST database with the other database tests, so they must not run beside other tests
[DoNotParallelize]
[TestClass]
[TestCategory("Database")]
public class EfDatabaseEquivalenceTests
{
    private const int FUTURE_SHOWING_ID = 9101;
    private const int PAST_SHOWING_ID = 9102;
    private const string BOOKING_REFERENCE = "EQ-0001";

    private Database _ado = null!;
    private EfDatabase _ef = null!;
    private int _member_with_birth_date_id;

    // the TEST database connection string is set once on this computer as CINEMA_TEST_DB
    [TestInitialize]
    public void SetUp()
    {
        string? connection_string = Environment.GetEnvironmentVariable("CINEMA_TEST_DB");

        if (string.IsNullOrWhiteSpace(connection_string))
        {
            Assert.Inconclusive("CINEMA_TEST_DB is not set, the TEST database is needed for this test");
        }
        if (!connection_string.Contains("Test", StringComparison.OrdinalIgnoreCase))
        {
            Assert.Inconclusive("CINEMA_TEST_DB does not look like the TEST database, nothing was run");
        }

        _ado = new Database(connection_string);
        _ef = new EfDatabase(connection_string);
        AddTheRowsTheTestsCompare();
    }

    // adds the rows the tests compare, through ADO.NET, only when they are not there yet
    private void AddTheRowsTheTestsCompare()
    {
        if (_ado.GetFilmAgeRating(9101) == -1)
        {
            _ado.SaveFilm(new Film(9101, "Eq Plain Film", "Drama", 2020, 90, 12, "", ""));
        }
        if (_ado.GetFilmAgeRating(9102) == -1)
        {
            Film full_film = new Film(9102, "Eq Full Film", "Action", 2021, 120, 15, "a film with everything", "eq.jpg");
            full_film.TrailerUrl = "https://www.youtube.com/watch?v=abcdefghijk";
            _ado.SaveFilm(full_film);
        }

        if (_ado.FindShowingForDisplay(FUTURE_SHOWING_ID) == null)
        {
            _ado.SaveShowing(new Showing(FUTURE_SHOWING_ID, 9101, 1, new DateTime(2030, 1, 1, 18, 0, 0), 250m, new SeatGrid(8, 12)));
        }
        if (_ado.FindShowingForDisplay(PAST_SHOWING_ID) == null)
        {
            _ado.SaveShowing(new Showing(PAST_SHOWING_ID, 9102, 2, new DateTime(2020, 1, 1, 18, 0, 0), 300m, new SeatGrid(10, 14)));
        }

        MakeMember("Eq Member One", "eq.one@example.test", "5000001");
        _member_with_birth_date_id = MakeMember("Eq Member Two", "eq.two@example.test", "5000002");
        _ado.UpdateMemberDateOfBirth(_member_with_birth_date_id, new DateTime(2000, 5, 20));

        if (!_ado.ReferenceExists(BOOKING_REFERENCE))
        {
            string[] seats = new string[] { "A1", "A2" };
            _ado.SaveBooking(new Booking(0, BOOKING_REFERENCE, FUTURE_SHOWING_ID, null, "Eq Guest", "eq.guest@example.test", "5000009", seats, 500m, 0, 0, BookingStatus.Confirmed, DateTime.Now));
        }
    }

    // saves a member, or finds the one that is already there with the same email
    private int MakeMember(string name, string email, string phone)
    {
        int id = _ado.SaveMember(new Member(0, name, email, phone, Tier.Standard, 0, 0, DateTime.Now));
        if (id != -1)
        {
            return id;
        }
        Member existing = Array.Find(_ado.GetAllMembers(), m => m.Email == email)!;
        return existing.Id;
    }

    private static void AssertSameFilm(Film expected, Film? actual)
    {
        Assert.IsNotNull(actual, "film " + expected.Id + " is missing");
        Assert.AreEqual(expected.Title, actual.Title);
        Assert.AreEqual(expected.Genre, actual.Genre);
        Assert.AreEqual(expected.Year, actual.Year);
        Assert.AreEqual(expected.DurationMinutes, actual.DurationMinutes);
        Assert.AreEqual(expected.AgeRating, actual.AgeRating);
        Assert.AreEqual(expected.Description, actual.Description);
        Assert.AreEqual(expected.PosterFile, actual.PosterFile);
        Assert.AreEqual(expected.TrailerUrl, actual.TrailerUrl);
    }

    private static void AssertSameScreen(CinemaScreen expected, CinemaScreen? actual)
    {
        Assert.IsNotNull(actual, "screen " + expected.Id + " is missing");
        Assert.AreEqual(expected.Name, actual.Name);
        Assert.AreEqual(expected.RowCount, actual.RowCount);
        Assert.AreEqual(expected.SeatsPerRow, actual.SeatsPerRow);
    }

    [TestMethod]
    public void LoadFilms_EfGivesTheSameFilmsAsAdo()
    {
        HashTable<int, Film> ado_table = new HashTable<int, Film>();
        HashTable<int, Film> ef_table = new HashTable<int, Film>();

        int ado_count = _ado.LoadFilms(ado_table);
        int ef_count = _ef.LoadFilms(ef_table);

        Assert.AreEqual(ado_count, ef_count);
        Assert.IsGreaterThanOrEqualTo(2, ef_count);
        foreach (Film film in ado_table.ListAll())
        {
            AssertSameFilm(film, ef_table.Find(film.Id));
        }
    }

    [TestMethod]
    public void LoadFilms_FilmWithEverythingKeepsDescriptionPosterAndTrailer()
    {
        HashTable<int, Film> ef_table = new HashTable<int, Film>();
        _ef.LoadFilms(ef_table);

        Film? full_film = ef_table.Find(9102);

        Assert.IsNotNull(full_film);
        Assert.AreEqual("a film with everything", full_film.Description);
        Assert.AreEqual("eq.jpg", full_film.PosterFile);
        Assert.AreEqual("https://www.youtube.com/watch?v=abcdefghijk", full_film.TrailerUrl);
    }

    [TestMethod]
    public void LoadScreens_EfGivesTheSameScreensAsAdo()
    {
        HashTable<int, CinemaScreen> ado_table = new HashTable<int, CinemaScreen>();
        HashTable<int, CinemaScreen> ef_table = new HashTable<int, CinemaScreen>();

        int ado_count = _ado.LoadScreens(ado_table);
        int ef_count = _ef.LoadScreens(ef_table);

        Assert.AreEqual(ado_count, ef_count);
        Assert.IsGreaterThanOrEqualTo(1, ef_count);
        foreach (CinemaScreen screen in ado_table.ListAll())
        {
            AssertSameScreen(screen, ef_table.Find(screen.Id));
        }
    }

    private static void AssertSameShowing(Showing expected, Showing? actual)
    {
        Assert.IsNotNull(actual, "showing " + expected.Id + " is missing");
        Assert.AreEqual(expected.FilmId, actual.FilmId);
        Assert.AreEqual(expected.ScreenId, actual.ScreenId);
        Assert.AreEqual(expected.StartsAt, actual.StartsAt);
        Assert.AreEqual(expected.Price, actual.Price);
        Assert.AreEqual(expected.SeatGrid.Rows, actual.SeatGrid.Rows);
        Assert.AreEqual(expected.SeatGrid.SeatsPerRow, actual.SeatGrid.SeatsPerRow);
        CollectionAssert.AreEqual(expected.SeatGrid.ListTakenSeats(), actual.SeatGrid.ListTakenSeats());
    }

    [TestMethod]
    public void LoadShowings_EfGivesTheSameShowingsAsAdo()
    {
        ShowingTable ado_table = new ShowingTable();
        ShowingTable ef_table = new ShowingTable();

        int ado_count = _ado.LoadShowings(ado_table);
        int ef_count = _ef.LoadShowings(ef_table);

        Assert.AreEqual(ado_count, ef_count);
        foreach (Showing showing in ado_table.ListAll())
        {
            AssertSameShowing(showing, ef_table.FindShowing(showing.Id));
        }
    }

    [TestMethod]
    public void LoadShowings_EfMarksTheBookedSeatsOnTheGrid()
    {
        ShowingTable ef_table = new ShowingTable();
        _ef.LoadShowings(ef_table);

        Showing? showing = ef_table.FindShowing(FUTURE_SHOWING_ID);

        Assert.IsNotNull(showing);
        Assert.IsFalse(showing.SeatGrid.IsSeatFree("A1"));
        Assert.IsFalse(showing.SeatGrid.IsSeatFree("A2"));
        Assert.IsTrue(showing.SeatGrid.IsSeatFree("A3"));
    }

    [TestMethod]
    public void LoadFutureShowings_EfKeepsOnlyShowingsAfterTheGivenTime()
    {
        DateTime from_time = new DateTime(2025, 1, 1);
        ShowingTable ado_table = new ShowingTable();
        ShowingTable ef_table = new ShowingTable();

        int ado_count = _ado.LoadFutureShowings(ado_table, from_time);
        int ef_count = _ef.LoadFutureShowings(ef_table, from_time);

        Assert.AreEqual(ado_count, ef_count);
        Assert.IsNotNull(ef_table.FindShowing(FUTURE_SHOWING_ID));
        Assert.IsNull(ef_table.FindShowing(PAST_SHOWING_ID));
    }

    [TestMethod]
    public void FindShowingForDisplay_KnownShowing_EfGivesTheSameShowingAsAdo()
    {
        Showing? from_ado = _ado.FindShowingForDisplay(PAST_SHOWING_ID);
        Showing? from_ef = _ef.FindShowingForDisplay(PAST_SHOWING_ID);

        Assert.IsNotNull(from_ado);
        AssertSameShowing(from_ado, from_ef);
    }

    [TestMethod]
    public void FindShowingForDisplay_UnknownShowing_ReturnsNull()
    {
        Assert.IsNull(_ef.FindShowingForDisplay(-5));
    }

    [TestMethod]
    public void FindShowingForDisplay_DoesNotMarkTakenSeats()
    {
        Showing? from_ef = _ef.FindShowingForDisplay(FUTURE_SHOWING_ID);

        Assert.IsNotNull(from_ef);
        Assert.IsTrue(from_ef.SeatGrid.IsSeatFree("A1"));
    }

    [TestMethod]
    public void GetAllMembers_EfGivesTheSameMembersAsAdo()
    {
        Member[] from_ado = _ado.GetAllMembers();
        Member[] from_ef = _ef.GetAllMembers();

        Assert.HasCount(from_ado.Length, from_ef);
        for (int i = 0; i < from_ado.Length; i++)
        {
            AssertSameMember(from_ado[i], from_ef[i]);
        }
    }

    [TestMethod]
    public void GetMemberById_KnownMember_KeepsTheDateOfBirth()
    {
        Member? from_ef = _ef.GetMemberById(_member_with_birth_date_id);

        Assert.IsNotNull(from_ef);
        Assert.AreEqual(new DateTime(2000, 5, 20), from_ef.DateOfBirth);
        AssertSameMember(_ado.GetMemberById(_member_with_birth_date_id)!, from_ef);
    }

    [TestMethod]
    public void GetMemberById_UnknownMember_ReturnsNull()
    {
        Assert.IsNull(_ef.GetMemberById(-5));
    }

    [TestMethod]
    public void GetFilmAgeRating_KnownFilm_GivesItsRating()
    {
        Assert.AreEqual(12, _ef.GetFilmAgeRating(9101));
        Assert.AreEqual(15, _ef.GetFilmAgeRating(9102));
    }

    [TestMethod]
    public void GetFilmAgeRating_UnknownFilm_ReturnsMinusOne()
    {
        Assert.AreEqual(-1, _ef.GetFilmAgeRating(-5));
    }

    [TestMethod]
    public void GetTakenSeats_ShowingWithABooking_EfGivesTheSameSeatsAsAdo()
    {
        string[] from_ado = _ado.GetTakenSeats(FUTURE_SHOWING_ID);
        string[] from_ef = _ef.GetTakenSeats(FUTURE_SHOWING_ID);

        CollectionAssert.AreEqual(from_ado, from_ef);
        CollectionAssert.AreEqual(new string[] { "A1", "A2" }, from_ef);
    }

    [TestMethod]
    public void GetTakenSeats_ShowingWithNoBooking_ReturnsAnEmptyArray()
    {
        Assert.IsEmpty(_ef.GetTakenSeats(PAST_SHOWING_ID));
    }

    private static void AssertSameMember(Member expected, Member? actual)
    {
        Assert.IsNotNull(actual, "member " + expected.Id + " is missing");
        Assert.AreEqual(expected.Id, actual.Id);
        Assert.AreEqual(expected.Name, actual.Name);
        Assert.AreEqual(expected.Email, actual.Email);
        Assert.AreEqual(expected.Phone, actual.Phone);
        Assert.AreEqual(expected.Tier, actual.Tier);
        Assert.AreEqual(expected.Points, actual.Points);
        Assert.AreEqual(expected.LifetimePoints, actual.LifetimePoints);
        Assert.AreEqual(expected.DateOfBirth, actual.DateOfBirth);
    }
}
