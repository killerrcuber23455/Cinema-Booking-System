// what a refresh from TMDB gives back: did it work, a short message and the films read (owner: kushal, card 485)
namespace CinemaBooking.Services
{
    public class TmdbResult
    {
        public bool Ok { get; }
        public string Message { get; }
        public TmdbMovie[] Movies { get; }

        public TmdbResult(bool ok, string message, TmdbMovie[] movies)
        {
            Ok = ok;
            Message = message;
            Movies = movies;
        }
    }
}