// rules to find the showings of a film (owner: shankar)
using CinemaBooking.DataStructures;
using CinemaBooking.Models;

namespace CinemaBooking.Services
{
    public class ShowingService
    {
        //same table the booking service uses so everyone sees same showings
        private readonly ShowingTable _showing_table;

        public ShowingService(ShowingTable showing_table)
        {
            _showing_table = showing_table;
        }

        // showings of one film with earliest first and an empty array if the film has none
        // the table is keyed by showing id, so every showing is checked
        public Showing[] GetShowingsForFilm(int film_id)
        { 
            ChainList<Showing> matches = new ChainList<Showing>();
            Showing[] all_showings = _showing_table.ListAll();

            for (int showing_index = 0; showing_index < all_showings.Length; showing_index++)
            {
                if (all_showings[showing_index].FilmId == film_id)
                {
                    matches.Add(all_showings[showing_index]);
                }
            }

            Showing[] found = matches.ListAll();

            // insertion sort by start time, a film has only a few showings
            for (int sorted_end = 1; sorted_end < found.Length; sorted_end++)
            {
                Showing current = found[sorted_end];
                int compare_index = sorted_end - 1;

                while (compare_index >= 0 && found[compare_index].StartsAt > current.StartsAt)
                {
                    found[compare_index + 1] = found[compare_index];
                    compare_index--;
                }
                found[compare_index + 1] = current;
            }
            return found;
        }

        // null means there is no such showing, an empty array means it is sold out
        public string[]? GetFreeSeats(int showing_id)
        {
            Showing? showing = _showing_table.FindShowing(showing_id);
            if (showing == null)
            {
                return null;
            }

            SeatGrid grid = showing.SeatGrid;
            string[] free_seats = new string[grid.Rows * grid.SeatsPerRow - grid.ListTakenSeats().Length];
            int next_index = 0;

            for (int row = 0; row < grid.Rows; row++)
            {
                for (int seat = 1; seat <=  grid.SeatsPerRow; seat++)
                {
                    string seat_code = ((char)('A' + row)).ToString() + seat;
                    if (grid.IsSeatFree(seat_code))
                    {
                        free_seats[next_index] = seat_code;
                        next_index ++;
                    }
                }
            }
            return free_seats;
        }

        public bool HasStarted(int showing_id)
        {
            Showing? showing = _showing_table.FindShowing(showing_id);
            return showing != null && showing.StartsAt <= DateTime.Now;
        }

        // film of one showing, 0 if the showing does not exist
        public int GetFilmId(int showing_id)
        {
            Showing? showing = _showing_table.FindShowing(showing_id);
            if (showing == null) return 0;
            return showing.FilmId;
        }

        // one showing from the table, null if there is none
        public Showing? FindShowing(int showing_id)
        {
            return _showing_table.FindShowing(showing_id);
        }
    }
}
