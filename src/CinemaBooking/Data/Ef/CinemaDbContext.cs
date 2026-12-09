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
    }
}
