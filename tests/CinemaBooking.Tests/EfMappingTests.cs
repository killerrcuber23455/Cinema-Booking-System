// tests that the ef core context maps our tables, columns, keys and rules the way database/cinema.sql makes them (owner: kushal)
// the tests only read the model, they never connect to sql server
using System.Linq;
using System.Text.RegularExpressions;
using CinemaBooking.Data.Ef;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CinemaBooking.Tests;

[TestClass]
public class EfMappingTests
{
    // the row classes are internal, so the tests find them by name
    private const string FILM = "CinemaBooking.Data.Ef.FilmRow";
    private const string SCREEN = "CinemaBooking.Data.Ef.ScreenRow";
    private const string SHOWING = "CinemaBooking.Data.Ef.ShowingRow";
    private const string MEMBER = "CinemaBooking.Data.Ef.MemberRow";
    private const string BOOKING = "CinemaBooking.Data.Ef.BookingRow";
    private const string SEAT = "CinemaBooking.Data.Ef.BookedSeatRow";

    // builds the model without opening a connection, then finds one row class in it
    private static IEntityType FindRow(string row_name)
    {
        DbContextOptions<CinemaDbContext> options = new DbContextOptionsBuilder<CinemaDbContext>()
            .UseSqlServer("Server=localhost;Database=NotUsed;Trusted_Connection=True;TrustServerCertificate=True;")
            .Options;
        using CinemaDbContext context = new CinemaDbContext(options);
        IEntityType? row = context.Model.FindEntityType(row_name);
        Assert.IsNotNull(row, row_name + " is not in the model");
        return row;
    }

    [TestMethod]
    [DataRow(FILM, "films")]
    [DataRow(SCREEN, "screens")]
    [DataRow(SHOWING, "showings")]
    [DataRow(MEMBER, "members")]
    [DataRow(BOOKING, "bookings")]
    [DataRow(SEAT, "booked_seats")]
    public void Row_IsMappedToItsTable(string row_name, string table_name)
    {
        Assert.AreEqual(table_name, FindRow(row_name).GetTableName());
    }

    // films, screens and showings keep the id we give them, the other three get it from the database (identity)
    [TestMethod]
    [DataRow(FILM, false)]
    [DataRow(SCREEN, false)]
    [DataRow(SHOWING, false)]
    [DataRow(MEMBER, true)]
    [DataRow(BOOKING, true)]
    [DataRow(SEAT, true)]
    public void Id_IsTheKey_AndTheDatabaseMakesItOnlyWhereTheTableHasAnIdentity(string row_name, bool made_by_database)
    {
        IEntityType row = FindRow(row_name);
        IKey? key = row.FindPrimaryKey();
        Assert.IsNotNull(key, "no primary key");
        Assert.AreEqual("Id", string.Join(",", key.Properties.Select(p => p.Name)));
        ValueGenerated expected = made_by_database ? ValueGenerated.OnAdd : ValueGenerated.Never;
        Assert.AreEqual(expected, row.FindProperty("Id")!.ValueGenerated);
    }

    [TestMethod]
    [DataRow(FILM, "DurationMinutes", "duration_minutes")]
    [DataRow(FILM, "AgeRating", "age_rating")]
    [DataRow(FILM, "PosterFile", "poster_file")]
    [DataRow(FILM, "TrailerUrl", "trailer_url")]
    [DataRow(SCREEN, "RowCount", "row_count")]
    [DataRow(SCREEN, "SeatsPerRow", "seats_per_row")]
    [DataRow(SHOWING, "FilmId", "film_id")]
    [DataRow(SHOWING, "ScreenId", "screen_id")]
    [DataRow(SHOWING, "StartsAt", "starts_at")]
    [DataRow(MEMBER, "LifetimePoints", "lifetime_points")]
    [DataRow(MEMBER, "JoinedAt", "joined_at")]
    [DataRow(MEMBER, "DateOfBirth", "date_of_birth")]
    [DataRow(BOOKING, "ShowingId", "showing_id")]
    [DataRow(BOOKING, "MemberId", "member_id")]
    [DataRow(BOOKING, "GuestName", "guest_name")]
    [DataRow(BOOKING, "PointsEarned", "points_earned")]
    [DataRow(BOOKING, "PointsUsed", "points_used")]
    [DataRow(BOOKING, "CreatedAt", "created_at")]
    [DataRow(SEAT, "BookingId", "booking_id")]
    [DataRow(SEAT, "ShowingId", "showing_id")]
    [DataRow(SEAT, "SeatCode", "seat_code")]
    public void Property_IsMappedToItsColumn(string row_name, string property_name, string column_name)
    {
        IProperty? property = FindRow(row_name).FindProperty(property_name);
        Assert.IsNotNull(property, property_name + " is not in the row class");
        Assert.AreEqual(column_name, property.GetColumnName());
    }

    // every column name in the tables is lowercase with underscores, so no property may keep its C# name
    [TestMethod]
    [DataRow(FILM)]
    [DataRow(SCREEN)]
    [DataRow(SHOWING)]
    [DataRow(MEMBER)]
    [DataRow(BOOKING)]
    [DataRow(SEAT)]
    public void EveryColumn_IsLowerCaseWithUnderscores(string row_name)
    {
        foreach (IProperty property in FindRow(row_name).GetProperties())
        {
            string column_name = property.GetColumnName();
            Assert.IsTrue(Regex.IsMatch(column_name, "^[a-z]+(_[a-z]+)*$"), property.Name + " has the column name " + column_name);
        }
    }

    [TestMethod]
    [DataRow(SHOWING, "FilmId", "films")]
    [DataRow(SHOWING, "ScreenId", "screens")]
    [DataRow(BOOKING, "ShowingId", "showings")]
    [DataRow(BOOKING, "MemberId", "members")]
    [DataRow(SEAT, "BookingId", "bookings")]
    [DataRow(SEAT, "ShowingId", "showings")]
    public void ForeignKey_PointsToTheRightTable(string row_name, string property_name, string table_name)
    {
        IForeignKey? key = FindRow(row_name).GetForeignKeys()
            .FirstOrDefault(k => k.Properties.Count == 1 && k.Properties[0].Name == property_name);
        Assert.IsNotNull(key, "no foreign key on " + property_name);
        Assert.AreEqual(table_name, key.PrincipalEntityType.GetTableName());
    }

    // the same seat cannot be booked twice for one showing, and the other unique rules of cinema.sql
    [TestMethod]
    [DataRow(SEAT, "ShowingId,SeatCode")]
    [DataRow(SHOWING, "ScreenId,StartsAt")]
    [DataRow(MEMBER, "Email")]
    [DataRow(BOOKING, "Reference")]
    [DataRow(SCREEN, "Name")]
    public void UniqueRule_IsMapped(string row_name, string property_names)
    {
        IIndex? index = FindRow(row_name).GetIndexes()
            .FirstOrDefault(i => i.IsUnique && string.Join(",", i.Properties.Select(p => p.Name)) == property_names);
        Assert.IsNotNull(index, "no unique rule on " + property_names);
    }

    // the row classes are plain, EF never follows links between them
    [TestMethod]
    [DataRow(FILM)]
    [DataRow(SCREEN)]
    [DataRow(SHOWING)]
    [DataRow(MEMBER)]
    [DataRow(BOOKING)]
    [DataRow(SEAT)]
    public void Row_HasNoNavigationProperties(string row_name)
    {
        Assert.AreEqual(0, FindRow(row_name).GetNavigations().Count());
    }
}
