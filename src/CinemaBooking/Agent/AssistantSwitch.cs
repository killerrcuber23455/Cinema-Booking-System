// the admin's switch for the chat assistant on the website (card 510) (owner: divyesh)
// an admin can turn the assistant off, for example when the key runs out, and the rest of the site keeps working
// it starts on, and goes back on when the website restarts
using CinemaBooking.Models;

namespace CinemaBooking.Agent
{
    public class AssistantSwitch
    {
        public const string ADMIN_ONLY_MESSAGE = "only an admin can turn the assistant on or off";
        public const string PLACEHOLDER_KEY = "FAKE-API-KEY-REPLACE-ME";

        private readonly object _lock = new object();
        private bool _is_on = true;

        public bool IsOn
        {
            get
            {
                lock (_lock)
                {
                    return _is_on;
                }
            }
        }

        // only an admin may change it
        public bool Set(Role role, bool turn_on, out string error_message)
        {
            if (role != Role.Admin)
            {
                error_message = ADMIN_ONLY_MESSAGE;
                return false;
            }

            lock (_lock)
            {
                _is_on = turn_on;
            }
            error_message = "";
            return true;
        }

        // a key is set when there is one and it is not the placeholder from appsettings.example.json
        public static bool HasKey(string? api_key)
        {
            string key = (api_key ?? "").Trim();
            return key != "" && key != PLACEHOLDER_KEY;
        }
    }
}
