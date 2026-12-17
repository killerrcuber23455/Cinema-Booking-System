// tests that the website builds its database from the DataAccess setting, Ado or Ef (card 430, owner: kushal)
using CinemaBooking.Data;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WebProgram = global::Program;

namespace CinemaBooking.Tests
{
    [TestClass]
    public class WebDataAccessTests
    {
        // a dead database: the site must start without sql server, like the other web tests
        private const string DEAD_DATABASE =
            "Server=127.0.0.1,1;Database=CinemaBookingNoDb;User Id=none;Password=none;Connect Timeout=1;TrustServerCertificate=True;";

        // starts the website with the DataAccess setting (empty text means the setting is not given)
        // and gives back the class name of the IDatabase it uses
        private static string StartAndGetDatabaseName(string data_access)
        {
            WebApplicationFactory<WebProgram> factory = new WebApplicationFactory<WebProgram>();

            using (WebApplicationFactory<WebProgram> app = factory.WithWebHostBuilder(builder =>
            {
                builder.ConfigureAppConfiguration((context, config) =>
                {
                    Dictionary<string, string?> settings = new Dictionary<string, string?>();
                    settings["ConnectionStrings:CinemaDb"] = DEAD_DATABASE;
                    if (data_access != "")
                    {
                        settings["DataAccess"] = data_access;
                    }
                    config.AddInMemoryCollection(settings);
                });
            }))
            {
                IDatabase database = app.Services.GetRequiredService<IDatabase>();
                return database.GetType().Name;
            }
        }

        [TestMethod]
        [DataRow("Ef", "EfDatabase")]
        [DataRow("ef", "EfDatabase")]
        [DataRow("Ado", "Database")]
        [DataRow("", "Database")]
        public void Website_UsesTheDatabaseClassOfTheDataAccessSetting(string data_access, string expected_class)
        {
            Assert.AreEqual(expected_class, StartAndGetDatabaseName(data_access));
        }
    }
}
