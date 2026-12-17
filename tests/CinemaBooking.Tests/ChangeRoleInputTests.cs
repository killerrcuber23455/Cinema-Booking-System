// tests for the boxes of the "change a role" part of the Settings page (owner: divyesh)
// written before the code for card 506, so they fail first (red) and pass after (green)
using CinemaBooking.Models;
using CinemaBooking.UI;

namespace CinemaBooking.Tests;

[TestClass]
public class ChangeRoleInputTests
{
    private static bool Create(out ChangeRoleInput? input, out string error_message,
        string email = "clerk@cinema.com", Role? role = Role.Staff)
    {
        return ChangeRoleInput.TryCreate(email, role, out input, out error_message);
    }

    [TestMethod]
    public void TryCreate_GoodValues_ReturnsTrueWithNoMessage()
    {
        bool is_good = Create(out ChangeRoleInput? input, out string error_message);

        Assert.IsTrue(is_good);
        Assert.AreEqual("", error_message);
        Assert.IsNotNull(input);
    }

    [TestMethod]
    public void TryCreate_GoodValues_KeepsEmailAndRole()
    {
        Create(out ChangeRoleInput? input, out string error_message);

        Assert.AreEqual("clerk@cinema.com", input!.Email);
        Assert.AreEqual(Role.Staff, input.NewRole);
    }

    [TestMethod]
    public void TryCreate_SpacesAroundEmail_AreRemoved()
    {
        Create(out ChangeRoleInput? input, out string error_message, email: " clerk@cinema.com ");

        Assert.AreEqual("clerk@cinema.com", input!.Email);
    }

    [TestMethod]
    public void TryCreate_AdminRole_IsAccepted()
    {
        bool is_good = Create(out ChangeRoleInput? input, out string error_message, role: Role.Admin);

        Assert.IsTrue(is_good);
        Assert.AreEqual(Role.Admin, input!.NewRole);
    }

    [TestMethod]
    public void TryCreate_BadEmail_SaysEmail()
    {
        bool is_good = Create(out ChangeRoleInput? input, out string error_message, email: "clerk");

        Assert.IsFalse(is_good);
        StringAssert.Contains(error_message, "email");
        Assert.IsNull(input);
    }

    [TestMethod]
    public void TryCreate_EmptyEmail_IsRefused()
    {
        bool is_good = Create(out ChangeRoleInput? input, out string error_message, email: "");

        Assert.IsFalse(is_good);
        Assert.AreNotEqual("", error_message);
    }

    [TestMethod]
    public void TryCreate_NullEmail_IsRefused()
    {
        bool is_good = Create(out ChangeRoleInput? input, out string error_message, email: null!);

        Assert.IsFalse(is_good);
        Assert.AreNotEqual("", error_message);
    }

    [TestMethod]
    public void TryCreate_NoRoleChosen_SaysRole()
    {
        bool is_good = Create(out ChangeRoleInput? input, out string error_message, role: null);

        Assert.IsFalse(is_good);
        StringAssert.Contains(error_message, "role must be Staff or Admin");
    }

    [TestMethod]
    public void TryCreate_CustomerRole_IsRefused()
    {
        bool is_good = Create(out ChangeRoleInput? input, out string error_message, role: Role.Customer);

        Assert.IsFalse(is_good);
        StringAssert.Contains(error_message, "role must be Staff or Admin");
    }

    [TestMethod]
    public void TryCreate_GuestRole_IsRefused()
    {
        bool is_good = Create(out ChangeRoleInput? input, out string error_message, role: Role.Guest);

        Assert.IsFalse(is_good);
        StringAssert.Contains(error_message, "role must be Staff or Admin");
    }

    [TestMethod]
    public void TryCreate_BothBoxesWrong_GivesTwoLinesEmailFirst()
    {
        bool is_good = Create(out ChangeRoleInput? input, out string error_message, email: "clerk", role: null);

        Assert.IsFalse(is_good);
        string[] lines = error_message.Split('\n');
        Assert.AreEqual(2, lines.Length);
        StringAssert.Contains(lines[0], "email");
        StringAssert.Contains(lines[1], "role must be Staff or Admin");
    }

    [TestMethod]
    public void CheckBoxes_GoodValues_GivesTwoEmptyMessages()
    {
        string[] messages = ChangeRoleInput.CheckBoxes("clerk@cinema.com", Role.Staff);

        Assert.AreEqual(ChangeRoleInput.BOX_COUNT, messages.Length);
        Assert.AreEqual("", messages[ChangeRoleInput.BOX_EMAIL]);
        Assert.AreEqual("", messages[ChangeRoleInput.BOX_ROLE]);
    }

    [TestMethod]
    public void CheckBoxes_BadEmailOnly_MarksOnlyTheEmailBox()
    {
        string[] messages = ChangeRoleInput.CheckBoxes("clerk", Role.Staff);

        Assert.AreNotEqual("", messages[ChangeRoleInput.BOX_EMAIL]);
        Assert.AreEqual("", messages[ChangeRoleInput.BOX_ROLE]);
    }
}
