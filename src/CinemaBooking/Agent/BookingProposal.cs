// a booking that is priced but not saved yet (owner: shankar)
using System;

namespace CinemaBooking.Agent
{
    public class BookingProposal
    {
        public int ShowingId { get; }
        public string FilmTitle { get; }
        public DateTime StartTime { get; }
        public string[] SeatCodes { get; }
        public decimal TotalPrice { get; }
        public decimal DiscountAmount { get; }
        public int PointsEarned { get; }
        public int PointsToUse { get; }

        public BookingProposal(int showing_id, string film_title, DateTime start_time, string[] seat_codes,
            decimal total_price, decimal discount_amount, int points_earned, int points_to_use)
        {
            ShowingId = showing_id;
            FilmTitle = film_title;
            StartTime = start_time;
            SeatCodes = seat_codes;
            TotalPrice = total_price;
            DiscountAmount = discount_amount;
            PointsEarned = points_earned;
            PointsToUse = points_to_use;
        }
    }
}