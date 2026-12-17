// adds the films TMDB sends to SQL first and then to the films in memory, and never changes the others (owner: kushal, card 485)
// card 456 (owner: divyesh): a film with no poster picture, like the seeded films, also gets one when TMDB has the same title and year
using CinemaBooking.Data;
using CinemaBooking.Models;
using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace CinemaBooking.Services
{
    public class TmdbRefreshResult
    {
        public bool Ok { get; }
        public string Message { get; }
        public int Added { get; }

        public TmdbRefreshResult(bool ok, string message, int added)
        {
            Ok = ok;
            Message = message;
            Added = added;
        }
    }

    public class TmdbRefreshService
    {
        public const int MAX_FILMS = 20;
        // at most this many searches for missing posters in one refresh, so one press never floods TMDB
        public const int MAX_POSTER_SEARCHES = 40;
        private const int MAX_PICTURE_BYTES = 5 * 1024 * 1024;
        private const string REFUSED_TEXT = "only an admin can refresh the films from TMDB";

        private readonly Func<int, CancellationToken, Task<TmdbResult>> _read_films;
        private readonly Func<string, CancellationToken, Task<byte[]?>> _download_poster;
        private readonly Func<string, int, CancellationToken, Task<TmdbPosterHit?>>? _find_poster;
        private readonly IDatabase _database;
        private readonly FilmService _film_service;
        private readonly string _posters_folder;

        // the reading from TMDB and the poster download are given as functions, so the tests use fakes
        // find_poster is optional (card 456): with none, films without a poster picture are left as they are
        public TmdbRefreshService(Func<int, CancellationToken, Task<TmdbResult>> read_films,
            Func<string, CancellationToken, Task<byte[]?>> download_poster, IDatabase database, FilmService film_service, string posters_folder,
            Func<string, int, CancellationToken, Task<TmdbPosterHit?>>? find_poster = null)
        {
            _read_films = read_films;
            _download_poster = download_poster;
            _find_poster = find_poster;
            _database = database;
            _film_service = film_service;
            _posters_folder = posters_folder;
        }

        // only the admin may refresh. any failure leaves every film as it was, and a film that is
        // saved to SQL is added to memory straight after, so the two always agree
        public async Task<TmdbRefreshResult> RefreshAsync(Role role, CancellationToken cancel)
        {
            if (role != Role.Admin)
            {
                return new TmdbRefreshResult(false, REFUSED_TEXT, 0);
            }

            int added = 0;
            int already_there = 0;
            int posters_found = 0;
            try
            {
                cancel.ThrowIfCancellationRequested();
                TmdbResult answer = await _read_films(MAX_FILMS, cancel);
                if (!answer.Ok)
                {
                    return new TmdbRefreshResult(false, answer.Message, 0);
                }

                int next_id = NextFreeId();
                for (int index = 0; index < answer.Movies.Length; index++)
                {
                    cancel.ThrowIfCancellationRequested();
                    TmdbMovie movie = answer.Movies[index];
                    if (IsAlreadyThere(movie))
                    {
                        already_there++;
                        continue;
                    }

                    string poster_file = await SavePosterAsync(movie, cancel);
                    Film film = new Film(next_id, movie.Title, movie.Genre, movie.Year, movie.DurationMinutes,
                        movie.AgeRating, movie.Description, poster_file);
                    film.TrailerUrl = movie.TrailerUrl;
                    film.TmdbId = movie.TmdbId;

                    // SQL first, and the film goes into memory only when SQL has it
                    if (!film.IsValid(out string errors) || !_database.SaveFilm(film))
                    {
                        continue;
                    }
                    // the caller was already checked above, so the film service gets the admin right for the add
                    if (_film_service.AddFilm(film, Role.Admin, out string message))
                    {
                        next_id++;
                        added++;
                    }
                }

                if (_find_poster != null)
                {
                    posters_found = await AddMissingPostersAsync(_find_poster, cancel);
                }
            }
            catch (OperationCanceledException)
            {
                return new TmdbRefreshResult(false, "the refresh was cancelled, " + added + " films were added before it stopped", added);
            }

            string posters_text = posters_found > 0 ? ", " + posters_found + " posters found" : "";
            return new TmdbRefreshResult(true, "added " + added + " films, " + already_there + " already there" + posters_text, added);
        }

        // one more than the biggest film id
        private int NextFreeId()
        {
            int next_id = 1;
            Film[] films = _film_service.SortFilms("title");
            for (int index = 0; index < films.Length; index++)
            {
                if (films[index].Id >= next_id)
                {
                    next_id = films[index].Id + 1;
                }
            }
            return next_id;
        }

        // a film with the same tmdb id is the same film. a film without a tmdb id (the seeded ones) is the same film
        // when the title (any case) and the year are the same
        private bool IsAlreadyThere(TmdbMovie movie)
        {
            Film[] films = _film_service.SortFilms("title");
            for (int index = 0; index < films.Length; index++)
            {
                if (films[index].TmdbId == movie.TmdbId)
                {
                    return true;
                }

                if (films[index].TmdbId == null && films[index].Year == movie.Year
                    && string.Equals(films[index].Title, movie.Title, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        // card 456: every film whose poster picture is missing is searched on TMDB by its title and year
        // SQL first, and the film in memory gets the new poster file only when SQL has it
        private async Task<int> AddMissingPostersAsync(Func<string, int, CancellationToken, Task<TmdbPosterHit?>> find_poster, CancellationToken cancel)
        {
            int found = 0;
            int searches = 0;
            Film[] films = _film_service.SortFilms("title");
            for (int index = 0; index < films.Length; index++)
            {
                cancel.ThrowIfCancellationRequested();
                Film film = films[index];
                if (HasPosterPicture(film))
                {
                    continue;
                }
                if (searches == MAX_POSTER_SEARCHES)
                {
                    break;
                }

                searches++;
                TmdbPosterHit? hit = await find_poster(film.Title, film.Year, cancel);
                if (hit == null)
                {
                    continue;
                }

                string poster_file = await SavePictureAsync(hit.TmdbId, hit.PosterPath, cancel);
                if (poster_file == "")
                {
                    continue;
                }

                // the film keeps its own tmdb id (none for a seeded film), only the poster file changes
                Film changed = new Film(film.Id, film.Title, film.Genre, film.Year, film.DurationMinutes,
                    film.AgeRating, film.Description, poster_file);
                changed.TrailerUrl = film.TrailerUrl;
                changed.TmdbId = film.TmdbId;
                if (_database.UpdateFilm(changed))
                {
                    film.PosterFile = poster_file;
                    found++;
                }
            }
            return found;
        }

        // true when the poster file is a plain file name and the picture is in the posters folder
        private bool HasPosterPicture(Film film)
        {
            string file_name = film.PosterFile ?? "";
            if (file_name == "" || Path.GetFileName(file_name) != file_name)
            {
                return false;
            }
            return File.Exists(Path.Combine(_posters_folder, file_name));
        }

        // downloads the poster into the posters folder and gives the file name, empty when there is none
        private Task<string> SavePosterAsync(TmdbMovie movie, CancellationToken cancel)
        {
            return SavePictureAsync(movie.TmdbId, movie.PosterPath, cancel);
        }

        private async Task<string> SavePictureAsync(int tmdb_id, string poster_path, CancellationToken cancel)
        {
            if (poster_path == "")
            {
                return "";
            }

            byte[]? picture = await _download_poster(TmdbMapper.PosterUrl(poster_path), cancel);
            if (picture == null || picture.Length == 0 || picture.Length > MAX_PICTURE_BYTES)
            {
                return "";
            }

            string extension = poster_path.EndsWith(".png", StringComparison.OrdinalIgnoreCase) ? ".png" : ".jpg";
            string file_name = "tmdb-" + tmdb_id + extension;
            try
            {
                Directory.CreateDirectory(_posters_folder);
                File.WriteAllBytes(Path.Combine(_posters_folder, file_name), picture);
                return file_name;
            }
            catch (IOException)
            {
                return "";
            }
            catch (UnauthorizedAccessException)
            {
                return "";
            }
        }
    }
}