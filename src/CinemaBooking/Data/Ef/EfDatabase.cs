// EfDatabase: the Entity Framework Core version of IDatabase (owner: kushal)
using System;
using CinemaBooking.DataStructures;
using CinemaBooking.Models;
using Microsoft.EntityFrameworkCore;

namespace CinemaBooking.Data.Ef
{
    // design pattern: Adapter. EF Core works with a context, sets and LINQ, but our services expect IDatabase.
    // this class makes EF Core look like IDatabase, so the services never know which one they use.
    // films, screens, showings, members and taken seats are read through EF Core (AsNoTracking, because we only read).
    // the rows still go into our own data structures, EF Core only loads them.
    // everything else (bookings, cancels, saving) is done by the ADO.NET Database until cards 430 and 431.
    public class EfDatabase : IDatabase
    {
        private readonly DbContextOptions<CinemaDbContext> _options;

        // everything that is not written for EF Core yet is done by the ADO.NET class
        private readonly Database _ado;

        public EfDatabase(string connection_string)
        {
            _options = new DbContextOptionsBuilder<CinemaDbContext>().UseSqlServer(connection_string).Options;
            _ado = new Database(connection_string);
        }

        // reads every film into the hash table, returns how many were added
        public int LoadFilms(HashTable<int, Film> film_table)
        {
            throw new NotImplementedException();
        }

        // reads every screen into the hash table, returns how many were added
        public int LoadScreens(HashTable<int, CinemaScreen> screen_table)
        {
            throw new NotImplementedException();
        }

        // loads every showing into the table with its taken seats marked
        public int LoadShowings(ShowingTable showing_table)
        {
            throw new NotImplementedException();
        }

        // loads only the showings that start after from_time, with their taken seats marked
        public int LoadFutureShowings(ShowingTable showing_table, DateTime from_time)
        {
            throw new NotImplementedException();
        }

        // finds one showing by id so it can be shown on screen, null if there is none. it is never put in the table
        public Showing? FindShowingForDisplay(int showing_id)
        {
            throw new NotImplementedException();
        }

        // returns every member with tier, points, lifetime points, join date and date of birth
        public Member[] GetAllMembers()
        {
            throw new NotImplementedException();
        }

        // returns one member by id, null if there is none
        public Member? GetMemberById(int member_id)
        {
            throw new NotImplementedException();
        }

        // the age rating of a film, -1 if there is no such film
        public int GetFilmAgeRating(int film_id)
        {
            throw new NotImplementedException();
        }

        // seat codes of the confirmed bookings of one showing
        public string[] GetTakenSeats(int showing_id)
        {
            throw new NotImplementedException();
        }

        // from here on, everything is done by the ADO.NET Database for now.
        // saving films, screens, showings and members, and all bookings, move to EF Core in later cards (430 and 431)

        public bool SaveFilm(Film film) => _ado.SaveFilm(film);

        public bool UpdateFilm(Film film) => _ado.UpdateFilm(film);

        public bool DeleteFilm(int film_id) => _ado.DeleteFilm(film_id);

        public int SaveMember(Member member) => _ado.SaveMember(member);

        public bool UpdateMemberPoints(int member_id, int points, int lifetime_points, Tier tier) =>
            _ado.UpdateMemberPoints(member_id, points, lifetime_points, tier);

        public bool UpdateMemberDateOfBirth(int member_id, DateTime? date_of_birth) =>
            _ado.UpdateMemberDateOfBirth(member_id, date_of_birth);

        public int SaveBooking(Booking booking) => _ado.SaveBooking(booking);

        public bool ReferenceExists(string reference) => _ado.ReferenceExists(reference);

        public Booking[] GetBookingsForMember(int member_id) => _ado.GetBookingsForMember(member_id);

        public Booking? FindBooking(string reference) => _ado.FindBooking(reference);

        public bool CancelBooking(int booking_id) => _ado.CancelBooking(booking_id);

        public bool SaveShowing(Showing showing) => _ado.SaveShowing(showing);

        public bool DeleteShowing(int showing_id) => _ado.DeleteShowing(showing_id);

        public bool SaveScreen(CinemaScreen screen) => _ado.SaveScreen(screen);
    }
}
