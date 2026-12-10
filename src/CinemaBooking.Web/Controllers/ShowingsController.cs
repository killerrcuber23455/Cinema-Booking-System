// the seat map for the website: one showing, the size of its screen and which seats are taken (owner: divyesh)
// who booked a seat is never sent, only the seat code. the age lock is the same as the films and film pages (Viewer.cs).
// the booking itself still goes through BookingService, this page only shows the seats
using CinemaBooking.DataStructures;
using CinemaBooking.Models;
using CinemaBooking.Services;
using Microsoft.AspNetCore.Mvc;

namespace CinemaBooking.Web.Controllers
{
    [ApiController]
    [Route("api/showings")]
    public class ShowingsController : ControllerBase
    {
        // the same words as BookingService, so the page and the booking say the same thing
        private const string STARTED_MESSAGE = "this showing has already started";

        private readonly ShowingTable _showing_table;
        private readonly FilmService _film_service;

        public ShowingsController(ShowingTable showing_table, FilmService film_service)
        {
            _showing_table = showing_table;
            _film_service = film_service;
        }

        // GET api/showings/10/seats?birth=yyyy-MM-dd
        // a showing that has started, or a film this visitor is too young for, comes back with its message and no seats
        [HttpGet("{showing_id:int}/seats")]
        public ActionResult<SeatMap> GetSeatMap(int showing_id, string? birth)
        {
            Showing? showing = _showing_table.FindShowing(showing_id);
            if (showing == null)
            {
                return NotFound();
            }

            Film? film = _film_service.FindById(showing.FilmId);
            if (film == null)
            {
                return NotFound();
            }

            SeatMap map = new SeatMap
            {
                ShowingId = showing.Id,
                FilmId = film.Id,
                FilmTitle = film.Title,
                AgeRating = film.AgeRating,
                ScreenId = showing.ScreenId,
                StartsAt = showing.StartsAt,
                Price = showing.Price
            };

            Viewer viewer = Viewer.From(User, birth);

            if (showing.StartsAt <= DateTime.Now)
            {
                map.LockMessage = STARTED_MESSAGE;
                return map;
            }
            if (!viewer.CanBook(film.AgeRating))
            {
                map.LockMessage = Viewer.LockMessageFor(film.AgeRating);
                map.NeedsBirthDate = viewer.NeedsBirthDate;
                map.Viewer = viewer.Kind;
                return map;
            }

            SeatGrid grid = showing.SeatGrid;
            map.CanBook = true;
            map.Viewer = viewer.Kind;
            map.Rows = grid.Rows;
            map.SeatsPerRow = grid.SeatsPerRow;
            map.Taken = grid.ListTakenSeats();
            return map;
        }

        // what GET api/showings/10/seats sends back. rows is 0 when the visitor may not book
        public class SeatMap
        {
            public int ShowingId { get; set; }
            public int FilmId { get; set; }
            public string FilmTitle { get; set; } = "";
            public int AgeRating { get; set; }
            public int ScreenId { get; set; }
            public DateTime StartsAt { get; set; }
            public decimal Price { get; set; }
            public bool CanBook { get; set; }
            public string LockMessage { get; set; } = "";
            public bool NeedsBirthDate { get; set; }
            public string Viewer { get; set; } = "guest";
            public int Rows { get; set; }
            public int SeatsPerRow { get; set; }
            public string[] Taken { get; set; } = new string[0];
        }
    }
}
