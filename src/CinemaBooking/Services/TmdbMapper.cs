// turns what TMDB sends for one film into our own values (owner: kushal, card 485)
using CinemaBooking.Models;
using System;
using System.Globalization;
using System.Text.Json;

namespace CinemaBooking.Services
{
    public static class TmdbMapper
    {
        public const string POSTER_BASE = "https://image.tmdb.org/t/p/w500";
        private const string YOUTUBE_WATCH = "https://www.youtube.com/watch?v=";
        private const int MAX_TITLE_LENGTH = 100;
        private const int MAX_DESCRIPTION_LENGTH = 500;
        private const int DEFAULT_AGE_RATING = 12;

        // reads the details text of one film, false if it is not usable (nothing is changed then)
        public static bool TryMapDetails(string json, out TmdbMovie movie)
        {
            movie = null!;
            if (string.IsNullOrWhiteSpace(json))
            {
                return false;
            }

            try
            {
                using (JsonDocument document = JsonDocument.Parse(json))
                {
                    return TryReadFilm(document.RootElement, out movie);
                }
            }
            catch (JsonException)
            {
                return false;
            }
        }

        // the full poster address, empty when TMDB has no poster
        public static string PosterUrl(string poster_path)
        {
            if (string.IsNullOrWhiteSpace(poster_path))
            {
                return "";
            }
            return POSTER_BASE + (poster_path.StartsWith("/") ? "" : "/") + poster_path;
        }

        // reads a TMDB search answer for one film we already have (card 456)
        // only a result with the same title (any case) and the same year and a poster is taken, a film that only
        // looks similar is never used, so a film never gets the poster of another film
        public static bool TryReadPosterHit(string json, string title, int year, out TmdbPosterHit hit)
        {
            hit = null!;
            if (string.IsNullOrWhiteSpace(json) || string.IsNullOrWhiteSpace(title))
            {
                return false;
            }

            try
            {
                using (JsonDocument document = JsonDocument.Parse(json))
                {
                    JsonElement root = document.RootElement;
                    if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty("results", out JsonElement results)
                        || results.ValueKind != JsonValueKind.Array)
                    {
                        return false;
                    }

                    foreach (JsonElement item in results.EnumerateArray())
                    {
                        if (item.ValueKind != JsonValueKind.Object)
                        {
                            continue;
                        }

                        int tmdb_id = ReadNumber(item, "id");
                        string poster_path = ReadText(item, "poster_path");
                        if (tmdb_id > 0 && poster_path != ""
                            && string.Equals(ReadText(item, "title").Trim(), title.Trim(), StringComparison.OrdinalIgnoreCase)
                            && TryReadYear(ReadText(item, "release_date"), out int found_year) && found_year == year)
                        {
                            hit = new TmdbPosterHit(tmdb_id, poster_path);
                            return true;
                        }
                    }
                    return false;
                }
            }
            catch (JsonException)
            {
                return false;
            }
        }

        // the US certification as our age rating: 0, 12, 15 or 18, and 12 when there is none
        public static int AgeRatingFromCertification(string certification)
        {
            switch (certification.Trim().ToUpperInvariant())
            {
                case "G":
                    return 0;
                case "PG":
                    return 12;
                case "PG-13":
                    return 15;
                case "R":
                case "NC-17":
                    return 18;
                default:
                    return DEFAULT_AGE_RATING;
            }
        }

        private static bool TryReadFilm(JsonElement root, out TmdbMovie movie)
        {
            movie = null!;
            if (root.ValueKind != JsonValueKind.Object)
            {
                return false;
            }

            int tmdb_id = ReadNumber(root, "id");
            string title = Cut(ReadText(root, "title").Trim(), MAX_TITLE_LENGTH);
            string description = Cut(ReadText(root, "overview").Trim(), MAX_DESCRIPTION_LENGTH);
            int duration = ReadNumber(root, "runtime");
            string genre = ReadGenre(root);
            string message;

            // the same rules as a film added by hand, so a bad film from TMDB never gets in
            if (tmdb_id <= 0 || !TryReadYear(ReadText(root, "release_date"), out int year)
                || !Film.IsValidTitle(title, out message) || !Film.IsValidGenre(genre, out message)
                || !Film.IsValidYear(year, out message) || !Film.IsValidDuration(duration, out message))
            {
                return false;
            }

            movie = new TmdbMovie(tmdb_id, title, genre, year, duration, ReadAgeRating(root), description,
                ReadText(root, "poster_path"), ReadTrailer(root));
            return true;
        }

        // a text value, empty when it is missing or not text
        private static string ReadText(JsonElement element, string name)
        {
            if (element.TryGetProperty(name, out JsonElement value) && value.ValueKind == JsonValueKind.String)
            {
                return value.GetString() ?? "";
            }
            return "";
        }

        // a whole number, 0 when it is missing or not a number
        private static int ReadNumber(JsonElement element, string name)
        {
            if (element.TryGetProperty(name, out JsonElement value) && value.ValueKind == JsonValueKind.Number
                && value.TryGetInt32(out int number))
            {
                return number;
            }
            return 0;
        }

        private static string Cut(string text, int max_length)
        {
            return text.Length > max_length ? text.Substring(0, max_length) : text;
        }

        private static bool TryReadYear(string release_date, out int year)
        {
            year = 0;
            if (!DateTime.TryParseExact(release_date, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime date))
            {
                return false;
            }
            year = date.Year;
            return true;
        }

        // the name of the first genre, with the seed spelling for science fiction
        private static string ReadGenre(JsonElement root)
        {
            if (root.TryGetProperty("genres", out JsonElement genres) && genres.ValueKind == JsonValueKind.Array)
            {
                foreach (JsonElement genre in genres.EnumerateArray())
                {
                    string name = genre.ValueKind == JsonValueKind.Object ? ReadText(genre, "name").Trim() : "";
                    if (name != "")
                    {
                        return name == "Science Fiction" ? "Sci-Fi" : name;
                    }
                }
            }
            return "";
        }

        // the first certification that is filled in for the United States
        private static int ReadAgeRating(JsonElement root)
        {
            string certification = "";
            if (root.TryGetProperty("release_dates", out JsonElement dates) && dates.ValueKind == JsonValueKind.Object
                && dates.TryGetProperty("results", out JsonElement countries) && countries.ValueKind == JsonValueKind.Array)
            {
                foreach (JsonElement country in countries.EnumerateArray())
                {
                    if (country.ValueKind != JsonValueKind.Object || ReadText(country, "iso_3166_1") != "US"
                        || !country.TryGetProperty("release_dates", out JsonElement releases) || releases.ValueKind != JsonValueKind.Array)
                    {
                        continue;
                    }

                    foreach (JsonElement release in releases.EnumerateArray())
                    {
                        string text = release.ValueKind == JsonValueKind.Object ? ReadText(release, "certification").Trim() : "";
                        if (text != "" && certification == "")
                        {
                            certification = text;
                        }
                    }
                }
            }
            return AgeRatingFromCertification(certification);
        }

        // the YouTube watch link of the first video of type Trailer, empty when there is none
        private static string ReadTrailer(JsonElement root)
        {
            if (root.TryGetProperty("videos", out JsonElement videos) && videos.ValueKind == JsonValueKind.Object
                && videos.TryGetProperty("results", out JsonElement results) && results.ValueKind == JsonValueKind.Array)
            {
                foreach (JsonElement video in results.EnumerateArray())
                {
                    if (video.ValueKind != JsonValueKind.Object || ReadText(video, "site") != "YouTube" || ReadText(video, "type") != "Trailer")
                    {
                        continue;
                    }

                    string key = ReadText(video, "key");
                    string link = YOUTUBE_WATCH + key;
                    if (IsPlainKey(key) && Film.IsValidTrailerUrl(link, out string message))
                    {
                        return link;
                    }
                }
            }
            return "";
        }

        // a YouTube key is only letters, digits, dash and underscore
        private static bool IsPlainKey(string key)
        {
            if (key == "")
            {
                return false;
            }
            for (int index = 0; index < key.Length; index++)
            {
                if (!char.IsAsciiLetterOrDigit(key[index]) && key[index] != '-' && key[index] != '_')
                {
                    return false;
                }
            }
            return true;
        }
    }
}