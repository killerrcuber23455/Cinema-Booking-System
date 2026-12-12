// finds the showings for the find_options arm by genre, day and price, it only reads (card 470, owner: shankar)
using CinemaBooking.Models;
using CinemaBooking.Services;

namespace CinemaBooking.Agent
{
    public class FindOptionsTool
    {
        private readonly ShowingService _showing_service;

        public FindOptionsTool(ShowingService showing_service)
        {
            _showing_service = showing_service;
        }

        // the showings of the films with this genre ("" is every genre) that start from first_day for day_count days,
        // have not started yet and cost at most max_price, sorted by start time and then by id
        public Showing[] Find(Film[] films, string genre, DateTime first_day, int day_count, decimal max_price)
        {
            DateTime end_day = first_day.Date.AddDays(day_count);
            DateTime now = DateTime.Now;

            // first pass counts, second pass fills, so the array has the exact size
            int match_count = 0;
            for (int film_index = 0; film_index < films.Length; film_index++)
            {
                if (!GenreMatches(films[film_index], genre))
                {
                    continue;
                }
                Showing[] showings = _showing_service.GetShowingsForFilm(films[film_index].Id);
                for (int showing_index = 0; showing_index < showings.Length; showing_index++)
                {
                    if (Matches(showings[showing_index], first_day.Date, end_day, now, max_price))
                    {
                        match_count++;
                    }
                }
            }

            Showing[] found = new Showing[match_count];
            int fill_index = 0;
            for (int film_index = 0; film_index < films.Length; film_index++)
            {
                if (!GenreMatches(films[film_index], genre))
                {
                    continue;
                }
                Showing[] showings = _showing_service.GetShowingsForFilm(films[film_index].Id);
                for (int showing_index = 0; showing_index < showings.Length; showing_index++)
                {
                    if (fill_index < found.Length && Matches(showings[showing_index], first_day.Date, end_day, now, max_price))
                    {
                        found[fill_index] = showings[showing_index];
                        fill_index++;
                    }
                }
            }

            // a showing taken away between the two passes leaves empty places at the end: cut them off
            if (fill_index < found.Length)
            {
                Showing[] cut = new Showing[fill_index];
                for (int index = 0; index < fill_index; index++)
                {
                    cut[index] = found[index];
                }
                found = cut;
            }

            SortByStartThenId(found);
            return found;
        }

        private static bool GenreMatches(Film film, string genre)
        {
            return genre == "" || string.Equals(film.Genre, genre, StringComparison.OrdinalIgnoreCase);
        }

        private static bool Matches(Showing showing, DateTime first_day, DateTime end_day, DateTime now, decimal max_price)
        {
            return showing.StartsAt > now && showing.StartsAt >= first_day && showing.StartsAt < end_day
                && showing.Price <= max_price;
        }

        // insertion sort, the list is short (one to seven days): by start time, the same start by id
        private static void SortByStartThenId(Showing[] showings)
        {
            for (int index = 1; index < showings.Length; index++)
            {
                Showing current = showings[index];
                int place = index - 1;
                while (place >= 0 && IsAfter(showings[place], current))
                {
                    showings[place + 1] = showings[place];
                    place--;
                }
                showings[place + 1] = current;
            }
        }

        private static bool IsAfter(Showing first, Showing second)
        {
            return first.StartsAt > second.StartsAt || (first.StartsAt == second.StartsAt && first.Id > second.Id);
        }
    }
}
