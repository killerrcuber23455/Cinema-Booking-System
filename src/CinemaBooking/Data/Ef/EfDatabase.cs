// EfDatabase: the Entity Framework Core version of IDatabase (owner: kushal)
using System;
using System.Linq;
using CinemaBooking.DataStructures;
using CinemaBooking.Models;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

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

        // card 501: the agent facts are not written for EF Core yet, the ADO.NET class does them
        public void SaveAgentFact(int member_id, string fact, DateTime created_at)
        {
            _ado.SaveAgentFact(member_id, fact, created_at);
        }

        public string[] GetLastAgentFacts(int member_id, int count)
        {
            return _ado.GetLastAgentFacts(member_id, count);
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

        public ShowingOccupancy[] GetShowingOccupancy(DateTime from_time, DateTime to_time) => _ado.GetShowingOccupancy(from_time, to_time);

        public FilmSales[] GetFilmSales(DateTime from_time, DateTime to_time) => _ado.GetFilmSales(from_time, to_time);

        public int GetCancelledCount(DateTime from_time, DateTime to_time) => _ado.GetCancelledCount(from_time, to_time);

        public int SaveMember(Member member) => _ado.SaveMember(member);

        public bool UpdateMemberPoints(int member_id, int points, int lifetime_points, Tier tier) =>
            _ado.UpdateMemberPoints(member_id, points, lifetime_points, tier);

        public bool UpdateMemberDateOfBirth(int member_id, DateTime? date_of_birth) =>
            _ado.UpdateMemberDateOfBirth(member_id, date_of_birth);

        public int SaveBooking(Booking booking)
        {
            using CinemaDbContext context = new CinemaDbContext(_options);
            using IDbContextTransaction transaction = context.Database.BeginTransaction();
            try
            {
                BookingRow booking_row = new BookingRow
                {
                    Reference = booking.Reference,
                    ShowingId = booking.ShowingId,
                    MemberId = booking.MemberId,
                    GuestName = booking.MemberId.HasValue ? null : booking.GuestName,
                    GuestEmail = booking.MemberId.HasValue ? null : booking.GuestEmail,
                    GuestPhone = booking.MemberId.HasValue ? null : booking.GuestPhone,
                    Total = booking.Total,
                    PointsEarned = booking.PointsEarned,
                    PointsUsed = booking.PointsUsed,
                    Status = booking.Status.ToString(),
                    CreatedAt = booking.CreatedAt
                };
                context.Bookings.Add(booking_row);
                context.SaveChanges();

                foreach (string seat in booking.Seats)
                {
                    context.BookedSeats.Add(new BookedSeatRow { BookingId = booking_row.Id, ShowingId = booking.ShowingId, SeatCode = seat });
                }
                context.SaveChanges();

                // a member booking changes the points in this same transaction, like the ADO.NET class
                if (booking.MemberId.HasValue)
                {
                    ChangeMemberPoints(context, booking.MemberId.Value, booking.PointsEarned - booking.PointsUsed, booking.PointsEarned);
                }

                transaction.Commit();
                return booking_row.Id;
            }
            catch (DbUpdateException error) when (IsTakenSeatError(error))
            {
                // only a taken seat returns -1, every other error is passed on
                transaction.Rollback();
                return -1;
            }
        }

        public bool ReferenceExists(string reference) => _ado.ReferenceExists(reference);

        public Booking[] GetBookingsForMember(int member_id) => _ado.GetBookingsForMember(member_id);

        public Booking? FindBooking(string reference) => _ado.FindBooking(reference);

        public bool CancelBooking(int booking_id)
        {
            using CinemaDbContext context = new CinemaDbContext(_options);
            using IDbContextTransaction transaction = context.Database.BeginTransaction();

            // only a confirmed booking can be cancelled, so a second cancel changes nothing and gives false
            int changed = context.Bookings
                .Where(b => b.Id == booking_id && b.Status == "Confirmed")
                .ExecuteUpdate(setters => setters.SetProperty(b => b.Status, "Cancelled"));
            if (changed == 0)
            {
                transaction.Rollback();
                return false;
            }

            context.BookedSeats.Where(s => s.BookingId == booking_id).ExecuteDelete();

            // a member booking gives the points back in this same transaction
            BookingRow booking_row = context.Bookings.AsNoTracking().First(b => b.Id == booking_id);
            if (booking_row.MemberId.HasValue)
            {
                ChangeMemberPoints(context, booking_row.MemberId.Value,
                    booking_row.PointsUsed - booking_row.PointsEarned, -booking_row.PointsEarned);
            }

            transaction.Commit();
            return true;
        }

        public bool SaveShowing(Showing showing) => _ado.SaveShowing(showing);

        public bool DeleteShowing(int showing_id) => _ado.DeleteShowing(showing_id);

        public bool UpdateShowingPrice(int showing_id, decimal price) => _ado.UpdateShowingPrice(showing_id, price);

        public bool SaveScreen(CinemaScreen screen) => _ado.SaveScreen(screen);

        // the row classes are only for talking to the database, the rest of the program gets the normal models back
        private static Film ToFilm(FilmRow row)
        {
            Film film = new Film(row.Id, row.Title, row.Genre, row.Year, row.DurationMinutes, row.AgeRating, row.Description ?? "", row.PosterFile ?? "");
            film.TrailerUrl = row.TrailerUrl ?? "";
            film.TmdbId = row.TmdbId;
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

        // the name of the unique rule that stops two bookings of the same seat, it is in cinema.sql
        private const string SEAT_RULE_NAME = "uq_booked_seats_showing_seat";

        // only a broken seat rule means a taken seat, the error is inside the exception EF Core gives
        private static bool IsTakenSeatError(DbUpdateException error)
        {
            SqlException? sql_error = error.InnerException as SqlException;
            return sql_error != null && SqlErrors.IsUniqueError(sql_error) && sql_error.Message.Contains(SEAT_RULE_NAME);
        }

        // changes the points of a member in the transaction that is open, the same rules as the ADO.NET class:
        // the points never go below 0 and the tier is worked out again from the lifetime points
        private static void ChangeMemberPoints(CinemaDbContext context, int member_id, int points_change, int lifetime_change)
        {
            int changed = context.Members
                .Where(m => m.Id == member_id)
                .ExecuteUpdate(setters => setters
                    .SetProperty(m => m.Points, m => m.Points + points_change < 0 ? 0 : m.Points + points_change)
                    .SetProperty(m => m.LifetimePoints, m => m.LifetimePoints + lifetime_change < 0 ? 0 : m.LifetimePoints + lifetime_change));
            if (changed == 0)
            {
                // no member row, so the whole transaction is undone
                throw new InvalidOperationException("member not found, the points were not changed");
            }

            int new_lifetime_points = context.Members.AsNoTracking().Where(m => m.Id == member_id).Select(m => m.LifetimePoints).First();
            string new_tier = CinemaBooking.Services.LoyaltyService.TierForLifetimePoints(new_lifetime_points).ToString();
            context.Members.Where(m => m.Id == member_id).ExecuteUpdate(setters => setters.SetProperty(m => m.Tier, new_tier));
        }
    }
}
