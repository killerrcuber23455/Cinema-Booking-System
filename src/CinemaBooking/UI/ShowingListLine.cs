// builds the one line shown for each showing in the staff and admin showings list (owner: divyesh)
// it is kept out of the form so it can be tested without opening a window
using System;
using System.Globalization;
using CinemaBooking.Models;

namespace CinemaBooking.UI
{
    public static class ShowingListLine
    {
        // example: 3  -  Dune, Screen 2  -  2026-12-01 18:30  -  250.00
        // the film title and the screen name come from the caller. when one is not known the id is shown instead,
        // so a showing is never listed with an empty name
        public static string Describe(Showing showing, string? film_title, string? screen_name)
        {
            string film_text = string.IsNullOrWhiteSpace(film_title) ? "film " + showing.FilmId : film_title;
            string screen_text = string.IsNullOrWhiteSpace(screen_name) ? "screen " + showing.ScreenId : screen_name;

            return showing.Id
                + "  -  " + film_text + ", " + screen_text
                + "  -  " + showing.StartsAt.ToString(ShowingInput.START_FORMAT, CultureInfo.InvariantCulture)
                + "  -  " + showing.Price.ToString("0.00", CultureInfo.InvariantCulture);
        }
    }
}
