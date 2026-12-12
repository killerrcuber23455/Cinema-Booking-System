// loads films and showings from the database at startup and saves added, edited, removed and file-loaded films to it (owner: divyesh)
using CinemaBooking.Data;
using CinemaBooking.DataStructures;
using CinemaBooking.Models;

namespace CinemaBooking.Services
{
    public class CatalogStore
    {
        public const string DATABASE_DOWN_TEXT = "Could not reach the database. Only the films already in the program are shown.";
        public const string SAVE_FAILED_TEXT = "The film could not be saved to the database, so it was not added.";
        public const string UPDATE_FAILED_TEXT = "The changes could not be saved to the database, so the film was not changed.";
        public const string DELETE_FAILED_TEXT = "The film could not be removed from the database (a showing may still use it), so it was not removed.";

        public const string LOAD_NOT_ALLOWED_TEXT = "Only an admin can load a film file.";
        public const string FILE_SAVE_FAILED_TEXT = "The films in the file could not be saved to the database (an id may already be used there, or the database is older than the code, then run the scripts in the database folder), so none were loaded.";

        private readonly IDatabase _database;
        private readonly HashTable<int, Film> _films;
        private readonly ShowingTable _showings;
        private readonly FilmService _film_service;

        // the clock, the same Func<DateTime> pattern as BookingService, so a test can give a fixed time
        private readonly Func<DateTime> _now;

        public CatalogStore(IDatabase database, HashTable<int, Film> films, ShowingTable showings, FilmService film_service)
            : this(database, films, showings, film_service, () => DateTime.Now)
        {
        }

        public CatalogStore(IDatabase database, HashTable<int, Film> films, ShowingTable showings, FilmService film_service, Func<DateTime> now)
        {
            _database = database;
            _films = films;
            _showings = showings;
            _film_service = film_service;
            _now = now;
        }

        // fills the film and showing tables from the database. false with a message if the database fails
        public bool LoadAll(out string message)
        {
            try
            {
                _database.LoadFilms(_films);
                _database.LoadFutureShowings(_showings, _now());
            }
            catch (Exception)
            {
                message = DATABASE_DOWN_TEXT;
                return false;
            }

            message = "";
            return true;
        }

        // adds a film (admin only) and saves it to the database. if the save fails the film is taken back out
        public bool AddFilm(Film film, Role role, out string error_message)
        {
            // FilmService checks the role and the film first, nothing is saved if it refuses
            if (!_film_service.AddFilm(film, role, out error_message))
            {
                return false;
            }

            bool is_saved;
            try
            {
                is_saved = _database.SaveFilm(film);
            }
            catch (Exception)
            {
                is_saved = false;
            }

            if (!is_saved)
            {
                // the database did not keep it, so the program must not show it either
                _film_service.RemoveFilm(film.Id, Role.Admin, out _);
                error_message = SAVE_FAILED_TEXT;
                return false;
            }

            error_message = "";
            return true;
        }

        // removes a film (admin only) from the program and from the database.
        // if the database refuses (or is down, or a showing still uses the film) the film is put back
        public bool RemoveFilm(int film_id, Role role, out string error_message)
        {
            Film? old_film = _films.Find(film_id);

            // FilmService checks the role and that the film exists first, nothing is changed if it refuses
            if (!_film_service.RemoveFilm(film_id, role, out error_message))
            {
                return false;
            }

            bool is_deleted;
            try
            {
                is_deleted = _database.DeleteFilm(film_id);
            }
            catch (Exception)
            {
                is_deleted = false;
            }

            if (!is_deleted)
            {
                // the database kept the film, so the program must keep it too
                _film_service.AddFilm(old_film!, Role.Admin, out _);
                error_message = DELETE_FAILED_TEXT;
                return false;
            }

            error_message = "";
            return true;
        }

        // changes a film (admin only) in the program and in the database.
        // if the database refuses (or is down) the old film is put back
        public bool EditFilm(Film edited_film, Role role, out string error_message)
        {
            Film? old_film = _films.Find(edited_film.Id);

            // FilmEditor checks the role, the new details and that the film exists first
            if (!FilmEditor.Update(_film_service, edited_film, role, out error_message))
            {
                return false;
            }

            bool is_saved;
            try
            {
                is_saved = _database.UpdateFilm(edited_film);
            }
            catch (Exception)
            {
                is_saved = false;
            }

            if (!is_saved)
            {
                // the database did not keep the change, so the program goes back to the old film
                FilmEditor.Update(_film_service, old_film, Role.Admin, out _);
                error_message = UPDATE_FAILED_TEXT;
                return false;
            }

            error_message = "";
            return true;
        }

        // loads the films of a film file into the program and saves each new film to the database too.
        // a film whose id is already known is skipped (the known film is kept). if the database refuses one,
        // every film of this file is taken back out (and out of the database) so the program and the database agree
        public bool LoadFilmFile(string file_path, Role role, out string message)
        {
            // only an admin may load a film file (card 453: staff work the front desk). this is checked here and not
            // only by hiding the button, and it comes first so a refused role never touches the file
            if (role != Role.Admin)
            {
                message = LOAD_NOT_ALLOWED_TEXT;
                return false;
            }

            if (string.IsNullOrWhiteSpace(file_path))
            {
                message = "no film file was chosen";
                return false;
            }

            // the file is read into a table of its own first, so the program's films are not touched until the database agrees
            HashTable<int, Film> incoming = new HashTable<int, Film>();
            int skipped;

            try
            {
                FileLoader file_loader = new FileLoader(file_path);
                (_, skipped) = file_loader.LoadFilms(incoming);
            }
            catch (FileNotFoundException)
            {
                message = "the film file was not found: " + Path.GetFileName(file_path);
                return false;
            }
            catch (IOException)
            {
                // the file is open in another program, for example excel
                message = "the film file could not be read, close it in other programs and try again";
                return false;
            }
            catch (UnauthorizedAccessException)
            {
                message = "you do not have permission to read this film file";
                return false;
            }

            Film[] films_in_file = incoming.ListAll();
            // plain arrays as long as the file, with a count of how many places are used
            int[] added_ids = new int[films_in_file.Length];
            int added_count = 0;
            int[] saved_ids = new int[films_in_file.Length];
            int saved_count = 0;
            bool is_all_saved = true;

            for (int film_index = 0; film_index < films_in_file.Length && is_all_saved; film_index++)
            {
                Film film = films_in_file[film_index];

                if (_films.Find(film.Id) != null)
                {
                    skipped++;
                    continue;
                }

                if (!_film_service.AddFilm(film, Role.Admin, out _))
                {
                    skipped++;
                    continue;
                }

                added_ids[added_count] = film.Id;
                added_count++;

                bool is_saved;
                try
                {
                    is_saved = _database.SaveFilm(film);
                }
                catch (Exception)
                {
                    is_saved = false;
                }

                if (is_saved)
                {
                    saved_ids[saved_count] = film.Id;
                    saved_count++;
                }
                else
                {
                    is_all_saved = false;
                }
            }

            if (!is_all_saved)
            {
                // take every film of this file back out, of the program and of the database
                for (int added_index = 0; added_index < added_count; added_index++)
                {
                    _film_service.RemoveFilm(added_ids[added_index], Role.Admin, out _);
                }

                for (int saved_index = 0; saved_index < saved_count; saved_index++)
                {
                    try
                    {
                        _database.DeleteFilm(saved_ids[saved_index]);
                    }
                    catch (Exception)
                    {
                        // the database is not reachable now, nothing more can be done here
                    }
                }

                message = FILE_SAVE_FAILED_TEXT;
                return false;
            }

            message = "loaded " + added_count + " films, skipped " + skipped + " rows from " + Path.GetFileName(file_path);
            return true;
        }

        // finds a showing for the screen. the loaded ones come first. a showing that started is not loaded,
        // so the database is asked for it, to show its film and time. if the database fails the card just shows less
        public Showing? FindShowing(int showing_id)
        {
            Showing? loaded = _showings.FindShowing(showing_id);

            if (loaded != null)
            {
                return loaded;
            }

            try
            {
                return _database.FindShowingForDisplay(showing_id);
            }
            catch (Exception)
            {
                return null;
            }
        }
    }
}
