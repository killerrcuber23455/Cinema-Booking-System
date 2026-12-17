// tests for looking up one member by id without loading every member, card 463 (owner: kushal)
using CinemaBooking.DataStructures;
using CinemaBooking.Models;
using CinemaBooking.Services;
using CinemaBooking.Tests.Fakes;

namespace CinemaBooking.Tests;

[TestClass]
public class GetMemberByIdTests
{
    private const int SHOWING_ID = 1;

    private FakeDatabase _database = null!;
    private BookingService _booking_service = null!;
    private int _member_id;

    [TestInitialize]
    public void Setup()
    {
        _database = new FakeDatabase();
        ShowingTable showings = new ShowingTable();
        showings.CreateShowing(SHOWING_ID, 1, 1, new DateTime(2026, 12, 1, 18, 0, 0), 250m, 8, 12);
        _booking_service = new BookingService(_database, showings, () => new DateTime(2026, 11, 1));

        _member_id = _database.SaveMember(new Member(0, "Ann", "ann@x.com", "5712 3456", Tier.Standard, 0, 0, new DateTime(2026, 1, 1)));
    }

    [TestMethod]
    public void GetMemberById_KnownMember_ReturnsThatMember()
    {
        Member? found = _database.GetMemberById(_member_id);

        Assert.IsNotNull(found);
        Assert.AreEqual(_member_id, found!.Id);
        Assert.AreEqual("Ann", found.Name);
    }

    [TestMethod]
    public void GetMemberById_UnknownId_ReturnsNull()
    {
        Assert.IsNull(_database.GetMemberById(999));
    }

    [TestMethod]
    public void GetMemberById_ZeroId_ReturnsNull()
    {
        Assert.IsNull(_database.GetMemberById(0));
    }

    [TestMethod]
    public void BookSeats_AsMember_DoesNotLoadEveryMember()
    {
        bool is_booked = _booking_service.BookSeats(Role.Customer, _member_id, "", "", "", SHOWING_ID,
            new string[] { "C5" }, 0, out Booking? booking, out string error_message);

        Assert.IsTrue(is_booked, error_message);
        Assert.IsNotNull(booking);
        Assert.AreEqual(0, _database.GetAllMembersCalls);
    }
}