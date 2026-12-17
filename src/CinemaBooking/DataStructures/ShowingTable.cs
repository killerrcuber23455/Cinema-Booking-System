// the showings hash table, keyed by showing id (owner: kushal)
using CinemaBooking.Models;

namespace CinemaBooking.DataStructures
{
    public class ShowingTable
    {
        private readonly HashTable<int, Showing> _showings = new HashTable<int, Showing>();

        // one lock for the whole table. the showings are used from the screen thread and from background tasks,
        // and our HashTable is not thread-safe: two threads writing at once can lose a showing, give a wrong
        // count or break while the table grows. every public method takes this lock. HashTable itself stays
        // unlocked so code that uses it on one thread pays nothing. the table never calls the database, so the
        // lock is never held while waiting for it.
        private readonly object _lock = new object();

        public int Count
        {
            get
            {
                lock (_lock)
                {
                    return _showings.Count;
                }
            }
        }

        // creates a showing with its own seat grid. returns false if the id already exists.
        public bool CreateShowing(int showing_id, int film_id, int screen_id, System.DateTime starts_at,
            decimal price, int rows, int seats_per_row)
        {
            // looking and adding are one step under the same lock, so two threads cannot both create the same id
            lock (_lock)
            {
                if (_showings.Find(showing_id) != null)
                {
                    return false;
                }

                SeatGrid grid = new SeatGrid(rows, seats_per_row);
                Showing showing = new Showing(showing_id, film_id, screen_id, starts_at, price, grid);

                return _showings.Add(showing_id, showing);
            }
        }

        // adds a showing that already exists (for example loaded from the database)
        public bool AddShowing(Showing showing)
        {
            lock (_lock)
            {
                return _showings.Add(showing.Id, showing);
            }
        }

        // returns the showing, or null if it does not exist
        public Showing? FindShowing(int showing_id)
        {
            lock (_lock)
            {
                return _showings.Find(showing_id);
            }
        }

        // returns the seat grid of a showing or null if the showing does not exist
        public SeatGrid? GetGrid(int showing_id)
        {
            lock (_lock)
            {
                Showing? showing = _showings.Find(showing_id);

                return showing == null ? null : showing.SeatGrid;
            }
        }

        // removes a showing returns false if it does not exist
        // removes a showing. returns false if it does not exist.
        public bool RemoveShowing(int showing_id)
        {
            lock (_lock)
            {
                return _showings.Remove(showing_id);
            }
        }

        // gives a copy of the showings, so the caller can read it while other threads keep adding
        public Showing[] ListAll()
        {
            lock (_lock)
            {
                return _showings.ListAll();
            }
        }
    }
}