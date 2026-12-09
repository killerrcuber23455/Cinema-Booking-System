// chooses the ADO.NET or the EF Core database class from one setting (owner: kushal)
// this is the Factory pattern: the rest of the program asks for an IDatabase and never names a class
// Database stays the default, EfDatabase is used only when the setting says Ef
using System;
using CinemaBooking.Data.Ef;

namespace CinemaBooking.Data;

public static class DatabaseFactory
{
    public static IDatabase Create(DataAccessKind data_access, string connection_string)
    {
        throw new NotImplementedException();
    }
}
