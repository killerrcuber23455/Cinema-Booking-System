// the two ways the program can reach the database, chosen by the DataAccess setting in appsettings.json (owner: kushal)
namespace CinemaBooking.Data
{
    public enum DataAccessKind
    {
        // the hand-written ADO.NET Database class, the default
        Ado,

        // EfDatabase, the Entity Framework Core version
        Ef
    }
}
