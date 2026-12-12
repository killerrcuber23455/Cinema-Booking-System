// a price change the agent suggests for one showing, nothing is changed until the admin confirms it (owner: kushal, card 520)
namespace CinemaBooking.Agent
{
    public class PriceProposal
    {
        public int ShowingId { get; }
        public decimal OldPrice { get; }
        public decimal NewPrice { get; }

        public PriceProposal(int showing_id, decimal old_price, decimal new_price)
        {
            ShowingId = showing_id;
            OldPrice = old_price;
            NewPrice = new_price;
        }
    }
}