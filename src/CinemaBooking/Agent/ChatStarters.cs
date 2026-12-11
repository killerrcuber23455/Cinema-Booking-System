// the starter questions and quick replies of the chat panel (card 522) (owner: divyesh)
// each page and role gets its own starters, so a person can ask something with one click
// a guest or member never sees the staff or admin ones, the arms check the role again anyway
using CinemaBooking.Models;

namespace CinemaBooking.Agent
{
    public static class ChatStarters
    {
        public const string BOOK_THESE_SEATS = "Book these seats";
        public const string OTHER_SEATS = "Pick other seats";
        public const string ANOTHER_TIME = "Another time";
        public const string ANOTHER_SHOWING = "Find another showing";

        // three questions that fit the page and the role. page is the page name, like "film" or "bookings"
        public static string[] For(string? page, Role role)
        {
            if (role == Role.Admin)
            {
                return new string[] { "What does today look like?", "Which showings are quiet this week?", "What's on tonight?" };
            }

            if (role == Role.Staff)
            {
                return new string[] { "What's on tonight?", "Which showings still have seats?", "Find booking CB-" };
            }

            switch ((page ?? "").Trim().ToLowerInvariant())
            {
                case "film":
                    return new string[] { "Best seats for 2 tonight?", "When is it on this week?", "Any film like this one?" };
                case "seats":
                    return new string[] { "Pick 2 seats together for me", "Is there a quieter showing?", "How much for 3 seats?" };
                case "bookings":
                    return role == Role.Customer
                        ? new string[] { "What did I book?", "How far am I from the next tier?", "What's on tonight?" }
                        : new string[] { "Find my booking", "What's on tonight?", "Plan a double feature" };
                case "account":
                    return role == Role.Customer
                        ? new string[] { "How far am I from the next tier?", "What did I book?", "What's on tonight?" }
                        : new string[] { "What's on tonight?", "Plan a double feature", "Find my booking" };
                default:
                    return new string[] { "What's on tonight?", "Plan a double feature for Saturday", "Suggest a comedy" };
            }
        }

        // two or three buttons for the obvious next step under an answer
        public static string[] RepliesAfter(AgentResult result, Role role)
        {
            if (result.Proposal != null)
            {
                return new string[] { OTHER_SEATS, ANOTHER_TIME };
            }

            string text = (result.Text ?? "").ToLowerInvariant();
            if (text.Contains("no seats together") || text.Contains("sold out") || text.Contains("no showing found"))
            {
                return new string[] { ANOTHER_SHOWING, "Show other films" };
            }

            if (role == Role.Admin)
            {
                return new string[] { "What does today look like?", "Which showings are quiet this week?" };
            }

            if (role == Role.Staff)
            {
                return new string[] { "What's on tonight?", "Which showings still have seats?" };
            }

            return new string[] { "Suggest seats for 2", "What's on tonight?" };
        }
    }
}
