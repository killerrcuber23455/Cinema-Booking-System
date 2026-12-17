// the film list for the website, all the rules stay in FilmService and SortHelper (owner: divyesh)
// the viewer list adds, for each film, whether this visitor is old enough to book it.
// the age check is in Viewer.cs next to this file, shared with the seat map, until card 507 is on dev
using CinemaBooking.Algorithms;
using CinemaBooking.DataStructures;
using CinemaBooking.Models;
using CinemaBooking.Services;
using Microsoft.AspNetCore.Mvc;

namespace CinemaBooking.Web.Controllers
{
    [ApiController]
    [Route("api/films")]
    public class FilmsController : ControllerBase
    {
        // youtube's privacy address: the trailer plays with sound but no tracking cookie is set before it plays
        private const string EMBED_START = "https://www.youtube-nocookie.com/embed/";

        // a youtube video id is 11 letters, digits, - or _
        private const int VIDEO_ID_LENGTH = 11;

        private readonly FilmService _film_service;
        private readonly ShowingService _showing_service;

        public FilmsController(FilmService film_service, ShowingService showing_service)
        {
            _film_service = film_service;
            _showing_service = showing_service;
        }

        // GET api/films?title=...&genre=...&sort=title|year|rating
        // every part is optional: no title and no genre gives all the films, no sort gives title order
        [HttpGet]
        public Film[] GetFilms(string? title, string? genre, string? sort)
        {
            Film[] found = _film_service.Search(title ?? "", genre ?? "");

            return SortHelper.MergeSort(found, sort ?? "title");
        }

        // GET api/films/viewer?title=...&genre=...&sort=...&birth=yyyy-MM-dd
        // the same list, and for each film whether this visitor may book it.
        // birth is only used for a guest: a signed in member's age comes from the account, never from the address
        [HttpGet("viewer")]
        public ViewerList GetViewerList(string? title, string? genre, string? sort, string? birth)
        {
            Film[] films = GetFilms(title, genre, sort);

            Viewer viewer = Viewer.From(User, birth);

            ViewerFilm[] list = new ViewerFilm[films.Length];
            for (int index = 0; index < films.Length; index++)
            {
                Film film = films[index];
                bool can_book = viewer.CanBook(film.AgeRating);

                list[index] = new ViewerFilm
                {
                    Id = film.Id,
                    Title = film.Title,
                    Genre = film.Genre,
                    Year = film.Year,
                    DurationMinutes = film.DurationMinutes,
                    AgeRating = film.AgeRating,
                    Description = film.Description,
                    PosterFile = film.PosterFile,
                    CanBook = can_book,
                    LockMessage = can_book ? "" : Viewer.LockMessageFor(film.AgeRating)
                };
            }

            return new ViewerList
            {
                Viewer = viewer.Kind,
                Age = viewer.Age,
                NeedsBirthDate = viewer.NeedsBirthDate,
                Films = list
            };
        }

        // GET api/films/5/viewer?birth=yyyy-MM-dd
        // one film for the film page: its details, its trailer as an embed address, and the showings still to come.
        // a film this visitor may not book comes back with its lock message and no showings, so typing the address does not help
        [HttpGet("{film_id:int}/viewer")]
        public ActionResult<FilmPage> GetFilmPage(int film_id, string? birth)
        {
            Film? film = _film_service.FindById(film_id);
            if (film == null)
            {
                return NotFound();
            }

            Viewer viewer = Viewer.From(User, birth);
            bool can_book = viewer.CanBook(film.AgeRating);

            FilmPage page = new FilmPage
            {
                Viewer = viewer.Kind,
                Age = viewer.Age,
                NeedsBirthDate = viewer.NeedsBirthDate,
                Film = new ViewerFilm
                {
                    Id = film.Id,
                    Title = film.Title,
                    Genre = film.Genre,
                    Year = film.Year,
                    DurationMinutes = film.DurationMinutes,
                    AgeRating = film.AgeRating,
                    Description = film.Description,
                    PosterFile = film.PosterFile,
                    TrailerEmbed = EmbedAddressFor(film.TrailerUrl),
                    CanBook = can_book,
                    LockMessage = can_book ? "" : Viewer.LockMessageFor(film.AgeRating)
                }
            };

            if (can_book)
            {
                page.Showings = ShowingsToCome(film_id);
            }

            return page;
        }

        // the showings of a film that have not started yet, earliest first (ShowingService already sorts them)
        private ShowingRow[] ShowingsToCome(int film_id)
        {
            Showing[] all = _showing_service.GetShowingsForFilm(film_id);
            DateTime now = DateTime.Now;

            int count = 0;
            for (int index = 0; index < all.Length; index++)
            {
                if (all[index].StartsAt > now)
                {
                    count++;
                }
            }

            ShowingRow[] rows = new ShowingRow[count];
            int next = 0;
            for (int index = 0; index < all.Length; index++)
            {
                Showing showing = all[index];
                if (showing.StartsAt <= now)
                {
                    continue;
                }

                SeatGrid grid = showing.SeatGrid;
                rows[next] = new ShowingRow
                {
                    Id = showing.Id,
                    ScreenId = showing.ScreenId,
                    StartsAt = showing.StartsAt,
                    Price = showing.Price,
                    SeatsLeft = grid.Rows * grid.SeatsPerRow - grid.ListTakenSeats().Length
                };
                next++;
            }
            return rows;
        }

        // turns a trailer link into the address the page plays in its frame, or "" if there is no good link.
        // the link is first checked with the same rule the admin form uses (Film.IsValidTrailerUrl)
        public static string EmbedAddressFor(string? trailer_url)
        {
            string error_message;
            if (string.IsNullOrWhiteSpace(trailer_url) || !Film.IsValidTrailerUrl(trailer_url, out error_message))
            {
                return "";
            }

            Uri address = new Uri(trailer_url.Trim());
            string video_id = "";

            if (address.Host == "youtu.be")
            {
                video_id = address.AbsolutePath.Trim('/');
            }
            else if (address.AbsolutePath.StartsWith("/embed/") || address.AbsolutePath.StartsWith("/shorts/"))
            {
                string[] parts = address.AbsolutePath.Split('/', StringSplitOptions.RemoveEmptyEntries);
                video_id = parts.Length > 1 ? parts[1] : "";
            }
            else
            {
                // www.youtube.com/watch?v=ID, the id is the v part of the query
                string query = address.Query.TrimStart('?');
                foreach (string pair in query.Split('&'))
                {
                    if (pair.StartsWith("v="))
                    {
                        video_id = pair.Substring(2);
                    }
                }
            }

            if (!IsVideoId(video_id))
            {
                return "";
            }
            return EMBED_START + video_id;
        }

        // only letters, digits, - and _, exactly 11 long, so nothing else can be slipped into the frame address
        private static bool IsVideoId(string video_id)
        {
            if (video_id.Length != VIDEO_ID_LENGTH)
            {
                return false;
            }
            foreach (char letter in video_id)
            {
                if (!char.IsAsciiLetterOrDigit(letter) && letter != '-' && letter != '_')
                {
                    return false;
                }
            }
            return true;
        }

        // what GET api/films/viewer sends back
        public class ViewerList
        {
            public string Viewer { get; set; } = "";
            public int? Age { get; set; }
            public bool NeedsBirthDate { get; set; }
            public ViewerFilm[] Films { get; set; } = new ViewerFilm[0];
        }

        // one film with whether this visitor may book it
        public class ViewerFilm
        {
            public int Id { get; set; }
            public string Title { get; set; } = "";
            public string Genre { get; set; } = "";
            public int Year { get; set; }
            public int DurationMinutes { get; set; }
            public int AgeRating { get; set; }
            public string Description { get; set; } = "";
            public string PosterFile { get; set; } = "";
            public string TrailerEmbed { get; set; } = "";
            public bool CanBook { get; set; }
            public string LockMessage { get; set; } = "";
        }
    
        // what GET api/films/5/viewer sends back
        public class FilmPage
        {
            public string Viewer { get; set; } = "";
            public int? Age { get; set; }
            public bool NeedsBirthDate { get; set; }
            public ViewerFilm Film { get; set; } = new ViewerFilm();
            public ShowingRow[] Showings { get; set; } = new ShowingRow[0];
        }

        // one showing still to come
        public class ShowingRow
        {
            public int Id { get; set; }
            public int ScreenId { get; set; }
            public DateTime StartsAt { get; set; }
            public decimal Price { get; set; }
            public int SeatsLeft { get; set; }
        }
    }
}
