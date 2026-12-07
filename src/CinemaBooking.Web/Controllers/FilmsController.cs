// the film list for the website, all the rules stay in FilmService and SortHelper (owner: divyesh)
// the viewer list adds, for each film, whether this visitor is old enough to book it.
// the age check sits here in my controller until card 507 (the age rule in the services) is on dev
using System.Globalization;
using System.Security.Claims;
using CinemaBooking.Algorithms;
using CinemaBooking.Models;
using CinemaBooking.Services;
using Microsoft.AspNetCore.Mvc;

namespace CinemaBooking.Web.Controllers
{
    [ApiController]
    [Route("api/films")]
    public class FilmsController : ControllerBase
    {
        private const string BIRTH_FORMAT = "yyyy-MM-dd";

        // rating 0 is for all ages, so anyone can book it, even with no date of birth
        private const int ALL_AGES = 0;

        private readonly FilmService _film_service;

        public FilmsController(FilmService film_service)
        {
            _film_service = film_service;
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
            DateTime today = DateTime.Today;

            string viewer;
            int? age;
            bool sees_everything = false;

            if (User.Identity != null && User.Identity.IsAuthenticated)
            {
                string role = User.FindFirstValue(ClaimTypes.Role) ?? "";
                if (role == Role.Staff.ToString() || role == Role.Admin.ToString())
                {
                    // staff and admin book for people at the counter, the age is checked when they book
                    viewer = "staff";
                    sees_everything = true;
                }
                else
                {
                    viewer = "member";
                }

                // members have no date of birth until card 507 is merged, then it is read from the account here
                age = null;
            }
            else
            {
                viewer = "guest";
                age = AgeFromText(birth, today);
            }

            ViewerFilm[] list = new ViewerFilm[films.Length];
            for (int index = 0; index < films.Length; index++)
            {
                Film film = films[index];
                bool can_book = sees_everything || CanBook(film.AgeRating, age);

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
                    LockMessage = can_book ? "" : LockMessageFor(film.AgeRating)
                };
            }

            return new ViewerList
            {
                Viewer = viewer,
                Age = age,
                NeedsBirthDate = !sees_everything && age == null,
                Films = list
            };
        }

        // full years between the birth date and today: the birthday itself counts, the day before does not
        public static int AgeOn(DateTime birth, DateTime today)
        {
            int age = today.Year - birth.Year;
            if (today.Month < birth.Month || (today.Month == birth.Month && today.Day < birth.Day))
            {
                age = age - 1;
            }
            return age;
        }

        // the same words as the age rule of card 507
        public static string LockMessageFor(int age_rating)
        {
            return "this film is rated " + age_rating + ", you must be " + age_rating + " or older to book it";
        }

        // no age means only the films for all ages
        private static bool CanBook(int age_rating, int? age)
        {
            if (age_rating == ALL_AGES)
            {
                return true;
            }
            return age != null && age.Value >= age_rating;
        }

        // the age from the date in the address, or null if it is missing, not a date, or after today
        private static int? AgeFromText(string? birth, DateTime today)
        {
            DateTime birth_date;
            if (string.IsNullOrWhiteSpace(birth)
                || !DateTime.TryParseExact(birth, BIRTH_FORMAT, CultureInfo.InvariantCulture, DateTimeStyles.None, out birth_date)
                || birth_date > today)
            {
                return null;
            }
            return AgeOn(birth_date, today);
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
            public bool CanBook { get; set; }
            public string LockMessage { get; set; } = "";
        }
    }
}
