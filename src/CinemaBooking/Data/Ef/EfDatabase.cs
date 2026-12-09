// EfDatabase: the Entity Framework Core version of IDatabase (owner: kushal)
using System;
using System.Linq;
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
            using CinemaDbContext context = new CinemaDbContext(_options);
            int added = 0;
            foreach (FilmRow row in context.Films.AsNoTracking())
            {
                if (film_table.Add(row.Id, ToFilm(row)))
                {
                    added++;
                }
            }
            return added;
        }

        // reads every screen into the hash table, returns how many were added
        public int LoadScreens(HashTable<int, CinemaScreen> screen_table)
        {
            using CinemaDbContext context = new CinemaDbContext(_options);
            int added = 0;
            foreach (ScreenRow row in context.Screens.AsNoTracking())
            {
                if (screen_table.Add(row.Id, ToScreen(row)))
                {
                    added++;
                }
            }
            return added;
        }

        // loads every showing into the table with its taken seats marked
        public int LoadShowings(ShowingTable showing_table)
        {
            return LoadShowingsFrom(showing_table, null);
        }

        // loads only the showings that start after from_time, with their taken seats marked
        public int LoadFutureShowings(ShowingTable showing_table, DateTime from_time)
        {
            return LoadShowingsFrom(showing_table, from_time);
        }

        // finds one showing by id so it can be shown on screen, null if there is none. it is never put in the table
        public Showing? FindShowingForDisplay(int showing_id)
        {
            using CinemaDbContext context = new CinemaDbContext(_options);
            var found = (from s in context.Showings.AsNoTracking()
                         join c in context.Screens.AsNoTracking() on s.ScreenId equals c.Id
                         where s.Id == showing_id
                         select new { Showing = s, Screen = c }).FirstOrDefault();
            if (found == null)
            {
                return null;
            }
            return ToShowing(found.Showing, found.Screen);
        }

        // returns every member with tier, points, lifetime points, join date and date of birth
        public Member[] GetAllMembers()
        {
            using CinemaDbContext context = new CinemaDbContext(_options);
            MemberRow[] rows = context.Members.AsNoTracking().OrderBy(m => m.Id).ToArray();
            Member[] members = new Member[rows.Length];
            for (int i = 0; i < rows.Length; i++)
            {
                members[i] = ToMember(rows[i]);
            }
            return members;
        }

        // returns one member by id, null if there is none
        public Member? GetMemberById(int member_id)
        {
            using CinemaDbContext context = new CinemaDbContext(_options);
            MemberRow? row = context.Members.AsNoTracking().FirstOrDefault(m => m.Id == member_id);
            return row == null ? null : ToMember(row);
        }

        // the age rating of a film, -1 if there is no such film
        public int GetFilmAgeRating(int film_id)
        {
            using CinemaDbContext context = new CinemaDbContext(_options);
            FilmRow? row = context.Films.AsNoTracking().FirstOrDefault(f => f.Id == film_id);
            return row == null ? -1 : row.AgeRating;
        }

        // seat codes of the confirmed bookings of one showing
        public string[] GetTakenSeats(int showing_id)
        {
            using CinemaDbContext context = new CinemaDbContext(_options);
            return TakenSeatsOf(context, showing_id);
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

        public int SaveBooking(Booking booking)
        {
            throw new NotImplementedException();
        }

        public bool ReferenceExists(string reference) => _ado.ReferenceExists(reference);

        public Booking[] GetBookingsForMember(int member_id) => _ado.GetBookingsForMember(member_id);

        public Booking? FindBooking(string reference) => _ado.FindBooking(reference);

        public bool CancelBooking(int booking_id)
        {
            throw new NotImplementedException();
        }

        public bool SaveShowing(Showing showing) => _ado.SaveShowing(showing);

        public bool DeleteShowing(int showing_id) => _ado.DeleteShowing(showing_id);

        public bool SaveScreen(CinemaScreen screen) => _ado.SaveScreen(screen);

        // the row classes are only for talking to the database, the rest of the program gets the normal models back
        private static Film ToFilm(FilmRow row)
        {
            Film film = new Film(row.Id, row.Title, row.Genre, row.Year, row.DurationMinutes, row.AgeRating, row.Description ?? "", row.PosterFile ?? "");
            film.TrailerUrl = row.TrailerUrl ?? "";
            return film;
        }

        private static CinemaScreen ToScreen(ScreenRow row)
        {
            return new CinemaScreen(row.Id, row.Name, row.RowCount, row.SeatsPerRow);
        }

        private static Member ToMember(MemberRow row)
        {
            Member member = new Member(row.Id, row.Name, row.Email, row.Phone, ReadTier(row.Tier), row.Points, row.LifetimePoints, row.JoinedAt);
            member.DateOfBirth = row.DateOfBirth;
            return member;
        }

        // a tier text the program does not know becomes Standard, like the ADO.NET class does
        private static Tier ReadTier(string tier_text)
        {
            return Enum.TryParse(tier_text, out Tier tier) ? tier : Tier.Standard;
        }

        private static Showing ToShowing(ShowingRow showing_row, ScreenRow screen_row)
        {
            return new Showing(showing_row.Id, showing_row.FilmId, showing_row.ScreenId, showing_row.StartsAt, showing_row.Price, new SeatGrid(screen_row.RowCount, screen_row.SeatsPerRow));
        }

        // seat codes of the confirmed bookings of one showing, in seat code order
        private static string[] TakenSeatsOf(CinemaDbContext context, int showing_id)
        {
            return (from seat in context.BookedSeats.AsNoTracking()
                    join booking in context.Bookings.AsNoTracking() on seat.BookingId equals booking.Id
                    where seat.ShowingId == showing_id && booking.Status == "Confirmed"
                    orderby seat.SeatCode
                    select seat.SeatCode).ToArray();
        }

        // loads the showings with their taken seats marked, only the ones after from_time when it is given
        private int LoadShowingsFrom(ShowingTable showing_table, DateTime? from_time)
        {
            using CinemaDbContext context = new CinemaDbContext(_options);
            IQueryable<ShowingRow> showings = context.Showings.AsNoTracking();
            if (from_time != null)
            {
                DateTime after = from_time.Value;
                showings = showings.Where(s => s.StartsAt > after);
            }
            var found = (from s in showings
                         join c in context.Screens.AsNoTracking() on s.ScreenId equals c.Id
                         select new { Showing = s, Screen = c }).ToList();
            int added = 0;
            foreach (var item in found)
            {
                Showing showing = ToShowing(item.Showing, item.Screen);
                string[] taken = TakenSeatsOf(context, showing.Id);
                if (taken.Length > 0)
                {
                    showing.SeatGrid.BookSeats(taken);
                }
                if (showing_table.AddShowing(showing))
                {
                    added++;
                }
            }
            return added;
        }
    }
}
