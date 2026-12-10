// what the agent gives back to the window (owner: shankar)
namespace CinemaBooking.Agent
{
    public class AgentResult
    {
        public string Text { get; }

        // only set when there is a booking for the user to confirm
        public BookingProposal? Proposal { get; }

        public AgentResult(string text, BookingProposal? proposal)
        {
            Text = text;
            Proposal = proposal;
        }
    }
}