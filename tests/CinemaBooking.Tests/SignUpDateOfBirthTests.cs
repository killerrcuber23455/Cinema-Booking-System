// sign up with a date of birth (card 507): the date is checked and saved with the member (owner: kushal)
using CinemaBooking.Models;
using CinemaBooking.Services;
using CinemaBooking.Tests.Fakes;

namespace CinemaBooking.Tests;

[TestClass]
public class SignUpDateOfBirthTests
{
    private const string NAME = "Ann Lee";
    private const string EMAIL = "ann@x.com";
    private const string PHONE = "07123456789";
    private const string PASSWORD = "Secret123";
    private static readonly DateTime TODAY = new DateTime(2026, 12, 8, 10, 0, 0);

    private FakeUserRepository _users = new FakeUserRepository();
    private FakeDatabase _database = new FakeDatabase();
    private AuthService _service = null!;

    [TestInitialize]
    public void SetUp()
    {
        _users = new FakeUserRepository();
        _database = new FakeDatabase();
        _service = new AuthService(_users, new MemberService(_database, () => TODAY));
    }

    private void AssertNothingSaved()
    {
        Assert.IsNull(_users.FindByEmail(EMAIL));
        Assert.AreEqual(0, _database.GetAllMembers().Count());
    }

    [TestMethod]
    public void SignUp_ValidDateOfBirth_SavesTheAccountAndTheDateWithTheMember()
    {
        bool is_ok = _service.SignUp(NAME, EMAIL, PHONE, PASSWORD, new DateTime(2000, 5, 20), out string error_message);

        Assert.IsTrue(is_ok);
        Assert.AreEqual("", error_message);
        Assert.IsNotNull(_users.FindByEmail(EMAIL));
        Assert.AreEqual(new DateTime(2000, 5, 20), _database.GetAllMembers().First().DateOfBirth);
    }

    [TestMethod]
    public void SignUp_NoDateOfBirth_IsRefusedAndNothingIsSaved()
    {
        bool is_ok = _service.SignUp(NAME, EMAIL, PHONE, PASSWORD, null, out string error_message);

        Assert.IsFalse(is_ok);
        Assert.IsTrue(error_message.Contains("date of birth is required"));
        AssertNothingSaved();
    }

    [TestMethod]
    public void SignUp_DateOfBirthInTheFuture_IsRefusedAndNothingIsSaved()
    {
        bool is_ok = _service.SignUp(NAME, EMAIL, PHONE, PASSWORD, new DateTime(2027, 1, 1), out string error_message);

        Assert.IsFalse(is_ok);
        Assert.IsTrue(error_message.Contains("cannot be in the future"));
        AssertNothingSaved();
    }

    [TestMethod]
    public void SignUp_DateOfBirthMoreThan120YearsBack_IsRefusedAndNothingIsSaved()
    {
        bool is_ok = _service.SignUp(NAME, EMAIL, PHONE, PASSWORD, new DateTime(1900, 1, 1), out string error_message);

        Assert.IsFalse(is_ok);
        Assert.IsTrue(error_message.Contains("120 years"));
        AssertNothingSaved();
    }

    [TestMethod]
    public void SignUp_GoodDateOfBirthButShortPassword_IsRefusedAndNothingIsSaved()
    {
        bool is_ok = _service.SignUp(NAME, EMAIL, PHONE, "Abc1234", new DateTime(2000, 5, 20), out string error_message);

        Assert.IsFalse(is_ok);
        AssertNothingSaved();
    }
}