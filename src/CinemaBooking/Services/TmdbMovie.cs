// one film read from TMDB, before it becomes one of our films (owner: kushal, card 485)
namespace CinemaBooking.Services
{
    public class TmdbMovie
    {
        public int TmdbId { get; }
        public string Title { get; }
        public string Genre { get; }
        public int Year { get; }
        public int DurationMinutes { get; }
        public int AgeRating { get; }
        public string Description { get; }
        public string PosterPath { get; }
        public string TrailerUrl { get; }

        public TmdbMovie(int tmdb_id, string title, string genre, int year, int duration_minutes, int age_rating,
            string description, string poster_path, string trailer_url)
        {
            TmdbId = tmdb_id;
            Title = title;
            Genre = genre;
            Year = year;
            DurationMinutes = duration_minutes;
            AgeRating = age_rating;
            Description = description;
            PosterPath = poster_path;
            TrailerUrl = trailer_url;
        }
    }
}