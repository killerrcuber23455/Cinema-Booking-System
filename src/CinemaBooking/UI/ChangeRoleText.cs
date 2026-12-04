// the words of the "change a role" part that can be tested without a window (owner: divyesh)
using CinemaBooking.Models;

namespace CinemaBooking.UI
{
    public static class ChangeRoleText
    {
        // the line shown in green after the role was changed, for example "ann@cinema.com is now Staff"
        public static string SuccessMessage(string email, Role role)
        {
            return email + " is now " + role;
        }
    }
}
