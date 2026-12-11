// the starter questions and quick replies of the chat panel (card 522) (owner: divyesh)
using CinemaBooking.Models;

namespace CinemaBooking.Agent
{
    public static class ChatStarters
    {
        public const string BOOK_THESE_SEATS = "Book these seats";
        public const string OTHER_SEATS = "Pick other seats";
        public const string ANOTHER_TIME = "Another time";
        public const string ANOTHER_SHOWING = "Find another showing";

        public static string[] For(string page, Role role)
        {
            return new string[0];
        }

        public static string[] RepliesAfter(AgentResult result, Role role)
        {
            return new string[0];
        }
    }
}
