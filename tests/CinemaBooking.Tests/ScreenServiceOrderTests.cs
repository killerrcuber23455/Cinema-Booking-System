// tests that ScreenService.ListScreens puts screens in id order when they arrive out of order (owner: irwin)
// card 490 found that the insertion sort in ListScreens never had to move a screen,
// because Screen 1 and Screen 2 always come out of the hash table in order already.

using CinemaBooking.Models;
using CinemaBooking.Services;
using CinemaBooking.Tests.Fakes;

namespace CinemaBooking.Tests;

[TestClass]
public class ScreenServiceOrderTests
{
    // COV-07: the hash table starts with 16 slots, so screens 17 and 33 go in the same slot as screen 1.
    // if the starting size in HashTable changes, change 17 and 33 to 1 + the new size and 1 + twice the new size,
    // or the screens come out in order and the sort has nothing to move.
    // they come out of the table as 1, 17, 33, 2, and the sort has to move screen 2 down past 33 and 17.
    [TestMethod]
    public void ListScreens_ScreensOutOfOrder_AreGivenBackLowestIdFirst()
    {
        // arrange: the fake database starts with screens 1 and 2, then we add 17 and 33
        FakeDatabase database = new FakeDatabase();
        database.SaveScreen(new CinemaScreen(17, "Screen 17", 8, 12));
        database.SaveScreen(new CinemaScreen(33, "Screen 33", 8, 12));
        ScreenService service = new ScreenService(database);

        // act
        CinemaScreen[] screens = service.ListScreens(Role.Admin, out string error);

        // assert: all four screens, lowest id first
        Assert.AreEqual("", error);
        Assert.AreEqual(4, screens.Length);
        Assert.AreEqual(1, screens[0].Id);
        Assert.AreEqual(2, screens[1].Id);
        Assert.AreEqual(17, screens[2].Id);
        Assert.AreEqual(33, screens[3].Id);
        Assert.AreEqual("Screen 33", screens[3].Name);
    }
}
