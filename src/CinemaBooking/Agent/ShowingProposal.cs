// a showing the agent proposes to the admin, nothing is saved until the admin confirms it (owner: kushal, card 509)
using System;

namespace CinemaBooking.Agent
{
    public class ShowingProposal
    {
        public int FilmId { get; }
        public int ScreenId { get; }
        public DateTime StartsAt { get; }
        public decimal Price { get; }

        public ShowingProposal(int film_id, int screen_id, DateTime starts_at, decimal price)
        {
            FilmId = film_id;
            ScreenId = screen_id;
            StartsAt = starts_at;
            Price = price;
        }
    }
}
