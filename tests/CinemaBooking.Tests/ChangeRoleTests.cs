// change role tests, written first so they fail until ChangeRole follows the rules (owner: shankar)
using CinemaBooking.Data;
using CinemaBooking.Models;
using CinemaBooking.Services;
using CinemaBooking.Tests.Fakes;
using System.Drawing;


namespace CinemaBooking.Tests;

[TestClass]
public class ChangeRoleTests
{
    private const string ADMIN_EMAIL = "boss@x.com";
    private const string TARGET_EMAIL = "ann@x.com";
    private const string PASSWORD = "Secret123";

    private const string NOT_ADMIN_MESSAGE = "only an admin can change roles";
    private const string BAD_ROLE_MESSAGE = "the new role must be staff or admin";
    private const string NO_EMAIL_MESSAGE = "please type the email of the account";
    private const string NOT_FOUND_MESSAGE = "there is no account with this email";
    private const string OWN_ROLE_MESSAGE = "you cannot change your own role";
    private const string SAVE_FAILED_MESSAGE = "the role could not be changed";
    private const string AUDIT_ROLE_CHANGED = "role_changed";
    private const string AUDIT_BY_ADMIN = "role_changed_by_admin";

    private FakeUserRepository _users = new FakeUserRepository();
    private AuthService _service = null;

    [TestInitialize]
    public void SetUp()
    {
        _users = new FakeUserRepository();
        _service = new AuthService(_users, new MemberService(new FakeDatabase()));
        _users.SaveUser(ADMIN_EMAIL, "hash", "salt", Role.Admin, null);

        // the target has a real hash so the login test works like in the app
        string salt = PasswordHasher.GenerateSalt();
        _users.SaveUser(TARGET_EMAIL, PasswordHasher.HashPassword(PASSWORD, salt),salt, Role.Customer, null);
    }

    private Role SavedRole(string email)
    {
        return _users.FindByEmail(email)!.Role;
    }

    private int CountAuditRows(string action)
    {
        int row_count = 0;
        for (int index = 0; index < _users.AuditRows.Count; index++)
        {
            if (_users.AuditRows[index].Action == action)
            {
                row_count++;
            }
        }
        return row_count;
    }

    // a refused call gives the reason, changes no role and records no change
    private void AssertRefused(bool is_ok, string error_message, string expected_message)
    {
        Assert.IsFalse(is_ok);
        Assert.AreEqual(expected_message, error_message);
        Assert.AreEqual(Role.Admin, SavedRole(ADMIN_EMAIL));
        Assert.AreEqual(Role.Customer, SavedRole(TARGET_EMAIL));
        Assert.AreEqual(0, CountAuditRows(AUDIT_ROLE_CHANGED));
        Assert.AreEqual(0, CountAuditRows(AUDIT_BY_ADMIN));
    }

    // an allowed call by the saved admin
    private void AssertChanged(string email, Role new_role)
    {
        bool is_ok = _service.ChangeRole(Role.Admin, ADMIN_EMAIL, email, new_role, out string error_message);

        Assert.IsTrue(is_ok);
        Assert.AreEqual("", error_message);
        Assert.AreEqual(new_role, SavedRole(email));
    }

    // the details of the only row that says which admin made the change
    private string AdminRowDetails()
    {
        Assert.AreEqual(1, CountAuditRows(AUDIT_BY_ADMIN));

        string details = "";

        for (int index = 0; index < _users.AuditRows.Count; index++)
        {
            if (_users.AuditRows[index].Action == AUDIT_BY_ADMIN)
            {
                details = _users.AuditRows[index].Details;
            }
        }

        return details;
    }

    // allowed changes

    [TestMethod]
    public void ChangeRole_CustomerToStaff_IsSaved()
    {
        AssertChanged(TARGET_EMAIL, Role.Staff);
    }

    [TestMethod]
    public void ChangeRole_StaffToAdmin_IsSaved()
    {
        _users.SaveUser("clerk@x.com", "hash", "salt", Role.Staff, null);

        AssertChanged("clerk@x.com", Role.Admin);
    }

    [TestMethod]
    public void ChangeRole_OtherAdminToStaff_IsSaved()
    {
        _users.SaveUser("second@x.com", "hash", "salt", Role.Admin, null);

        AssertChanged("second@x.com", Role.Staff);
    }

    [TestMethod]
    public void ChangeRole_CustomerToStaff_KeepsTheMemberLink()
    {
        _users.SaveUser("member@x.com", "hash", "salt", Role.Customer, 7);

        AssertChanged("member@x.com", Role.Staff);

        Assert.AreEqual(7, _users.FindByEmail("member@x.com")!.MemberId);
    }

    [TestMethod]
    public void ChangeRole_ThenLogin_GivesTheNewRole()
    {
        _service.ChangeRole(Role.Admin, ADMIN_EMAIL, TARGET_EMAIL, Role.Staff, out _);

        bool is_ok = _service.Login(TARGET_EMAIL, PASSWORD, out Role role, out _, out _);

        Assert.IsTrue(is_ok);
        Assert.AreEqual(Role.Staff, role);
    }

    [TestMethod]
    public void ChangeRole_ActingEmailInOtherCaseWithSpaces_IsAllowed()
    {
        bool is_ok = _service.ChangeRole(Role.Admin, "  BOSS@x.com ", TARGET_EMAIL, Role.Staff, out _);

        Assert.IsTrue(is_ok);
        Assert.AreEqual(Role.Staff, SavedRole(TARGET_EMAIL));
    }

    [TestMethod]
    public void ChangeRole_TargetEmailInOtherCaseWithSpaces_IsAllowed()
    {
        AssertChanged("  ANN@x.com ", Role.Staff);
    }

    // the audit log

    [TestMethod]
    public void ChangeRole_Success_AuditNamesTheAdminAndTheTarget()
    {
        _service.ChangeRole(Role.Admin, "  BOSS@x.com ", "  ANN@x.com ", Role.Staff, out _);

        Assert.AreEqual("boss@x.com set ann@x.com to Staff", AdminRowDetails());
        Assert.AreEqual(1, CountAuditRows(AUDIT_ROLE_CHANGED));
    }

    [TestMethod]
    public void ChangeRole_LongTargetEmail_IsCutInTheAudit()
    {
        string long_email = new string('a', 300) + "@x.com";
        _users.SaveUser(long_email, "hash", "salt", Role.Customer, null);

        AssertChanged(long_email, Role.Staff);

        Assert.AreEqual("boss@x.com set " + new string('a', 200) + " to Staff", AdminRowDetails());
    }

    // who can change a role

    [TestMethod]
    public void ChangeRole_ActingStaff_IsRefused()
    {
        bool is_ok = _service.ChangeRole(Role.Staff, ADMIN_EMAIL, TARGET_EMAIL, Role.Staff, out string error_message);

        AssertRefused(is_ok, error_message, NOT_ADMIN_MESSAGE);
    }

    [TestMethod]
    public void ChangeRole_ActingCustomer_IsRefused()
    {
        bool is_ok = _service.ChangeRole(Role.Customer, ADMIN_EMAIL, TARGET_EMAIL, Role.Staff, out string error_message);

        AssertRefused(is_ok, error_message, NOT_ADMIN_MESSAGE);
    }

    [TestMethod]
    public void ChangeRole_ActingGuest_IsRefused()
    {
        bool is_ok = _service.ChangeRole(Role.Guest, ADMIN_EMAIL, TARGET_EMAIL, Role.Staff, out string error_message);

        AssertRefused(is_ok, error_message, NOT_ADMIN_MESSAGE);
    }

    [TestMethod]
    public void ChangeRole_ClaimsAdminButSavedStaff_IsRefused()
    {
        _users.SaveUser("clerk@x.com", "hash", "salt", Role.Staff, null);

        bool is_ok = _service.ChangeRole(Role.Admin, "clerk@x.com", TARGET_EMAIL, Role.Staff, out string error_message);

        AssertRefused(is_ok, error_message, NOT_ADMIN_MESSAGE);
    }

    [TestMethod]
    public void ChangeRole_ActingEmailUnknown_IsRefused()
    {
        bool is_ok = _service.ChangeRole(Role.Admin, "nobody@x.com", TARGET_EMAIL, Role.Staff, out string error_message);

        AssertRefused(is_ok, error_message, NOT_ADMIN_MESSAGE);
    }

    [TestMethod]
    public void ChangeRole_ActingEmailNull_IsRefused()
    {
        bool is_ok = _service.ChangeRole(Role.Admin, null!, TARGET_EMAIL, Role.Staff, out string error_message);

        AssertRefused(is_ok, error_message, NOT_ADMIN_MESSAGE);
    }

    [TestMethod]
    public void ChangeRole_ActingEmailEmpty_IsRefused()
    {
        bool is_ok = _service.ChangeRole(Role.Admin, "", TARGET_EMAIL, Role.Staff, out string error_message);

        AssertRefused(is_ok, error_message, NOT_ADMIN_MESSAGE);
    }

    [TestMethod]
    public void ChangeRole_NotAdminAndMissingTarget_GivesNotAdmin()
    {
        bool is_ok = _service.ChangeRole(Role.Staff, ADMIN_EMAIL, "nobody@x.com", Role.Staff, out string error_message);

        AssertRefused(is_ok, error_message, NOT_ADMIN_MESSAGE);
    }

    // the target and the new role

    [TestMethod]
    public void ChangeRole_TargetNotFound_IsRefused()
    {
        bool is_ok = _service.ChangeRole(Role.Admin, ADMIN_EMAIL, "nobody@x.com", Role.Staff, out string error_message);

        AssertRefused(is_ok, error_message, NOT_FOUND_MESSAGE);
    }

    [TestMethod]
    public void ChangeRole_TargetEmailEmpty_IsRefused()
    {
        bool is_ok = _service.ChangeRole(Role.Admin, ADMIN_EMAIL, "", Role.Staff, out string error_message);

        AssertRefused(is_ok, error_message, NO_EMAIL_MESSAGE);
    }

    [TestMethod]
    public void ChangeRole_TargetEmailNull_IsRefused()
    {
        bool is_ok = _service.ChangeRole(Role.Admin, ADMIN_EMAIL, null!, Role.Staff, out string error_message);

        AssertRefused(is_ok, error_message, NO_EMAIL_MESSAGE);
    }

    [TestMethod]
    public void ChangeRole_OwnRole_IsRefused()
    {
        bool is_ok = _service.ChangeRole(Role.Admin, ADMIN_EMAIL, ADMIN_EMAIL, Role.Staff, out string error_message);

        AssertRefused(is_ok, error_message, OWN_ROLE_MESSAGE);
    }

    [TestMethod]
    public void ChangeRole_OwnEmailInOtherCaseWithSpaces_IsRefused()
    {
        bool is_ok = _service.ChangeRole(Role.Admin, ADMIN_EMAIL, "  BOSS@x.com ", Role.Staff, out string error_message);

        AssertRefused(is_ok, error_message, OWN_ROLE_MESSAGE);
    }

    [TestMethod]
    public void ChangeRole_UnknownRole_IsRefused()
    {
        bool is_ok = _service.ChangeRole(Role.Admin, ADMIN_EMAIL, TARGET_EMAIL, (Role)99, out string error_message);

        AssertRefused(is_ok, error_message, BAD_ROLE_MESSAGE);
    }

    [TestMethod]
    public void ChangeRole_NewRoleGuest_IsRefused()
    {
        bool is_ok = _service.ChangeRole(Role.Admin, ADMIN_EMAIL, TARGET_EMAIL, Role.Guest, out string error_message);

        AssertRefused(is_ok, error_message, BAD_ROLE_MESSAGE);
    }

    // staff accounts have no member record, so they cannot become customers
    [TestMethod]
    public void ChangeRole_StaffToCustomer_IsRefused()
    {
        _users.SaveUser("clerk@x.com", "hash", "salt", Role.Staff, null);

        bool is_ok = _service.ChangeRole(Role.Admin, ADMIN_EMAIL, "clerk@x.com", Role.Customer, out string error_message);

        AssertRefused(is_ok, error_message, BAD_ROLE_MESSAGE);
        Assert.AreEqual(Role.Staff, SavedRole("clerk@x.com"));
    }

    [TestMethod]
    public void ChangeRole_SetRoleFails_IsRefused()
    {
        _users.FailSetRole = true;

        bool is_ok = _service.ChangeRole(Role.Admin, ADMIN_EMAIL, TARGET_EMAIL, Role.Staff, out string error_message);

        AssertRefused(is_ok, error_message, SAVE_FAILED_MESSAGE);
    }
}