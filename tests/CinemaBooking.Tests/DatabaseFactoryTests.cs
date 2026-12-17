// tests that DatabaseFactory gives the right database class for each DataAccess setting (owner: kushal)
using CinemaBooking.Data;
using CinemaBooking.Data.Ef;

namespace CinemaBooking.Tests;

[TestClass]
public class DatabaseFactoryTests
{
    // nothing connects when a database class is made, so a made-up connection string is enough
    private const string CONNECTION_STRING = "Server=nowhere;Database=nothing;Trusted_Connection=True;TrustServerCertificate=True;";

    [TestMethod]
    public void Create_Ado_GivesTheAdoDatabase()
    {
        IDatabase database = DatabaseFactory.Create(DataAccessKind.Ado, CONNECTION_STRING);

        Assert.IsInstanceOfType<Database>(database);
    }

    [TestMethod]
    public void Create_Ado_DoesNotGiveTheEfDatabase()
    {
        IDatabase database = DatabaseFactory.Create(DataAccessKind.Ado, CONNECTION_STRING);

        Assert.IsNotInstanceOfType<EfDatabase>(database);
    }

    [TestMethod]
    public void Create_Ef_GivesTheEfDatabase()
    {
        IDatabase database = DatabaseFactory.Create(DataAccessKind.Ef, CONNECTION_STRING);

        Assert.IsInstanceOfType<EfDatabase>(database);
    }

    // the default of the setting is Ado, so a program that sets nothing keeps the old database class
    [TestMethod]
    public void Create_DefaultSetting_GivesTheAdoDatabase()
    {
        IDatabase database = DatabaseFactory.Create(default, CONNECTION_STRING);

        Assert.IsInstanceOfType<Database>(database);
    }

    [TestMethod]
    public void Create_UnknownSetting_Throws()
    {
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => DatabaseFactory.Create((DataAccessKind)99, CONNECTION_STRING));
    }
}
