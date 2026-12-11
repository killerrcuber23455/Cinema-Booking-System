// the numbers on the admin overview and the staff desk's booking check (card 453) (owner: divyesh)
// AdminOverviewService works out every number, so these tests give it a known day and check what it says
using CinemaBooking.Data;
using CinemaBooking.DataStructures;
using CinemaBooking.Models;
using CinemaBooking.Services;
using CinemaBooking.Tests.Fakes;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CinemaBooking.Tests
{
    [TestClass]
    public class AdminOverviewServiceTests
    {
        // the day every test runs on: Saturday 12 December 2026, 20:15
        private static readonly DateTime NOW = new DateTime(2026, 12, 12, 20, 15, 0);

        private FakeDatabase _database = null!;
        private ShowingTable _showings = null!;
        private AdminOverviewService _service = null!;
        private int _member_id;

        [TestInitialize]
        public void SetUp()
        {
            _database = new FakeDatabase();
            _showings = new ShowingTable();

            HashTable<int, Film> films = new HashTable<int, Film>();
            films.Add(1, new Film(1, "Harbour Lights", "Drama", 2025, 100, 0, "a night at the port", "harbour.jpg"));
            films.Add(2, new Film(2, "Silent Orbit", "Sci-Fi", 2025, 132, 15, "a quiet station", "orbit.jpg"));
            FilmService film_service = new FilmService(films);

            // two showings tonight, one tomorrow
            _showings.AddShowing(new Showing(10, 1, 1, NOW.Date.AddHours(19), 200m, new SeatGrid(8, 12)));
            _showings.AddShowing(new Showing(11, 2, 2, NOW.Date.AddHours(21), 250m, new SeatGrid(8, 12)));
            _showings.AddShowing(new Showing(12, 1, 1, NOW.Date.AddDays(1).AddHours(19), 200m, new SeatGrid(8, 12)));
            _showings.GetGrid(10)!.BookSeats(new[] { "A1", "A2", "A3" });
            _showings.GetGrid(11)!.BookSeats(new[] { "C5" });

            _member_id = _database.SaveMember(new Member(0, "Anya Ramdin", "anya@example.mu", "57001122", Tier.Silver, 640, 1200, NOW.AddYears(-1)));
            _database.SaveMember(new Member(0, "Ravi Bholah", "ravi@example.mu", "57003344", Tier.Standard, 80, 80, NOW.AddMonths(-2)));

            ShowingAdminService showing_admin = new ShowingAdminService(_showings, film_id => film_service.FindById(film_id) != null);
            _service = new AdminOverviewService(_database, showing_admin, film_service, new MemberService(_database), () => NOW);
        }

        private void SaveBooking(string reference, int showing_id, string[] seats, DateTime created_at,
            int points_used = 0, BookingStatus status = BookingStatus.Confirmed, bool member = false)
        {
            _database.SaveBooking(new Booking(0, reference, showing_id, member ? _member_id : (int?)null,
                member ? "" : "Kavi Guest", member ? "" : "kavi@example.mu", member ? "" : "57009988",
                seats, 400m, 40, points_used, status, created_at));
        }

        [TestMethod]
        public void BuildReport_Member_IsRefused()
        {
            string error_message;
            OverviewReport? report = _service.BuildReport(Role.Customer, out error_message);

            Assert.IsNull(report);
            Assert.AreEqual(AdminOverviewService.ADMIN_ONLY_MESSAGE, error_message);
        }

        // card 453: the overview has the sales numbers, so staff at the desk do not get it
        [TestMethod]
        public void BuildReport_Staff_IsRefused()
        {
            string error_message;
            OverviewReport? report = _service.BuildReport(Role.Staff, out error_message);

            Assert.IsNull(report);
            Assert.AreEqual(AdminOverviewService.ADMIN_ONLY_MESSAGE, error_message);
        }

        [TestMethod]
        public void BuildReport_CountsOnlyTodaysConfirmedBookings()
        {
            SaveBooking("ILE-0001", 10, new[] { "A1", "A2" }, NOW.Date.AddHours(11));
            SaveBooking("ILE-0002", 11, new[] { "C5" }, NOW.Date.AddHours(19).AddMinutes(40));
            SaveBooking("ILE-0003", 10, new[] { "A3" }, NOW.Date.AddDays(-1).AddHours(18));
            SaveBooking("ILE-0004", 10, new[] { "B1" }, NOW.Date.AddHours(12), status: BookingStatus.Cancelled);

            string error_message;
            OverviewReport? report = _service.BuildReport(Role.Admin, out error_message);

            Assert.IsNotNull(report);
            Assert.AreEqual("", error_message);
            Assert.AreEqual(2, report.BookingsToday);
        }

        [TestMethod]
        public void BuildReport_PutsEachBookingInItsHour()
        {
            SaveBooking("ILE-0001", 10, new[] { "A1" }, NOW.Date.AddHours(10).AddMinutes(5));
            SaveBooking("ILE-0002", 10, new[] { "A2" }, NOW.Date.AddHours(10).AddMinutes(50));
            SaveBooking("ILE-0003", 11, new[] { "C5" }, NOW.Date.AddHours(19).AddMinutes(40));

            OverviewReport report = _service.BuildReport(Role.Admin, out _)!;

            Assert.AreEqual(AdminOverviewService.HOURS_SHOWN, report.BookingsByHour.Length);
            Assert.AreEqual(2, report.BookingsByHour[0]);
            Assert.AreEqual(1, report.BookingsByHour[19 - AdminOverviewService.FIRST_HOUR]);
        }

        [TestMethod]
        public void BuildReport_AddsUpThePointsUsedToday()
        {
            SaveBooking("ILE-0001", 10, new[] { "A1" }, NOW.Date.AddHours(11), points_used: 100, member: true);
            SaveBooking("ILE-0002", 11, new[] { "C5" }, NOW.Date.AddHours(12), points_used: 200, member: true);
            SaveBooking("ILE-0003", 10, new[] { "A2" }, NOW.Date.AddDays(-1), points_used: 500, member: true);

            OverviewReport report = _service.BuildReport(Role.Admin, out _)!;

            Assert.AreEqual(300, report.PointsUsedToday);
        }

        [TestMethod]
        public void BuildReport_ListsTodaysShowingsWithTheirSeats()
        {
            OverviewReport report = _service.BuildReport(Role.Admin, out _)!;

            Assert.AreEqual(2, report.ShowingsToday);
            Assert.AreEqual(2, report.Today.Length);
            Assert.AreEqual("Harbour Lights", report.Today[0].FilmTitle);
            Assert.AreEqual(3, report.Today[0].SeatsSold);
            Assert.AreEqual(96, report.Today[0].SeatsTotal);
            Assert.AreEqual("Silent Orbit", report.Today[1].FilmTitle);
            Assert.AreEqual(4, report.SeatsSoldToday);
            Assert.AreEqual(192, report.SeatsToday);
        }

        [TestMethod]
        public void BuildReport_CountsTheMembers()
        {
            OverviewReport report = _service.BuildReport(Role.Admin, out _)!;

            Assert.AreEqual(2, report.Members);
        }

        [TestMethod]
        public void BuildReport_ShowsTheNewestBookingsFirstWithTheirFilm()
        {
            SaveBooking("ILE-0001", 10, new[] { "A1" }, NOW.Date.AddHours(11));
            SaveBooking("ILE-0002", 11, new[] { "C5", "C6" }, NOW.Date.AddHours(20));
            SaveBooking("ILE-0003", 10, new[] { "A2" }, NOW.Date.AddHours(15));

            OverviewReport report = _service.BuildReport(Role.Admin, out _)!;

            Assert.AreEqual(3, report.Latest.Length);
            Assert.AreEqual("ILE-0002", report.Latest[0].Reference);
            Assert.AreEqual("Silent Orbit", report.Latest[0].FilmTitle);
            CollectionAssert.AreEqual(new[] { "C5", "C6" }, report.Latest[0].Seats);
            Assert.AreEqual("ILE-0001", report.Latest[2].Reference);
        }

        [TestMethod]
        public void BuildReport_ShowsAtMostFiveLatestBookings()
        {
            for (int index = 1; index <= 7; index++)
            {
                SaveBooking("ILE-000" + index, 10, new[] { "B" + index }, NOW.Date.AddHours(10 + index));
            }

            OverviewReport report = _service.BuildReport(Role.Admin, out _)!;

            Assert.AreEqual(AdminOverviewService.LATEST_SHOWN, report.Latest.Length);
            Assert.AreEqual("ILE-0007", report.Latest[0].Reference);
        }

        [TestMethod]
        public void FindForDesk_Staff_SeesAnyBookingByReference()
        {
            SaveBooking("ILE-4821", 11, new[] { "C5" }, NOW.Date.AddHours(12));

            string error_message;
            DeskBooking? booking = _service.FindForDesk(Role.Staff, "  ile-4821 ", out error_message);

            Assert.IsNotNull(booking);
            Assert.AreEqual("", error_message);
            Assert.AreEqual("ILE-4821", booking.Reference);
            Assert.AreEqual("Silent Orbit", booking.FilmTitle);
            Assert.AreEqual(2, booking.ScreenId);
            Assert.AreEqual("Kavi Guest", booking.Name);
            Assert.AreEqual("Confirmed", booking.Status);
        }

        [TestMethod]
        public void FindForDesk_MemberBooking_ShowsTheMembersName()
        {
            SaveBooking("ILE-4822", 10, new[] { "A1" }, NOW.Date.AddHours(12), member: true);

            DeskBooking booking = _service.FindForDesk(Role.Admin, "ILE-4822", out _)!;

            Assert.AreEqual("Anya Ramdin", booking.Name);
        }

        [TestMethod]
        public void FindForDesk_UnknownReference_SaysSo()
        {
            string error_message;
            DeskBooking? booking = _service.FindForDesk(Role.Staff, "ILE-9999", out error_message);

            Assert.IsNull(booking);
            Assert.AreEqual(AdminOverviewService.NOT_FOUND_MESSAGE, error_message);
        }

        [TestMethod]
        public void FindForDesk_Member_IsRefused()
        {
            SaveBooking("ILE-4821", 11, new[] { "C5" }, NOW.Date.AddHours(12));

            string error_message;
            DeskBooking? booking = _service.FindForDesk(Role.Customer, "ILE-4821", out error_message);

            Assert.IsNull(booking);
            Assert.AreEqual(AdminOverviewService.STAFF_ONLY_MESSAGE, error_message);
        }
    }
}
