// picks the database class the database tests run against (owner: kushal)
// normally it is ADO.NET. set the environment variable CINEMA_TEST_DATA_ACCESS to Ef to run the same tests against EfDatabase
using CinemaBooking.Data;

namespace CinemaBooking.Tests;

internal static class TestDatabase
{
    public static IDatabase Create(string connection_string)
    {
        string? setting = Environment.GetEnvironmentVariable("CINEMA_TEST_DATA_ACCESS");
        DataAccessKind data_access = string.Equals(setting, "Ef", StringComparison.OrdinalIgnoreCase) ? DataAccessKind.Ef : DataAccessKind.Ado;
        return DatabaseFactory.Create(data_access, connection_string);
    }
}
