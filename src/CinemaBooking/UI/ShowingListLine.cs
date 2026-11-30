// builds the one line shown for each showing in the staff and admin showings list (owner: divyesh)
// it is kept out of the form so it can be tested without opening a window
using System;
using System.Globalization;
using CinemaBooking.Models;

namespace CinemaBooking.UI
{
    public static class ShowingListLine
    {
        // stub for the red step, the real line comes in the green step
        public static string Describe(Showing showing, string? film_title, string? screen_name)
        {
            return "";
        }
    }
}
