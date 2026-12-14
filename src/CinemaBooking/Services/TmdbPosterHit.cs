// the poster TMDB found for a film we already have, with the TMDB id the poster file is named after (owner: divyesh, card 456)
namespace CinemaBooking.Services
{
    public class TmdbPosterHit
    {
        public int TmdbId { get; }
        public string PosterPath { get; }

        public TmdbPosterHit(int tmdb_id, string poster_path)
        {
            TmdbId = tmdb_id;
            PosterPath = poster_path;
        }
    }
}
