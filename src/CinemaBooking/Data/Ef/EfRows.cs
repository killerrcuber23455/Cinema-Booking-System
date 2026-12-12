// plain row classes, one for each table: they hold exactly what a table row holds and have no logic (owner: kushal)
// EfDatabase turns a row into a Film, Showing, Member or Booking and back, so the models stay free of EF Core
// they are internal because only the Ef folder uses them, and they have no links to each other on purpose
using System;

namespace CinemaBooking.Data.Ef
{
    internal class FilmRow
    {
        public int Id { get; set; }
        public string Title { get; set; } = "";
        public string Genre { get; set; } = "";
        public int Year { get; set; }
        public int DurationMinutes { get; set; }
        public int AgeRating { get; set; }
        public string? Description { get; set; }
        public string? PosterFile { get; set; }
        public string? TrailerUrl { get; set; }
        public int? TmdbId { get; set; }
    }

    internal class ScreenRow
    {
        public int Id { get; set; }
        public string Name { get; set; } = "";
        public int RowCount { get; set; }
        public int SeatsPerRow { get; set; }
    }

    internal class ShowingRow
    {
        public int Id { get; set; }
        public int FilmId { get; set; }
        public int ScreenId { get; set; }
        public DateTime StartsAt { get; set; }
        public decimal Price { get; set; }
    }

    // the tier is stored as text, like the table does. EfDatabase turns it into a Tier
    internal class MemberRow
    {
        public int Id { get; set; }
        public string Name { get; set; } = "";
        public string Email { get; set; } = "";
        public string Phone { get; set; } = "";
        public string Tier { get; set; } = "Standard";
        public int Points { get; set; }
        public int LifetimePoints { get; set; }
        public DateTime JoinedAt { get; set; }
        public DateTime? DateOfBirth { get; set; }
    }

    // the seats of a booking are rows of their own in BookedSeatRow, and the status is stored as text
    internal class BookingRow
    {
        public int Id { get; set; }
        public string Reference { get; set; } = "";
        public int ShowingId { get; set; }
        public int? MemberId { get; set; }
        public string? GuestName { get; set; }
        public string? GuestEmail { get; set; }
        public string? GuestPhone { get; set; }
        public decimal Total { get; set; }
        public int PointsEarned { get; set; }
        public int PointsUsed { get; set; }
        public string Status { get; set; } = "Confirmed";
        public DateTime CreatedAt { get; set; }
    }

    internal class BookedSeatRow
    {
        public int Id { get; set; }
        public int BookingId { get; set; }
        public int ShowingId { get; set; }
        public string SeatCode { get; set; } = "";
    }
}
