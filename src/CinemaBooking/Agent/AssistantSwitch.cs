// the admin's switch for the chat assistant on the website (card 510) (owner: divyesh)
using CinemaBooking.Models;

namespace CinemaBooking.Agent
{
    public class AssistantSwitch
    {
        public const string ADMIN_ONLY_MESSAGE = "only an admin can turn the assistant on or off";

        public bool IsOn => false;

        public bool Set(Role role, bool turn_on, out string error_message)
        {
            error_message = "";
            return false;
        }

        public static bool HasKey(string? api_key)
        {
            return false;
        }
    }
}
