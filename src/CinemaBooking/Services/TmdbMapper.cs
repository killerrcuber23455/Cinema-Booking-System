// turns what TMDB sends for one film into our own values (owner: kushal, card 485)
using System;

namespace CinemaBooking.Services
{
    public static class TmdbMapper
    {
        public const string POSTER_BASE = "https://image.tmdb.org/t/p/w500";

        // reads the details text of one film, false if it is not usable (nothing is changed then)
        public static bool TryMapDetails(string json, out TmdbMovie movie)
        {
            movie = null!;
            throw new NotImplementedException();
        }

        // the full poster address, empty when TMDB has no poster
        public static string PosterUrl(string poster_path)
        {
            throw new NotImplementedException();
        }

        // the US certification as our age rating: 0, 12, 15 or 18, and 12 when there is none
        public static int AgeRatingFromCertification(string certification)
        {
            throw new NotImplementedException();
        }
    }
}