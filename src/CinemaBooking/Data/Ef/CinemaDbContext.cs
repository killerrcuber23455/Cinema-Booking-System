// the entity framework core context: it tells EF Core how our tables map to row classes (owner: kushal)
using Microsoft.EntityFrameworkCore;

namespace CinemaBooking.Data.Ef
{
    // why EF Core is used: it tracks changes for us, SaveChanges writes everything in one transaction,
    // and we write much less SQL by hand.
    // what it costs: an extra package, the model is built the first time it is used so the start is slower,
    // the SQL is made for us so it is harder to see, and we still map every table by hand (no scaffold, no migrations).
    // the tables stay exactly as database/cinema.sql makes them. EF Core never creates or changes them.
    public class CinemaDbContext : DbContext
    {
        public CinemaDbContext(DbContextOptions<CinemaDbContext> options) : base(options)
        {
        }

        // one set for each table, EfDatabase reads and writes through these
        internal DbSet<FilmRow> Films => Set<FilmRow>();
        internal DbSet<ScreenRow> Screens => Set<ScreenRow>();
        internal DbSet<ShowingRow> Showings => Set<ShowingRow>();
        internal DbSet<MemberRow> Members => Set<MemberRow>();
        internal DbSet<BookingRow> Bookings => Set<BookingRow>();
        internal DbSet<BookedSeatRow> BookedSeats => Set<BookedSeatRow>();

        // every column name is set by hand here, so the tables and cinema.sql stay exactly as they are
        protected override void OnModelCreating(ModelBuilder model_builder)
        {
            MapFilms(model_builder);
            MapScreens(model_builder);
            MapShowings(model_builder);
            MapMembers(model_builder);
            MapBookings(model_builder);
            MapBookedSeats(model_builder);
        }

        private static void MapFilms(ModelBuilder model_builder)
        {
            model_builder.Entity<FilmRow>(entity =>
            {
                entity.ToTable("films");
                entity.HasKey(row => row.Id);
                entity.Property(row => row.Id).HasColumnName("id").ValueGeneratedNever();
                entity.Property(row => row.Title).HasColumnName("title");
                entity.Property(row => row.Genre).HasColumnName("genre");
                entity.Property(row => row.Year).HasColumnName("year");
                entity.Property(row => row.DurationMinutes).HasColumnName("duration_minutes");
                entity.Property(row => row.AgeRating).HasColumnName("age_rating");
                entity.Property(row => row.Description).HasColumnName("description");
                entity.Property(row => row.PosterFile).HasColumnName("poster_file");
                entity.Property(row => row.TrailerUrl).HasColumnName("trailer_url");
                entity.Property(row => row.TmdbId).HasColumnName("tmdb_id");
            });
        }

        private static void MapScreens(ModelBuilder model_builder)
        {
            model_builder.Entity<ScreenRow>(entity =>
            {
                entity.ToTable("screens");
                entity.HasKey(row => row.Id);
                entity.Property(row => row.Id).HasColumnName("id").ValueGeneratedNever();
                entity.Property(row => row.Name).HasColumnName("name");
                entity.Property(row => row.RowCount).HasColumnName("row_count");
                entity.Property(row => row.SeatsPerRow).HasColumnName("seats_per_row");
                entity.HasIndex(row => row.Name).IsUnique();
            });
        }

        // the links are only keys (no navigation properties), and Restrict matches the tables, which do not cascade
        private static void MapShowings(ModelBuilder model_builder)
        {
            model_builder.Entity<ShowingRow>(entity =>
            {
                entity.ToTable("showings");
                entity.HasKey(row => row.Id);
                entity.Property(row => row.Id).HasColumnName("id").ValueGeneratedNever();
                entity.Property(row => row.FilmId).HasColumnName("film_id");
                entity.Property(row => row.ScreenId).HasColumnName("screen_id");
                entity.Property(row => row.StartsAt).HasColumnName("starts_at");
                entity.Property(row => row.Price).HasColumnName("price").HasPrecision(8, 2);
                entity.HasOne<FilmRow>().WithMany().HasForeignKey(row => row.FilmId).OnDelete(DeleteBehavior.Restrict);
                entity.HasOne<ScreenRow>().WithMany().HasForeignKey(row => row.ScreenId).OnDelete(DeleteBehavior.Restrict);
                entity.HasIndex(row => new { row.ScreenId, row.StartsAt }).IsUnique();
            });
        }

        // joined_at has a default in the table (SYSDATETIME), so EF leaves it out of the insert when we give no value
        private static void MapMembers(ModelBuilder model_builder)
        {
            model_builder.Entity<MemberRow>(entity =>
            {
                entity.ToTable("members");
                entity.HasKey(row => row.Id);
                entity.Property(row => row.Id).HasColumnName("id").ValueGeneratedOnAdd();
                entity.Property(row => row.Name).HasColumnName("name");
                entity.Property(row => row.Email).HasColumnName("email");
                entity.Property(row => row.Phone).HasColumnName("phone");
                entity.Property(row => row.Tier).HasColumnName("tier");
                entity.Property(row => row.Points).HasColumnName("points");
                entity.Property(row => row.LifetimePoints).HasColumnName("lifetime_points");
                entity.Property(row => row.JoinedAt).HasColumnName("joined_at").HasDefaultValueSql("SYSDATETIME()");
                entity.Property(row => row.DateOfBirth).HasColumnName("date_of_birth").HasColumnType("date");
                entity.HasIndex(row => row.Email).IsUnique();
            });
        }

        // member_id is empty for a guest booking, so that link is optional. created_at has a table default like joined_at
        private static void MapBookings(ModelBuilder model_builder)
        {
            model_builder.Entity<BookingRow>(entity =>
            {
                entity.ToTable("bookings");
                entity.HasKey(row => row.Id);
                entity.Property(row => row.Id).HasColumnName("id").ValueGeneratedOnAdd();
                entity.Property(row => row.Reference).HasColumnName("reference");
                entity.Property(row => row.ShowingId).HasColumnName("showing_id");
                entity.Property(row => row.MemberId).HasColumnName("member_id");
                entity.Property(row => row.GuestName).HasColumnName("guest_name");
                entity.Property(row => row.GuestEmail).HasColumnName("guest_email");
                entity.Property(row => row.GuestPhone).HasColumnName("guest_phone");
                entity.Property(row => row.Total).HasColumnName("total").HasPrecision(8, 2);
                entity.Property(row => row.PointsEarned).HasColumnName("points_earned");
                entity.Property(row => row.PointsUsed).HasColumnName("points_used");
                entity.Property(row => row.Status).HasColumnName("status");
                entity.Property(row => row.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("SYSDATETIME()");
                entity.HasOne<ShowingRow>().WithMany().HasForeignKey(row => row.ShowingId).OnDelete(DeleteBehavior.Restrict);
                entity.HasOne<MemberRow>().WithMany().HasForeignKey(row => row.MemberId).IsRequired(false).OnDelete(DeleteBehavior.Restrict);
                entity.HasIndex(row => row.Reference).IsUnique();
            });
        }

        // the unique rule on (showing, seat) is what stops two people booking the same seat
        private static void MapBookedSeats(ModelBuilder model_builder)
        {
            model_builder.Entity<BookedSeatRow>(entity =>
            {
                entity.ToTable("booked_seats");
                entity.HasKey(row => row.Id);
                entity.Property(row => row.Id).HasColumnName("id").ValueGeneratedOnAdd();
                entity.Property(row => row.BookingId).HasColumnName("booking_id");
                entity.Property(row => row.ShowingId).HasColumnName("showing_id");
                entity.Property(row => row.SeatCode).HasColumnName("seat_code");
                entity.HasOne<BookingRow>().WithMany().HasForeignKey(row => row.BookingId).OnDelete(DeleteBehavior.Restrict);
                entity.HasOne<ShowingRow>().WithMany().HasForeignKey(row => row.ShowingId).OnDelete(DeleteBehavior.Restrict);
                entity.HasIndex(row => new { row.ShowingId, row.SeatCode }).IsUnique();
            });
        }
    }
}
