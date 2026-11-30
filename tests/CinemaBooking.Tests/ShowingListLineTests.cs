// tests for the line shown for each showing in the staff and admin showings list (owner: divyesh)
// written before the code for card 350, so they fail first (red) and pass after (green)
using CinemaBooking.DataStructures;
using CinemaBooking.Models;
using CinemaBooking.UI;

namespace CinemaBooking.Tests;

[TestClass]
public class ShowingListLineTests
{
    private static Showing MakeShowing()
    {
        return new Showing(3, 10, 2, new DateTime(2026, 12, 1, 18, 30, 0), 250m, new SeatGrid(8, 12));
    }

    [TestMethod]
    public void Describe_KnownFilmAndScreen_ShowsTheirNamesNotTheIds()
    {
        string line = ShowingListLine.Describe(MakeShowing(), "Dune", "Screen A");

        Assert.AreEqual("3  -  Dune, Screen A  -  2026-12-01 18:30  -  250.00", line);
    }

    [TestMethod]
    public void Describe_UnknownFilm_ShowsTheFilmIdInstead()
    {
        string line = ShowingListLine.Describe(MakeShowing(), null, "Screen A");

        Assert.AreEqual("3  -  film 10, Screen A  -  2026-12-01 18:30  -  250.00", line);
    }

    [TestMethod]
    public void Describe_UnknownScreen_ShowsTheScreenIdInstead()
    {
        string line = ShowingListLine.Describe(MakeShowing(), "Dune", null);

        Assert.AreEqual("3  -  Dune, screen 2  -  2026-12-01 18:30  -  250.00", line);
    }

    [TestMethod]
    public void Describe_BlankNames_ShowTheIdsInstead()
    {
        string line = ShowingListLine.Describe(MakeShowing(), "  ", "");

        Assert.AreEqual("3  -  film 10, screen 2  -  2026-12-01 18:30  -  250.00", line);
    }
}
