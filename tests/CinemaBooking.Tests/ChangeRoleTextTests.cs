// tests for the words of the "change a role" part (owner: divyesh)
// written before the code for card 506, so they fail first (red) and pass after (green)
using CinemaBooking.Models;
using CinemaBooking.UI;

namespace CinemaBooking.Tests;

[TestClass]
public class ChangeRoleTextTests
{
    [TestMethod]
    public void SuccessMessage_Staff_NamesTheEmailAndTheRole()
    {
        Assert.AreEqual("ann@cinema.com is now Staff", ChangeRoleText.SuccessMessage("ann@cinema.com", Role.Staff));
    }

    [TestMethod]
    public void SuccessMessage_Admin_NamesTheEmailAndTheRole()
    {
        Assert.AreEqual("ann@cinema.com is now Admin", ChangeRoleText.SuccessMessage("ann@cinema.com", Role.Admin));
    }
}
