// the numbers on the admin overview and the staff desk's booking check (card 453) (owner: divyesh)
// the page only shows what this class works out. today's bookings come from the database,
// the seats of each showing from the showing table everyone shares, the member count from MemberService
using CinemaBooking.Data;
using CinemaBooking.DataStructures;
using CinemaBooking.Models;

namespace CinemaBooking.Services
{
    public class OverviewShowing
    {
        public int ShowingId { get; set; }
        public string FilmTitle { get; set; } = "";
        public DateTime StartsAt { get; set; }
        public int ScreenId { get; set; }
        public int SeatsSold { get; set; }
        public int SeatsTotal { get; set; }
    }

    public class OverviewBooking
    {
        public string Reference { get; set; } = "";
        public string FilmTitle { get; set; } = "";
        public string[] Seats { get; set; } = new string[0];
        public DateTime CreatedAt { get; set; }
    }

    public class OverviewReport
    {
        public int BookingsToday { get; set; }
        public int SeatsSoldToday { get; set; }
        public int SeatsToday { get; set; }
        public int ShowingsToday { get; set; }
        public int Members { get; set; }
        public int PointsUsedToday { get; set; }

        // index 0 is 10:00 to 10:59, the last one is 23:00 to 23:59
        public int[] BookingsByHour { get; set; } = new int[AdminOverviewService.HOURS_SHOWN];

        public OverviewShowing[] Today { get; set; } = new OverviewShowing[0];
        public OverviewBooking[] Latest { get; set; } = new OverviewBooking[0];
    }

    // one booking as the staff desk shows it when a customer gives the reference
    public class DeskBooking
    {
        public string Reference { get; set; } = "";
        public string FilmTitle { get; set; } = "";
        public DateTime StartsAt { get; set; }
        public int ScreenId { get; set; }
        public string[] Seats { get; set; } = new string[0];
        public string Name { get; set; } = "";
        public decimal Total { get; set; }
        public string Status { get; set; } = "";
    }

    public class AdminOverviewService
    {
        public const int FIRST_HOUR = 10;
        public const int HOURS_SHOWN = 14;
        public const int LATEST_SHOWN = 5;

        public const string STAFF_ONLY_MESSAGE = "only staff and admins can see the overview";
        public const string NO_REFERENCE_MESSAGE = "type the booking reference";
        public const string NOT_FOUND_MESSAGE = "there is no booking with this reference";

        private readonly IDatabase _database;
        private readonly ShowingAdminService _showing_admin_service;
        private readonly FilmService _film_service;
        private readonly MemberService _member_service;
        private readonly Func<DateTime> _now;

        public AdminOverviewService(IDatabase database, ShowingAdminService showing_admin_service,
            FilmService film_service, MemberService member_service, Func<DateTime> now)
        {
            _database = database;
            _showing_admin_service = showing_admin_service;
            _film_service = film_service;
            _member_service = member_service;
            _now = now;
        }

        // red step: the numbers are not worked out yet (card 453)
        public OverviewReport? BuildReport(Role role, out string error_message)
        {
            error_message = "";
            return new OverviewReport();
        }

        // red step: the staff desk does not look bookings up yet (card 453)
        public DeskBooking? FindForDesk(Role role, string? reference, out string error_message)
        {
            error_message = "";
            return null;
        }
    }
}
