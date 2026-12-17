// what the agent gives back to the window (owner: shankar)
namespace CinemaBooking.Agent
{
    public class AgentResult
    {
        public string Text { get; }

        // only set when there is a booking for the user to confirm
        public BookingProposal? Proposal { get; }

        // only set in admin mode, when there is a new showing or a new price for the admin to confirm (card 510)
        public ShowingProposal? ShowingProposal { get; }
        public PriceProposal? PriceProposal { get; }

        // only set when the agent opens a page for the person (card 523)
        public PageLink? Page { get; private set; }

        public AgentResult(string text, BookingProposal? proposal)
        {
            Text = text;
            Proposal = proposal;
        }

        // a result that opens a page, made this way so AgentResult(text, null) still means no booking
        public static AgentResult ForPage(string text, PageLink page)
        {
            AgentResult result = new AgentResult(text, (BookingProposal?)null);
            result.Page = page;
            return result;
        }

        public AgentResult(string text, ShowingProposal? showing_proposal, PriceProposal? price_proposal)
        {
            Text = text;
            ShowingProposal = showing_proposal;
            PriceProposal = price_proposal;
        }
    }
}