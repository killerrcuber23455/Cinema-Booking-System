// the boxes of the "change a role" part of the Settings page, checked before the role is changed (owner: divyesh)
// card 506: stub, the real checks come in the green commit
using CinemaBooking.Models;

namespace CinemaBooking.UI
{
    public class ChangeRoleInput
    {
        // the place of each box in the list that CheckBoxes gives back, in page order
        public const int BOX_EMAIL = 0;
        public const int BOX_ROLE = 1;
        public const int BOX_COUNT = 2;

        public string Email { get; } = "";
        public Role NewRole { get; }

        public static string[] CheckBoxes(string email, Role? role)
        {
            return new string[BOX_COUNT] { "", "" };
        }

        public static bool TryCreate(string email, Role? role, out ChangeRoleInput? input, out string error_message)
        {
            input = null;
            error_message = "";
            return false;
        }
    }
}
