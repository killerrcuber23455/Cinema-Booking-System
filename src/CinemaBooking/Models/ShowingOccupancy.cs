// one row of the occupancy report: a showing and how many of its seats are sold (owner: kushal, card 509)
using System;

namespace CinemaBooking.Models
{
    public class ShowingOccupancy
    {
        public int ShowingId { get; }
        public int FilmId { get; }
        public int ScreenId { get; }
        public DateTime StartsAt { get; }
        public int SeatsSold { get; }
        public int SeatsTotal { get; }

        public ShowingOccupancy(int showing_id, int film_id, int screen_id, DateTime starts_at, int seats_sold, int seats_total)
        {
            ShowingId = showing_id;
            FilmId = film_id;
            ScreenId = screen_id;
            StartsAt = starts_at;
            SeatsSold = seats_sold;
            SeatsTotal = seats_total;
        }
    }
}
