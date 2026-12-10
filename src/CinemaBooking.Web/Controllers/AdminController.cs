// the admin api for films and showings on the website (card 453) (owner: divyesh)
// every rule stays in C#: CatalogStore adds, edits, removes and loads films, ShowingStore adds and removes showings,
// and the services decide which role may do what. this controller only lets staff and admin in, then passes the request on
using System.Security.Claims;
using CinemaBooking.DataStructures;
using CinemaBooking.Models;
using CinemaBooking.Services;
using Microsoft.AspNetCore.Mvc;

namespace CinemaBooking.Web.Controllers
{
    [ApiController]
    [Route("api/admin")]
    public class AdminController : ControllerBase
    {
        private const string NO_FILE_MESSAGE = "choose a film file to upload";
        private const string NOT_CSV_MESSAGE = "the film file must be a .csv file";
        private const string CSV_EXTENSION = ".csv";

        private readonly CatalogStore _catalog_store;
        private readonly ShowingStore _showing_store;
        private readonly ShowingAdminService _showing_admin_service;
        private readonly FilmService _film_service;

        public AdminController(CatalogStore catalog_store, ShowingStore showing_store,
            ShowingAdminService showing_admin_service, FilmService film_service)
        {
            _catalog_store = catalog_store;
            _showing_store = showing_store;
            _showing_admin_service = showing_admin_service;
            _film_service = film_service;
        }

        // ---------- films ----------

        // POST api/admin/films   the new film's details. CatalogStore lets only an admin add a film
        [HttpPost("films")]
        public IActionResult AddFilm(FilmForm form)
        {
            IActionResult? refused = RefuseIfNotStaff(out Role role);
            if (refused != null)
            {
                return refused;
            }

            string error_message;
            if (!_catalog_store.AddFilm(form.ToFilm(), role, out error_message))
            {
                return BadRequest(new { message = error_message });
            }
            return Ok(new { id = form.Id });
        }

        // PUT api/admin/films/7   the film's new details. CatalogStore lets only an admin edit a film
        [HttpPut("films/{film_id:int}")]
        public IActionResult EditFilm(int film_id, FilmForm form)
        {
            IActionResult? refused = RefuseIfNotStaff(out Role role);
            if (refused != null)
            {
                return refused;
            }

            // the id comes from the address, so the page cannot edit one film while naming another
            form.Id = film_id;
            string error_message;
            if (!_catalog_store.EditFilm(form.ToFilm(), role, out error_message))
            {
                return BadRequest(new { message = error_message });
            }
            return Ok(new { id = film_id });
        }

        // DELETE api/admin/films/7   CatalogStore lets only an admin remove a film
        [HttpDelete("films/{film_id:int}")]
        public IActionResult RemoveFilm(int film_id)
        {
            IActionResult? refused = RefuseIfNotStaff(out Role role);
            if (refused != null)
            {
                return refused;
            }

            string error_message;
            if (!_catalog_store.RemoveFilm(film_id, role, out error_message))
            {
                return BadRequest(new { message = error_message });
            }
            return Ok(new { id = film_id });
        }

        // POST api/admin/films/upload   a .csv film file as form data, named "file".
        // the file is written to a temporary file so CatalogStore can read it the same way as any film file
        [HttpPost("films/upload")]
        public async Task<IActionResult> UploadFilmFile(IFormFile? file)
        {
            IActionResult? refused = RefuseIfNotStaff(out Role role);
            if (refused != null)
            {
                return refused;
            }

            if (file == null || file.Length == 0)
            {
                return BadRequest(new { message = NO_FILE_MESSAGE });
            }
            if (!file.FileName.EndsWith(CSV_EXTENSION, StringComparison.OrdinalIgnoreCase))
            {
                return BadRequest(new { message = NOT_CSV_MESSAGE });
            }

            string temp_path = Path.Combine(Path.GetTempPath(), "films_" + Guid.NewGuid().ToString("N") + CSV_EXTENSION);
            try
            {
                using (FileStream stream = new FileStream(temp_path, FileMode.CreateNew))
                {
                    await file.CopyToAsync(stream);
                }

                string message;
                if (!_catalog_store.LoadFilmFile(temp_path, role, out message))
                {
                    return BadRequest(new { message });
                }
                return Ok(new { message });
            }
            finally
            {
                // the uploaded copy is never kept on the server
                if (System.IO.File.Exists(temp_path))
                {
                    System.IO.File.Delete(temp_path);
                }
            }
        }

        // ---------- showings ----------

        // GET api/admin/showings   every showing in time order, with its film title
        [HttpGet("showings")]
        public ActionResult<ShowingRow[]> ListShowings()
        {
            IActionResult? refused = RefuseIfNotStaff(out _);
            if (refused != null)
            {
                return (ActionResult)refused;
            }

            Showing[] showings = _showing_admin_service.ListShowings();
            ShowingRow[] rows = new ShowingRow[showings.Length];
            for (int index = 0; index < showings.Length; index++)
            {
                Showing showing = showings[index];
                Film? film = _film_service.FindById(showing.FilmId);
                rows[index] = new ShowingRow
                {
                    Id = showing.Id,
                    FilmId = showing.FilmId,
                    FilmTitle = film == null ? "" : film.Title,
                    ScreenId = showing.ScreenId,
                    StartsAt = showing.StartsAt,
                    Price = showing.Price,
                    SeatsTaken = CountTakenSeats(showing.SeatGrid)
                };
            }
            return rows;
        }

        // POST api/admin/showings   film, screen, start and price. the id is the next one after the highest in use
        [HttpPost("showings")]
        public IActionResult AddShowing(ShowingForm form)
        {
            IActionResult? refused = RefuseIfNotStaff(out Role role);
            if (refused != null)
            {
                return refused;
            }

            int new_id = NextShowingId();
            string error_message;
            if (!_showing_store.AddShowing(new_id, form.FilmId, form.ScreenId, form.StartsAt, form.Price, role, out error_message))
            {
                return BadRequest(new { message = error_message });
            }
            return Ok(new { id = new_id });
        }

        // DELETE api/admin/showings/10   ShowingStore refuses a showing that has booked seats
        [HttpDelete("showings/{showing_id:int}")]
        public IActionResult RemoveShowing(int showing_id)
        {
            IActionResult? refused = RefuseIfNotStaff(out Role role);
            if (refused != null)
            {
                return refused;
            }

            string error_message;
            if (!_showing_store.RemoveShowing(showing_id, role, out error_message))
            {
                return BadRequest(new { message = error_message });
            }
            return Ok(new { id = showing_id });
        }

        // ---------- who is asking ----------

        // 401 for a visitor, 403 for a member, null for staff and admin (role is then theirs).
        // this only keeps members out of the admin pages: what staff and admin may each do is decided by the services
        private IActionResult? RefuseIfNotStaff(out Role role)
        {
            role = Role.Guest;
            if (User.Identity == null || !User.Identity.IsAuthenticated)
            {
                return Unauthorized(new { message = "sign in as staff or admin" });
            }
            if (!Enum.TryParse(User.FindFirstValue(ClaimTypes.Role), out role) || (role != Role.Staff && role != Role.Admin))
            {
                return StatusCode(StatusCodes.Status403Forbidden, new { message = "only staff and admin can use this page" });
            }
            return null;
        }

        // how many seats of a showing are booked, so the page can say why a showing cannot be removed
        private static int CountTakenSeats(SeatGrid grid)
        {
            int taken = 0;
            for (int row = 0; row < grid.Rows; row++)
            {
                char row_letter = (char)('A' + row);
                for (int seat_number = 1; seat_number <= grid.SeatsPerRow; seat_number++)
                {
                    if (!grid.IsSeatFree(row_letter.ToString() + seat_number))
                    {
                        taken++;
                    }
                }
            }
            return taken;
        }

        private int NextShowingId()
        {
            Showing[] showings = _showing_admin_service.ListShowings();
            int next_id = 1;
            for (int index = 0; index < showings.Length; index++)
            {
                if (showings[index].Id >= next_id)
                {
                    next_id = showings[index].Id + 1;
                }
            }
            return next_id;
        }

        // ---------- what goes in and out ----------

        public class FilmForm
        {
            public int Id { get; set; }
            public string? Title { get; set; }
            public string? Genre { get; set; }
            public int Year { get; set; }
            public int DurationMinutes { get; set; }
            public int AgeRating { get; set; }
            public string? Description { get; set; }
            public string? PosterFile { get; set; }
            public string? TrailerUrl { get; set; }

            // the services check every value, so the form is passed on as it came
            public Film ToFilm()
            {
                Film film = new Film(Id, (Title ?? "").Trim(), (Genre ?? "").Trim(), Year, DurationMinutes, AgeRating,
                    (Description ?? "").Trim(), (PosterFile ?? "").Trim());
                film.TrailerUrl = (TrailerUrl ?? "").Trim();
                return film;
            }
        }

        public class ShowingForm
        {
            public int FilmId { get; set; }
            public int ScreenId { get; set; }
            public DateTime StartsAt { get; set; }
            public decimal Price { get; set; }
        }

        public class ShowingRow
        {
            public int Id { get; set; }
            public int FilmId { get; set; }
            public string FilmTitle { get; set; } = "";
            public int ScreenId { get; set; }
            public DateTime StartsAt { get; set; }
            public decimal Price { get; set; }
            public int SeatsTaken { get; set; }
        }
    }
}
