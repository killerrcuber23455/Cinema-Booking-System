// a fake database that keeps everything in memory, so services can be tested without sql server (owner: irwin)
// it copies what the real Database class returns, but has no business rules (no discounts, points or roles).
// idea from week 7 (fakes) and week 10 (depend on IDatabase, not on sql server).

using CinemaBooking.Data;
using CinemaBooking.DataStructures;
using CinemaBooking.Models;

namespace CinemaBooking.Tests.Fakes;

public class FakeDatabase : IDatabase
{
    // the screens are 8 rows by 12 seats (decision 8 nov), the real database reads this from the screens table
    private const int SCREEN_ROWS = 8;
    private const int SCREEN_SEATS_PER_ROW = 12;

    // films by id, members by email, bookings and showings by id, all in our own tables
    private readonly HashTable<int, Film> _films = new HashTable<int, Film>();
    private readonly MemberTable _members = new MemberTable();
    private readonly HashTable<int, Booking> _bookings = new HashTable<int, Booking>();
    private readonly HashTable<int, Showing> _showings = new HashTable<int, Showing>();

    // one entry per booked seat, key "showing id:seat", value the booking reference.
    // Add refuses a key twice, the same as the unique rule on booked_seats (showing_id, seat_code)
    private readonly HashTable<string, string> _booked_seats = new HashTable<string, string>();

    // one entry per showing time, key "screen id:start time", like the unique rule on showings
    private readonly HashTable<string, string> _screen_times = new HashTable<string, string>();

    // the next id to give out, like an identity column in sql server
    private int _next_member_id = 1;
    private int _next_booking_id = 1;

    // the screens by id, the same two screens that cinema.sql adds (8 rows by 12 seats)
    private readonly HashTable<int, CinemaScreen> _screens = new HashTable<int, CinemaScreen>();

    public FakeDatabase()
    {
        _screens.Add(1, new CinemaScreen(1, "Screen 1", 8, 12));
        _screens.Add(2, new CinemaScreen(2, "Screen 2", 8, 12));
    }

    // ---------- films ----------

    // switches for tests: make the fake fail the way sql server can
    public bool ThrowOnLoad { get; set; }
    public bool FilmSaveFails { get; set; }
    public bool ThrowOnSaveFilm { get; set; }
    public bool FilmUpdateFails { get; set; }
    public bool ThrowOnUpdateFilm { get; set; }
    public bool FilmDeleteFails { get; set; }
    public bool ThrowOnDeleteFilm { get; set; }
    public bool ShowingSaveFails { get; set; }
    // makes UpdateShowingPrice say no, like a database that lost the row (card 510)
    public bool PriceSaveFails { get; set; }
    public bool ThrowOnSaveShowing { get; set; }
    public bool ThrowOnDeleteShowing { get; set; }
    public bool ThrowOnLoadBookings { get; set; }
    public bool ThrowOnCancelBooking { get; set; }
    // card 479: the seat map must still work from the grid when the taken seats cannot be read
    public bool ThrowOnTakenSeats { get; set; }
    // BUG-18: when true, LoadFutureShowings leaves out past showings like the real database does.
    // false by default, so the older tests that use past showings still see them
    public bool LoadOnlyFutureShowings { get; set; }
    // counts the calls to GetAllMembers, so a test can see that one member is not found by loading all of them
    public int GetAllMembersCalls { get; private set; }
    // counts the calls to UpdateMemberPoints, so a test can see the booking path no longer uses it
    public int UpdateMemberPointsCalls { get; private set; }

    // the real Database.SaveFilm: false if the id is already used
    public bool SaveFilm(Film film)
    {
        if (ThrowOnSaveFilm)
        {
            throw new InvalidOperationException("database is down");
        }

        if (FilmSaveFails)
        {
            return false;
        }

        return _films.Add(film.Id, film);
    }

    // the real Database.UpdateFilm: false if the id is not found
    public bool UpdateFilm(Film film)
    {
        if (ThrowOnUpdateFilm)
        {
            throw new InvalidOperationException("database is down");
        }

        if (FilmUpdateFails || _films.Find(film.Id) == null)
        {
            return false;
        }

        _films.Remove(film.Id);
        return _films.Add(film.Id, film);
    }

    // the real Database.DeleteFilm: false if the id is not found or a showing still uses the film
    public bool DeleteFilm(int film_id)
    {
        if (ThrowOnDeleteFilm)
        {
            throw new InvalidOperationException("database is down");
        }

        if (FilmDeleteFails || _films.Find(film_id) == null)
        {
            return false;
        }

        Showing[] all_showings = _showings.ListAll();
        for (int index = 0; index < all_showings.Length; index++)
        {
            if (all_showings[index].FilmId == film_id)
            {
                return false;
            }
        }

        return _films.Remove(film_id);
    }

    // only for tests: puts a film in the fake (the real database gets films from the sql script)
    public bool AddFilm(Film film)
    {
        return _films.Add(film.Id, film);
    }

    // copies every film into the given table and returns how many were added
    public int LoadFilms(HashTable<int, Film> film_table)
    {
        if (ThrowOnLoad)
        {
            throw new InvalidOperationException("database is down");
        }

        Film[] all_films = _films.ListAll();
        int loaded = 0;

        for (int index = 0; index < all_films.Length; index++)
        {
            if (film_table.Add(all_films[index].Id, all_films[index]))
            {
                loaded++;
            }
        }

        return loaded;
    }

    // ---------- members ----------

    // saves a member and returns the new id, or -1 if the email is already used
    public int SaveMember(Member member)
    {
        // MemberTable trims and lowercases the email, so "Ann@x.com " and "ann@x.com" are the same
        if (_members.FindByEmail(member.Email) != null)
        {
            return -1;
        }

        int new_id = _next_member_id;
        _next_member_id++;

        // we store a copy, so changing the caller's object later does not change our data
        _members.AddMember(CopyMember(member, new_id));
        return new_id;
    }

    // returns copies of every member, like rows read fresh from the database
    public Member[] GetAllMembers()
    {
        GetAllMembersCalls++;
        Member[] stored = _members.ListAll();
        Member[] copies = new Member[stored.Length];

        for (int index = 0; index < stored.Length; index++)
        {
            copies[index] = CopyMember(stored[index], stored[index].Id);
        }

        return copies;
    }

    // returns a copy of one member by id, null if there is none
    public Member? GetMemberById(int member_id)
    {
        Member? stored = FindMemberById(member_id);
        if (stored == null)
        {
            return null;
        }

        return CopyMember(stored, stored.Id);
    }

    // sets or clears the date of birth of a member, false if the member id is not found
    public bool UpdateMemberDateOfBirth(int member_id, DateTime? date_of_birth)
    {
        Member? member = FindMemberById(member_id);
        if (member == null)
        {
            return false;
        }

        member.DateOfBirth = date_of_birth;
        return true;
    }

    // the age rating of a film in the fake, -1 if there is no such film
    public int GetFilmAgeRating(int film_id)
    {
        Film[] all_films = _films.ListAll();
        for (int index = 0; index < all_films.Length; index++)
        {
            if (all_films[index].Id == film_id)
            {
                return all_films[index].AgeRating;
            }
        }

        return -1;
    }

    // changes a member's points and tier, false if the member id is not found
    public bool UpdateMemberPoints(int member_id, int points, int lifetime_points, Tier tier)
    {
        UpdateMemberPointsCalls++;
        Member? member = FindMemberById(member_id);
        if (member == null)
        {
            return false;
        }

        member.Points = points;
        member.LifetimePoints = lifetime_points;
        member.Tier = tier;
        return true;
    }

    // ---------- bookings ----------

    // saves a booking and its seats, returns the new id, or -1 if any seat is already taken
    public int SaveBooking(Booking booking)
    {
        // check every seat first, so a taken seat saves nothing (the real database uses a transaction)
        for (int index = 0; index < booking.Seats.Length; index++)
        {
            if (_booked_seats.Find(SeatKey(booking.ShowingId, booking.Seats[index])) != null)
            {
                return -1;
            }
        }

        int new_id = _next_booking_id;
        _next_booking_id++;

        _bookings.Add(new_id, CopyBooking(booking, new_id));

        for (int index = 0; index < booking.Seats.Length; index++)
        {
            _booked_seats.Add(SeatKey(booking.ShowingId, booking.Seats[index]), booking.Reference);
        }

        // a member booking moves the points in the same step, like the real transaction
        if (booking.MemberId.HasValue)
        {
            ChangeMemberPoints(booking.MemberId.Value, booking.PointsEarned - booking.PointsUsed, booking.PointsEarned);
        }

        return new_id;
    }

    // true if a booking already uses this reference
    public bool ReferenceExists(string reference)
    {
        return FindStoredBooking(reference) != null;
    }

    // every booking of one member.
    // honest limit: the real database sorts newest first, the fake does not sort, so tests must not check the order
    public Booking[] GetBookingsForMember(int member_id)
    {
        if (ThrowOnLoadBookings)
        {
            throw new InvalidOperationException("database is down");
        }

        Booking[] all_bookings = _bookings.ListAll();
        ChainList<Booking> results = new ChainList<Booking>();

        for (int index = 0; index < all_bookings.Length; index++)
        {
            if (all_bookings[index].MemberId == member_id)
            {
                results.Add(CopyBooking(all_bookings[index], all_bookings[index].Id));
            }
        }

        return results.ListAll();
    }

    // finds one booking by its reference, or null
    // every booking made at or after from_time, newest first, like the real query (card 453)
    public Booking[] GetBookingsSince(DateTime from_time)
    {
        Booking[] all_bookings = _bookings.ListAll();
        ChainList<Booking> results = new ChainList<Booking>();

        for (int index = 0; index < all_bookings.Length; index++)
        {
            if (all_bookings[index].CreatedAt >= from_time)
            {
                results.Add(CopyBooking(all_bookings[index], all_bookings[index].Id));
            }
        }

        Booking[] found = results.ListAll();
        // insertion sort, newest first
        for (int sorted_end = 1; sorted_end < found.Length; sorted_end++)
        {
            Booking current = found[sorted_end];
            int compare_index = sorted_end - 1;
            while (compare_index >= 0 && found[compare_index].CreatedAt < current.CreatedAt)
            {
                found[compare_index + 1] = found[compare_index];
                compare_index--;
            }
            found[compare_index + 1] = current;
        }
        return found;
    }

    public Booking? FindBooking(string reference)
    {
        Booking? stored = FindStoredBooking(reference);
        if (stored == null)
        {
            return null;
        }

        return CopyBooking(stored, stored.Id);
    }

    // cancels a booking and frees its seats, false if it does not exist or is already cancelled
    public bool CancelBooking(int booking_id)
    {
        if (ThrowOnCancelBooking)
        {
            throw new InvalidOperationException("database is down");
        }

        Booking? booking = _bookings.Find(booking_id);
        if (booking == null || booking.Status != BookingStatus.Confirmed)
        {
            return false;
        }

        booking.Status = BookingStatus.Cancelled;

        // free the seats, like deleting the rows from booked_seats
        for (int index = 0; index < booking.Seats.Length; index++)
        {
            _booked_seats.Remove(SeatKey(booking.ShowingId, booking.Seats[index]));
        }

        // a member booking gives the points back in the same step, never below 0
        if (booking.MemberId.HasValue)
        {
            ChangeMemberPoints(booking.MemberId.Value, booking.PointsUsed - booking.PointsEarned, -booking.PointsEarned);
        }

        return true;
    }

    // the seats of the confirmed bookings of one showing.
    // honest limit: the real database sorts the seat codes, the fake does not, so tests must not check the order
    public string[] GetTakenSeats(int showing_id)
    {
        if (ThrowOnTakenSeats)
        {
            throw new InvalidOperationException("database is down");
        }

        Booking[] all_bookings = _bookings.ListAll();
        ChainList<string> seats = new ChainList<string>();

        for (int index = 0; index < all_bookings.Length; index++)
        {
            Booking booking = all_bookings[index];

            // cancelled bookings no longer hold their seats
            if (booking.ShowingId == showing_id && booking.Status == BookingStatus.Confirmed)
            {
                for (int seat_index = 0; seat_index < booking.Seats.Length; seat_index++)
                {
                    seats.Add(booking.Seats[seat_index]);
                }
            }
        }

        return seats.ListAll();
    }

    // ---------- showings ----------

    // saves a showing, false if the id is used or the screen is already busy at that time
    public bool SaveShowing(Showing showing)
    {
        if (ThrowOnSaveShowing)
        {
            throw new InvalidOperationException("database is down");
        }

        if (ShowingSaveFails)
        {
            return false;
        }

        if (_showings.Find(showing.Id) != null)
        {
            return false;
        }

        if (!_screen_times.Add(ScreenTimeKey(showing.ScreenId, showing.StartsAt), "used"))
        {
            return false;
        }

        _showings.Add(showing.Id, showing);
        return true;
    }

    // puts every showing in the table with a new seat grid that has its taken seats marked
    // like the real database when LoadOnlyFutureShowings is set, otherwise the same as LoadShowings
    public int LoadFutureShowings(ShowingTable showing_table, DateTime from_time)
    {
        if (!LoadOnlyFutureShowings)
        {
            return LoadShowings(showing_table);
        }

        ShowingTable all_showings = new ShowingTable();
        LoadShowings(all_showings);

        Showing[] showings = all_showings.ListAll();
        int added = 0;
        for (int index = 0; index < showings.Length; index++)
        {
            if (showings[index].StartsAt > from_time && showing_table.AddShowing(showings[index]))
            {
                added++;
            }
        }
        return added;
    }

    public int LoadShowings(ShowingTable showing_table)
    {
        if (ThrowOnLoad)
        {
            throw new InvalidOperationException("database is down");
        }

        Showing[] all_showings = _showings.ListAll();
        int added = 0;

        for (int index = 0; index < all_showings.Length; index++)
        {
            Showing stored = all_showings[index];

            SeatGrid grid = new SeatGrid(SCREEN_ROWS, SCREEN_SEATS_PER_ROW);
            string[] taken = GetTakenSeats(stored.Id);
            if (taken.Length > 0)
            {
                grid.BookSeats(taken);
            }

            Showing loaded = new Showing(stored.Id, stored.FilmId, stored.ScreenId, stored.StartsAt, stored.Price, grid);
            if (showing_table.AddShowing(loaded))
            {
                added++;
            }
        }

        return added;
    }

    // the real Database.UpdateShowingPrice: false if the id is not found
    public bool UpdateShowingPrice(int showing_id, decimal price)
    {
        Showing? showing = _showings.Find(showing_id);
        if (PriceSaveFails || showing == null)
        {
            return false;
        }
        showing.Price = price;
        return true;
    }

    // the real Database.DeleteShowing: false if the id is not found or a booking (even a cancelled one) uses the showing
    public bool DeleteShowing(int showing_id)
    {
        if (ThrowOnDeleteShowing)
        {
            throw new InvalidOperationException("database is down");
        }

        Showing? showing = _showings.Find(showing_id);
        if (showing == null)
        {
            return false;
        }

        Booking[] all_bookings = _bookings.ListAll();
        for (int index = 0; index < all_bookings.Length; index++)
        {
            if (all_bookings[index].ShowingId == showing_id)
            {
                return false;
            }
        }

        _screen_times.Remove(ScreenTimeKey(showing.ScreenId, showing.StartsAt));
        return _showings.Remove(showing_id);
    }

    // the real Database.SaveScreen: false if the screen is not valid,
    // or the id is used, or the name is used (sql server ignores upper and lower case)
    public bool SaveScreen(CinemaScreen screen)
    {
        string errors;
        if (!screen.IsValid(out errors))
        {
            return false;
        }

        if (_screens.Find(screen.Id) != null)
        {
            return false;
        }

        CinemaScreen[] all_screens = _screens.ListAll();
        for (int index = 0; index < all_screens.Length; index++)
        {
            if (string.Equals(all_screens[index].Name, screen.Name, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }
        }

        // we store a copy, so changing the caller's object later does not change our data
        return _screens.Add(screen.Id, new CinemaScreen(screen.Id, screen.Name, screen.RowCount, screen.SeatsPerRow));
    }

    // puts a copy of every screen in the given table and returns how many were added
    public int LoadScreens(HashTable<int, CinemaScreen> screen_table)
    {
        CinemaScreen[] all_screens = _screens.ListAll();
        int loaded = 0;

        for (int index = 0; index < all_screens.Length; index++)
        {
            CinemaScreen stored = all_screens[index];
            CinemaScreen copy = new CinemaScreen(stored.Id, stored.Name, stored.RowCount, stored.SeatsPerRow);

            if (screen_table.Add(copy.Id, copy))
            {
                loaded++;
            }
        }

        return loaded;
    }
    // ---------- small helpers ----------

    // the key for one seat in one showing, for example "1:C5"
    private static string SeatKey(int showing_id, string seat_code)
    {
        return showing_id + ":" + seat_code;
    }

    // the key for one screen at one time, for example "1:2026-12-01 20:30"
    private static string ScreenTimeKey(int screen_id, DateTime starts_at)
    {
        return screen_id + ":" + starts_at.ToString("yyyy-MM-dd HH:mm");
    }

    // looks through the members for one id (members are stored by email, not by id)
    private Member? FindMemberById(int member_id)
    {
        Member[] stored = _members.ListAll();

        for (int index = 0; index < stored.Length; index++)
        {
            if (stored[index].Id == member_id)
            {
                return stored[index];
            }
        }

        return null;
    }

    // changes a member's points the way the real database does: relative to what is stored, never below 0
    private void ChangeMemberPoints(int member_id, int points_change, int lifetime_change)
    {
        Member? member = FindMemberById(member_id);
        if (member == null)
        {
            return;
        }

        member.Points = Math.Max(0, member.Points + points_change);
        member.LifetimePoints = Math.Max(0, member.LifetimePoints + lifetime_change);
        member.Tier = CinemaBooking.Services.LoyaltyService.TierForLifetimePoints(member.LifetimePoints);
    }

    // looks through the bookings for one reference
    private Booking? FindStoredBooking(string reference)
    {
        Booking[] all_bookings = _bookings.ListAll();

        for (int index = 0; index < all_bookings.Length; index++)
        {
            if (all_bookings[index].Reference == reference)
            {
                return all_bookings[index];
            }
        }

        return null;
    }

    // a new member with the same details and the given id
    private static Member CopyMember(Member member, int id)
    {
        Member copy = new Member(id, member.Name, member.Email, member.Phone, member.Tier,
            member.Points, member.LifetimePoints, member.JoinedAt);
        copy.DateOfBirth = member.DateOfBirth;
        return copy;
    }

    // a new booking with the same details and the given id
    private static Booking CopyBooking(Booking booking, int id)
    {
        return new Booking(id, booking.Reference, booking.ShowingId, booking.MemberId,
            booking.GuestName, booking.GuestEmail, booking.GuestPhone, booking.Seats,
            booking.Total, booking.PointsEarned, booking.PointsUsed, booking.Status, booking.CreatedAt);
    }


    // card 501: the facts the agent remembers, kept in the order they were saved
    private readonly List<(int member_id, string fact)> _agent_facts = new List<(int member_id, string fact)>();

    public void SaveAgentFact(int member_id, string fact, DateTime created_at)
    {
        _agent_facts.Add((member_id, fact));
    }

    // the newest first, at most count
    public string[] GetLastAgentFacts(int member_id, int count)
    {
        List<string> found = new List<string>();
        for (int index = _agent_facts.Count - 1; index >= 0 && found.Count < count; index--)
        {
            if (_agent_facts[index].member_id == member_id)
            {
                found.Add(_agent_facts[index].fact);
            }
        }
        return found.ToArray();
    }
}