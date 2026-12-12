// tests for the mapper from a TMDB film to our own values (card 485, owner: kushal)
// they use fixed text and never call the real api
using CinemaBooking.Services;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CinemaBooking.Tests
{
    [TestClass]
    public class TmdbMapperTests
    {
        private const string GENRES = """[ { "id": 18, "name": "Drama" }, { "id": 53, "name": "Thriller" } ]""";
        private const string TRAILER_VIDEOS = """[ { "site": "YouTube", "type": "Teaser", "key": "teaser1" }, { "site": "Vimeo", "type": "Trailer", "key": "vimeo1" }, { "site": "YouTube", "type": "Trailer", "key": "SUXWAEX2jlg" } ]""";
        private const string NO_TRAILER_VIDEOS = """[ { "site": "YouTube", "type": "Teaser", "key": "teaser1" }, { "site": "Vimeo", "type": "Trailer", "key": "vimeo1" } ]""";

        // the details text of one film, with the parts the tests change
        private static string Detail(string title = "Fight Club", string release_date = "1999-10-15", int runtime = 139,
            string certification = "R", string genres = GENRES, string videos = TRAILER_VIDEOS, string overview = "A story.")
        {
            return $$"""
            {
              "id": 550,
              "title": "{{title}}",
              "overview": "{{overview}}",
              "release_date": "{{release_date}}",
              "runtime": {{runtime}},
              "poster_path": "/abc123.jpg",
              "genres": {{genres}},
              "videos": { "results": {{videos}} },
              "release_dates": { "results": [
                { "iso_3166_1": "GB", "release_dates": [ { "certification": "18" } ] },
                { "iso_3166_1": "US", "release_dates": [ { "certification": "" }, { "certification": "{{certification}}" } ] }
              ] }
            }
            """;
        }

        [TestMethod]
        public void Map_AGoodFilm_FillsEveryValue()
        {
            bool mapped = TmdbMapper.TryMapDetails(Detail(), out TmdbMovie movie);

            Assert.IsTrue(mapped);
            Assert.AreEqual(550, movie.TmdbId);
            Assert.AreEqual("Fight Club", movie.Title);
            Assert.AreEqual("Drama", movie.Genre);
            Assert.AreEqual(1999, movie.Year);
            Assert.AreEqual(139, movie.DurationMinutes);
            Assert.AreEqual(18, movie.AgeRating);
            Assert.AreEqual("A story.", movie.Description);
            Assert.AreEqual("/abc123.jpg", movie.PosterPath);
        }

        [TestMethod]
        public void Map_PicksTheYouTubeTrailerAndIgnoresOtherTypes()
        {
            TmdbMapper.TryMapDetails(Detail(), out TmdbMovie movie);

            Assert.AreEqual("https://www.youtube.com/watch?v=SUXWAEX2jlg", movie.TrailerUrl);
        }

        [TestMethod]
        public void Map_WithNoYouTubeTrailer_LeavesTheTrailerEmpty()
        {
            bool mapped = TmdbMapper.TryMapDetails(Detail(videos: NO_TRAILER_VIDEOS), out TmdbMovie movie);

            Assert.IsTrue(mapped);
            Assert.AreEqual("", movie.TrailerUrl);
        }

        [TestMethod]
        public void Map_ScienceFiction_BecomesSciFiLikeTheSeed()
        {
            TmdbMapper.TryMapDetails(Detail(genres: """[ { "id": 878, "name": "Science Fiction" } ]"""), out TmdbMovie movie);

            Assert.AreEqual("Sci-Fi", movie.Genre);
        }

        [TestMethod]
        public void Map_WithNoGenre_IsRefused()
        {
            Assert.IsFalse(TmdbMapper.TryMapDetails(Detail(genres: "[]"), out TmdbMovie _));
        }

        [TestMethod]
        public void Map_ALongDescriptionAndTitle_AreCutToTheirLimits()
        {
            TmdbMapper.TryMapDetails(Detail(title: new string('t', 150), overview: new string('x', 600)), out TmdbMovie movie);

            Assert.AreEqual(100, movie.Title.Length);
            Assert.AreEqual(500, movie.Description.Length);
        }
        [TestMethod]
        [DataRow("", "1999-10-15", 139)]
        [DataRow("Fight Club", "", 139)]
        [DataRow("Fight Club", "not a date", 139)]
        [DataRow("Fight Club", "1999-10-15", 0)]
        [DataRow("Fight Club", "1999-10-15", 301)]
        public void Map_AFilmWithABadValue_IsRefused(string title, string release_date, int runtime)
        {
            Assert.IsFalse(TmdbMapper.TryMapDetails(Detail(title: title, release_date: release_date, runtime: runtime), out TmdbMovie _));
        }

        [TestMethod]
        [DataRow("")]
        [DataRow("not json")]
        [DataRow("[1, 2]")]
        [DataRow("{}")]
        public void Map_TextThatIsNotAFilm_IsRefused(string json)
        {
            Assert.IsFalse(TmdbMapper.TryMapDetails(json, out TmdbMovie _));
        }

        [TestMethod]
        [DataRow("G", 0)]
        [DataRow("PG", 12)]
        [DataRow("PG-13", 15)]
        [DataRow("R", 18)]
        [DataRow("NC-17", 18)]
        [DataRow("", 12)]
        [DataRow("NR", 12)]
        public void AgeRating_TheUsCertificationBecomesOurRating(string certification, int expected)
        {
            Assert.AreEqual(expected, TmdbMapper.AgeRatingFromCertification(certification));
        }

        [TestMethod]
        public void AgeRating_WithNoUsCertification_IsTwelve()
        {
            TmdbMapper.TryMapDetails(Detail(certification: ""), out TmdbMovie movie);

            Assert.AreEqual(12, movie.AgeRating);
        }

        [TestMethod]
        public void PosterUrl_IsTheBaseAddressPlusThePath()
        {
            Assert.AreEqual("https://image.tmdb.org/t/p/w500/abc.jpg", TmdbMapper.PosterUrl("/abc.jpg"));
        }

        [TestMethod]
        public void PosterUrl_WithNoPath_IsEmpty()
        {
            Assert.AreEqual("", TmdbMapper.PosterUrl(""));
        }
    }
}