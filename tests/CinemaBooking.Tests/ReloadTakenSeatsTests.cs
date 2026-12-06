// tests for reloading the taken seats after the database refuses a booking, card 475 (owner: divyesh)
// a second booking service stands for another pc: it books a seat that our seat grid does not know about yet.

using CinemaBooking.DataStructures;
using CinemaBooking.Models;
using CinemaBooking.Services;
using CinemaBooking.Tests.Fakes;

namespace CinemaBooking.Tests;

[TestClass]
public class ReloadTakenSeatsTests
{
    private const string TAKEN_MESSAGE = "one of the seats was just taken, please choose again";

    // a fixed clock, so the showing date never becomes a past date
    private static DateTime Now()
    {
        return new DateTime(2026, 11, 22, 12, 0, 0);
    }

    // a fake database with showing 1 on screen 1, 8 rows by 12 seats
    private static FakeDatabase MakeDatabase()
    {
        FakeDatabase fake_database = new FakeDatabase();
        fake_database.SaveShowing(new Showing(1, 1, 1, new DateTime(2026, 12, 20, 20, 30, 0), 250m, new SeatGrid(8, 12)));
        return fake_database;
    }

    // a booking service with its own showing table, loaded from the database, like one pc
    private static BookingService MakeService(FakeDatabase fake_database, ShowingTable showing_table)
    {
        fake_database.LoadShowings(showing_table);
        return new BookingService(fake_database, showing_table, Now);
    }

    // the other pc books the seats, so the database holds them and our grid still shows them free
    private static void OtherPcBooks(FakeDatabase fake_database, string[] seat_codes)
    {
        BookingService other_service = MakeService(fake_database, new ShowingTable());
        bool is_booked = other_service.BookSeats(Role.Guest, null, "Asha", "asha@mail.com", "5712 3456",
            1, seat_codes, 0, out Booking? _, out string error_message);
        Assert.IsTrue(is_booked, error_message);
    }

    [TestMethod]
    public void BookSeats_DatabaseRefuses_SeatTakenElsewhereShowsAsTaken()
    {
        FakeDatabase fake_database = MakeDatabase();
        ShowingTable showing_table = new ShowingTable();
        BookingService service = MakeService(fake_database, showing_table);
        OtherPcBooks(fake_database, new string[] { "A1" });

        bool is_booked = service.BookSeats(Role.Guest, null, "Kevin", "kevin@mail.com", "5712 3456",
            1, new string[] { "A1", "A2" }, 0, out Booking? booking, out string error_message);

        Assert.IsFalse(is_booked);
        Assert.IsNull(booking);
        Assert.IsFalse(showing_table.GetGrid(1)!.IsSeatFree("A1"), "A1 is taken in the database, the grid must show it taken");
    }

    [TestMethod]
    public void BookSeats_DatabaseRefuses_MessageStillShows()
    {
        FakeDatabase fake_database = MakeDatabase();
        ShowingTable showing_table = new ShowingTable();
        BookingService service = MakeService(fake_database, showing_table);
        OtherPcBooks(fake_database, new string[] { "A1" });

        service.BookSeats(Role.Guest, null, "Kevin", "kevin@mail.com", "5712 3456",
            1, new string[] { "A1", "A2" }, 0, out Booking? _, out string error_message);

        Assert.AreEqual(TAKEN_MESSAGE, error_message);
    }

    [TestMethod]
    public void BookSeats_DatabaseRefuses_OurOtherSeatIsFreeAgain()
    {
        FakeDatabase fake_database = MakeDatabase();
        ShowingTable showing_table = new ShowingTable();
        BookingService service = MakeService(fake_database, showing_table);
        OtherPcBooks(fake_database, new string[] { "A1" });

        service.BookSeats(Role.Guest, null, "Kevin", "kevin@mail.com", "5712 3456",
            1, new string[] { "A1", "A2" }, 0, out Booking? _, out string _);

        Assert.IsTrue(showing_table.GetGrid(1)!.IsSeatFree("A2"), "A2 is not in the database, it must be free to choose again");
    }

    [TestMethod]
    public void BookSeats_DatabaseRefuses_EverySeatTakenElsewhereShowsAsTaken()
    {
        FakeDatabase fake_database = MakeDatabase();
        ShowingTable showing_table = new ShowingTable();
        BookingService service = MakeService(fake_database, showing_table);
        OtherPcBooks(fake_database, new string[] { "B5", "B6", "H12" });

        service.BookSeats(Role.Guest, null, "Kevin", "kevin@mail.com", "5712 3456",
            1, new string[] { "B6" }, 0, out Booking? _, out string _);

        SeatGrid grid = showing_table.GetGrid(1)!;
        Assert.IsFalse(grid.IsSeatFree("B5"));
        Assert.IsFalse(grid.IsSeatFree("B6"));
        Assert.IsFalse(grid.IsSeatFree("H12"));
        Assert.AreEqual(3, grid.ListTakenSeats().Length);
    }
}
