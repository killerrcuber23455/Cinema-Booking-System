// finds the name of a screen from its id for the showings list (owner: divyesh)
// only an admin may list the screens, so for anyone else every name is unknown and the list shows "screen 2"
using System;
using CinemaBooking.Models;
using CinemaBooking.Services;

namespace CinemaBooking.UI
{
    public static class ScreenNames
    {
        // returns a function from a screen id to its name, or null when the name is not known
        public static Func<int, string?> For(Role role, ScreenService screen_service)
        {
            if (role != Role.Admin)
            {
                return screen_id => null;
            }

            CinemaScreen[] screens = screen_service.ListScreens(role, out string load_error);
            int highest_id = 0;

            foreach (CinemaScreen screen in screens)
            {
                highest_id = Math.Max(highest_id, screen.Id);
            }

            string?[] names = new string?[highest_id + 1];

            foreach (CinemaScreen screen in screens)
            {
                names[screen.Id] = screen.Name;
            }

            return screen_id => screen_id >= 0 && screen_id < names.Length ? names[screen_id] : null;
        }
    }
}
