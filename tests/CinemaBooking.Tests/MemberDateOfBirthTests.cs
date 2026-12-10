// tests for asking the date of birth when a member registers, card 507 (owner: kushal)
// written before the code, so they fail first (red) and pass after (green). the clock is given, so no test depends on today
using CinemaBooking.Models;
using CinemaBooking.Services;
using CinemaBooking.Tests.Fakes;

namespace CinemaBooking.Tests;

[TestClass]
public class MemberDateOfBirthTests
{
    private static readonly DateTime TODAY = new DateTime(2026, 12, 7, 9, 0, 0);

    private FakeDatabase _database = null!;
    private MemberService _service = null!;

    [TestInitialize]
    public void Setup()
    {
        _database = new FakeDatabase();
        _service = new MemberService(_database, () => TODAY);
    }

    [TestMethod]
    public void Register_WithAGoodDateOfBirth_SavesItOnTheMember()
    {
        int id = _service.RegisterMember("Ann Lee", "ann@x.com", "5712 3456", new DateTime(2010, 3, 15), out string error_message);

        Assert.IsTrue(id > 0, error_message);
        Assert.AreEqual(new DateTime(2010, 3, 15), _database.GetMemberById(id)!.DateOfBirth);
    }

    [TestMethod]
    public void Register_WithoutADateOfBirth_IsRefusedAndNothingIsSaved()
    {
        int id = _service.RegisterMember("Ann Lee", "ann@x.com", "5712 3456", null, out string error_message);

        Assert.AreEqual(-1, id);
        StringAssert.Contains(error_message, "date of birth is required");
        Assert.AreEqual(0, _database.GetAllMembers().Length);
    }
    [TestMethod]
    public void Register_WithADateOfBirthInTheFuture_IsRefused()
    {
        int id = _service.RegisterMember("Ann Lee", "ann@x.com", "5712 3456", TODAY.AddDays(1), out string error_message);

        Assert.AreEqual(-1, id);
        StringAssert.Contains(error_message, "future");
    }

    [TestMethod]
    public void Register_WithADateOfBirthMoreThan120YearsBack_IsRefused()
    {
        int id = _service.RegisterMember("Ann Lee", "ann@x.com", "5712 3456", TODAY.AddYears(-120).AddDays(-1), out string error_message);

        Assert.AreEqual(-1, id);
        StringAssert.Contains(error_message, "120");
    }

    [TestMethod]
    public void Register_WithABadNameAndNoDateOfBirth_ShowsBothMessages()
    {
        int id = _service.RegisterMember("", "ann@x.com", "5712 3456", null, out string error_message);

        Assert.AreEqual(-1, id);
        StringAssert.Contains(error_message, "name");
        StringAssert.Contains(error_message, "date of birth is required");
    }

    [TestMethod]
    public void Register_TheOldCallWithoutADateOfBirth_StillWorks()
    {
        int id = _service.RegisterMember("Ann Lee", "ann@x.com", "5712 3456", out string error_message);

        Assert.IsTrue(id > 0, error_message);
        Assert.IsNull(_database.GetMemberById(id)!.DateOfBirth);
    }
}