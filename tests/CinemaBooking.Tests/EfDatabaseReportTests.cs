// tests that EfDatabase gives the same report answers as the ADO.NET Database on the TEST database (owner: kushal)
// card 509 and 520: occupancy, film sales and the cancelled count are read through both classes and must match
using System.Text.Json;
using CinemaBooking.Data;
using CinemaBooking.Data.Ef;
using CinemaBooking.DataStructures;
using CinemaBooking.Models;

namespace CinemaBooking.Tests;

// these tests share the TEST database with the other database tests, so they must not run beside other tests
[DoNotParallelize]
[TestClass]
[TestCategory("Database")]
public class EfDatabaseReportTests
{
    private const int FILM_ID = 9201;
    private const int SHOWING_ID = 9201;

    private Database _ado = null!;
    private IDatabase _ef = null!;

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

    // adds a film, a showing in 2031, one confirmed and one cancelled booking, only when they are not there yet
    private void AddTheRowsTheTestsCompare()
    {
        if (_ado.GetFilmAgeRating(FILM_ID) == -1)
        {
            _ado.SaveFilm(new Film(FILM_ID, "Eqr Film", "Drama", 2020, 90, 12, "", ""));
        }

        if (_ado.FindShowingForDisplay(SHOWING_ID) == null)
        {
            _ado.SaveShowing(new Showing(SHOWING_ID, FILM_ID, 1, new DateTime(2031, 1, 1, 18, 0, 0), 250m, new SeatGrid(8, 12)));
        }

        if (!_ado.ReferenceExists("EQR-0001"))
        {
            string[] seats = new string[] { "B1", "B2" };
            _ado.SaveBooking(new Booking(0, "EQR-0001", SHOWING_ID, null, "Eqr Guest", "eqr.guest@example.test", "5000011", seats, 500m, 0, 0, BookingStatus.Confirmed, DateTime.Now));
        }

        if (!_ado.ReferenceExists("EQR-0002"))
        {
            string[] seats = new string[] { "B3" };
            _ado.SaveBooking(new Booking(0, "EQR-0002", SHOWING_ID, null, "Eqr Guest", "eqr.guest@example.test", "5000012", seats, 250m, 0, 0, BookingStatus.Cancelled, DateTime.Now));
        }
    }

    // the rows as text, so every field is compared without naming each one
    private static string AsText(object value)
    {
        return JsonSerializer.Serialize(value);
    }

    [TestMethod]
    public void GetShowingOccupancy_Ef_GivesTheSameRowsAsAdo()
    {
        DateTime from_time = new DateTime(2031, 1, 1);
        DateTime to_time = new DateTime(2031, 1, 2);

        ShowingOccupancy[] from_ado = _ado.GetShowingOccupancy(from_time, to_time);
        ShowingOccupancy[] from_ef = _ef.GetShowingOccupancy(from_time, to_time);

        Assert.IsTrue(from_ado.Length > 0);
        Assert.AreEqual(AsText(from_ado), AsText(from_ef));
    }

    [TestMethod]
    public void GetFilmSales_Ef_GivesTheSameRowsAsAdo()
    {
        DateTime from_time = DateTime.Today.AddDays(-30);
        DateTime to_time = DateTime.Today.AddDays(2);

        FilmSales[] from_ado = _ado.GetFilmSales(from_time, to_time);
        FilmSales[] from_ef = _ef.GetFilmSales(from_time, to_time);

        Assert.IsTrue(from_ado.Length > 0);
        Assert.Contains("\"FilmId\":9201", AsText(from_ado));
        Assert.AreEqual(AsText(from_ado), AsText(from_ef));
    }

    [TestMethod]
    public void GetCancelledCount_Ef_GivesTheSameCountAsAdo()
    {
        DateTime from_time = DateTime.Today.AddDays(-30);
        DateTime to_time = DateTime.Today.AddDays(2);

        int from_ado = _ado.GetCancelledCount(from_time, to_time);
        int from_ef = _ef.GetCancelledCount(from_time, to_time);

        Assert.IsTrue(from_ado > 0);
        Assert.AreEqual(from_ado, from_ef);
    }
}