// one row of the sales report: the seats sold and the money taken for one film (owner: kushal, card 509)
namespace CinemaBooking.Models
{
    public class FilmSales
    {
        public int FilmId { get; }
        public int SeatsSold { get; }
        public decimal MoneyTaken { get; }

        public FilmSales(int film_id, int seats_sold, decimal money_taken)
        {
            FilmId = film_id;
            SeatsSold = seats_sold;
            MoneyTaken = money_taken;
        }
    }
}
