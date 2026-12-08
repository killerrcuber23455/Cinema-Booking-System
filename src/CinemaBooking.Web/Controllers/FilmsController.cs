// the film list for the website, all the rules stay in FilmService and SortHelper (owner: divyesh)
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
    }
}
