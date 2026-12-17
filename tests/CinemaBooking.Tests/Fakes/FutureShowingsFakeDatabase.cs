// a fake database that loads only the showings after the time it is given, like the real one, and remembers that time (owner: shankar)

using CinemaBooking.Data;
using CinemaBooking.DataStructures;
using CinemaBooking.Models;

namespace CinemaBooking.Tests.Fakes;

public class FutureShowingsFakeDatabase : FakeDatabase, IDatabase
{
    //the from_time of the last call, so a test can see which clock value the store used
    public DateTime LastFromTime { get; private set; }

    public int LoadFutureShowings(ShowingTable showing_table, DateTime from_time)
    {
        LastFromTime = from_time;

        //the base fake loads all its showings into a table of its own, then only the later ones are copied
        ShowingTable all_showings = new ShowingTable();
        LoadShowings(all_showings);
        Showing[] listed = all_showings.ListAll();
        int added = 0;

        for (int index = 0; index < listed.Length; index++)
        {
            if (listed[index].StartsAt > from_time && showing_table.AddShowing(listed[index]))
            {
                added++;
            }
        }
        return added;
    }

    // like the real database, one showing by id, null if there is none
    public Showing? FindShowingForDisplay(int showing_id)
    {
        ShowingTable all_showings = new ShowingTable();
        LoadShowings(all_showings);
        return all_showings.FindShowing(showing_id);
    }
}
