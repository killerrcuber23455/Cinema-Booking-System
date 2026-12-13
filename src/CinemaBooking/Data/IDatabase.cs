// the database methods the services use, so a fake database can replace sql server in tests (owner: kushal)
using System;
using System.Threading.Tasks;
using CinemaBooking.DataStructures;
using CinemaBooking.Models;

namespace CinemaBooking.Data
{
    public interface IDatabase
    {
        // reads every film into the hash table, returns how many were added
        int LoadFilms(HashTable<int, Film> film_table);

        // saves a film with the id it already has, false if the id exists
        bool SaveFilm(Film film);

        // updates an existing film, false if the id is not found
        bool UpdateFilm(Film film);

        // deletes a film by id, false if it is not found or a showing still uses it
        bool DeleteFilm(int film_id);

        // returns the new id, or -1 if the email already exists
        int SaveMember(Member member);

        // returns every member with tier, points, lifetime points and join date
        Member[] GetAllMembers();

        // returns one member by id with tier, points, lifetime points and join date, null if there is none
        Member? GetMemberById(int member_id);

        // updates points and tier, false if the member is not found
        bool UpdateMemberPoints(int member_id, int points, int lifetime_points, Tier tier);

        // sets or clears the date of birth of a member, false if the member is not found (card 507)
        bool UpdateMemberDateOfBirth(int member_id, DateTime? date_of_birth);

        // the age rating (0, 12, 15 or 18) of a film, -1 if the film is not found (card 507)
        int GetFilmAgeRating(int film_id);

        // saves the booking and its seats in one transaction, -1 if a seat is taken.
        // a member booking also adds its points in the same transaction
        int SaveBooking(Booking booking);

        // true if the booking reference is already used
        bool ReferenceExists(string reference);

        // returns the bookings of one member, newest first
        Booking[] GetBookingsForMember(int member_id);

        // finds a booking by its reference, null if there is none
        Booking? FindBooking(string reference);

        // sets the status to Cancelled and frees the seats in one transaction
        bool CancelBooking(int booking_id);

        // seat codes of the confirmed bookings of one showing
        string[] GetTakenSeats(int showing_id);

        // saves a showing, false if the id exists or the screen is busy at that time
        bool SaveShowing(Showing showing);

        // loads every showing into the table with its taken seats marked
        int LoadShowings(ShowingTable showing_table);

        // loads only the showings that start after from_time, with their taken seats marked.
        // a database class that does not write its own version loads every showing, like LoadShowings
        int LoadFutureShowings(ShowingTable showing_table, DateTime from_time) => LoadShowings(showing_table);

        // finds one showing by id so it can be shown on screen (film and time), null if there is none.
        // it is for showing only and must never be put in the showing table.
        // a database class that does not write its own version finds nothing
        Showing? FindShowingForDisplay(int showing_id) => null;

        // every booking made at or after from_time, newest first, with its seats (card 453, the admin overview).
        // a database class that does not write its own version finds none
        Booking[] GetBookingsSince(DateTime from_time) => new Booking[0];

        // deletes a showing by id, false if it is not found or the showing has bookings
        bool DeleteShowing(int showing_id);

        // changes the price of one showing, false if it is not found (card 510, the admin confirms a price in the chat)
        bool UpdateShowingPrice(int showing_id, decimal price) => false;

        // saves a screen with the id it already has, false if the id or the name already exists
        bool SaveScreen(CinemaScreen screen);

        // reads every screen into the hash table, returns how many were added
        int LoadScreens(HashTable<int, CinemaScreen> screen_table);

        // every showing that starts from from_time up to (not including) to_time: its confirmed seats sold and the seats it has (card 509).
        // a database class that does not write its own version gives none
        ShowingOccupancy[] GetShowingOccupancy(DateTime from_time, DateTime to_time) => new ShowingOccupancy[0];

        // seats sold and money taken for each film by confirmed bookings made from from_time up to (not including) to_time (card 509).
        // a database class that does not write its own version gives none
        FilmSales[] GetFilmSales(DateTime from_time, DateTime to_time) => new FilmSales[0];

        // how many bookings made from from_time up to (not including) to_time are cancelled (card 520, problem alerts).
        // a database that does not write its own version counts none
        int GetCancelledCount(DateTime from_time, DateTime to_time) => 0;

        // the highest showing id in the database, past showings included, 0 if there is none (BUG-18).
        // the site only loads future showings, so a new id must come from here or it can clash with an old showing.
        // a database class that does not write its own version loads every showing to find it
        int GetHighestShowingId()
        {
            ShowingTable all_showings = new ShowingTable();
            LoadShowings(all_showings);

            int highest = 0;
            Showing[] showings = all_showings.ListAll();
            for (int index = 0; index < showings.Length; index++)
            {
                if (showings[index].Id > highest)
                {
                    highest = showings[index].Id;
                }
            }
            return highest;
        }

        // async versions for the website (card 479). they give the same answer as the plain methods.
        // a database class that does not write its own version runs the plain method and hands back its answer
        Task<string[]> GetTakenSeatsAsync(int showing_id) => Task.FromResult(GetTakenSeats(showing_id));

        Task<int> SaveBookingAsync(Booking booking) => Task.FromResult(SaveBooking(booking));

        Task<Booking[]> GetBookingsForMemberAsync(int member_id) => Task.FromResult(GetBookingsForMember(member_id));

        // card 501: what the ai agent remembers about a member. an implementation that keeps no facts uses these:
        // saving does nothing and reading gives nothing
        void SaveAgentFact(int member_id, string fact, DateTime created_at)
        {
        }

        string[] GetLastAgentFacts(int member_id, int count) => new string[0];

    }
}