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
        public const string ADMIN_ONLY_MESSAGE = "only an admin can see the overview";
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

        // everything the overview shows for today. it has the sales numbers, so only an admin gets it (card 453)
        public OverviewReport? BuildReport(Role role, out string error_message)
        {
            if (role != Role.Admin)
            {
                error_message = ADMIN_ONLY_MESSAGE;
                return null;
            }

            DateTime now = _now();
            DateTime today = now.Date;
            OverviewReport report = new OverviewReport();

            // today's bookings, newest first. a cancelled booking does not count
            Booking[] since_midnight = _database.GetBookingsSince(today);
            ChainList<Booking> kept = new ChainList<Booking>();
            for (int index = 0; index < since_midnight.Length; index++)
            {
                Booking booking = since_midnight[index];
                if (booking.Status != BookingStatus.Confirmed || booking.CreatedAt.Date != today)
                {
                    continue;
                }

                report.BookingsToday++;
                report.PointsUsedToday += booking.PointsUsed;

                int hour_index = booking.CreatedAt.Hour - FIRST_HOUR;
                if (hour_index >= 0 && hour_index < HOURS_SHOWN)
                {
                    report.BookingsByHour[hour_index]++;
                }
                kept.Add(booking);
            }
            report.Latest = NewestBookings(kept.ListAll());

            // today's showings with how full they are, earliest first
            Showing[] showings = _showing_admin_service.ListShowings();
            ChainList<OverviewShowing> today_showings = new ChainList<OverviewShowing>();
            for (int index = 0; index < showings.Length; index++)
            {
                Showing showing = showings[index];
                if (showing.StartsAt.Date != today)
                {
                    continue;
                }

                int total = showing.SeatGrid.Rows * showing.SeatGrid.SeatsPerRow;
                int sold = CountTakenSeats(showing.SeatGrid);
                report.SeatsToday += total;
                report.SeatsSoldToday += sold;
                report.ShowingsToday++;
                today_showings.Add(new OverviewShowing
                {
                    ShowingId = showing.Id,
                    FilmTitle = TitleOf(showing.FilmId),
                    StartsAt = showing.StartsAt,
                    ScreenId = showing.ScreenId,
                    SeatsSold = sold,
                    SeatsTotal = total
                });
            }
            report.Today = InOrder(today_showings.ListAll());

            string members_message;
            report.Members = _member_service.GetAllMembers(role, out members_message).Length;

            error_message = "";
            return report;
        }

        // the staff desk: any booking by its reference, with no email needed because staff see the customer
        public DeskBooking? FindForDesk(Role role, string? reference, out string error_message)
        {
            if (!IsStaff(role))
            {
                error_message = STAFF_ONLY_MESSAGE;
                return null;
            }

            string clean = (reference ?? "").Trim().ToUpperInvariant();
            if (clean == "")
            {
                error_message = NO_REFERENCE_MESSAGE;
                return null;
            }

            Booking? booking = _database.FindBooking(clean);
            if (booking == null)
            {
                error_message = NOT_FOUND_MESSAGE;
                return null;
            }

            DeskBooking desk = new DeskBooking
            {
                Reference = booking.Reference,
                Seats = booking.Seats,
                Total = booking.Total,
                Status = booking.Status.ToString(),
                Name = NameOf(booking)
            };

            Showing? showing = FindShowing(booking.ShowingId);
            if (showing != null)
            {
                desk.FilmTitle = TitleOf(showing.FilmId);
                desk.StartsAt = showing.StartsAt;
                desk.ScreenId = showing.ScreenId;
            }

            error_message = "";
            return desk;
        }

        private static bool IsStaff(Role role)
        {
            return role == Role.Staff || role == Role.Admin;
        }

        private string TitleOf(int film_id)
        {
            Film? film = _film_service.FindById(film_id);
            return film == null ? "" : film.Title;
        }

        private Showing? FindShowing(int showing_id)
        {
            Showing[] showings = _showing_admin_service.ListShowings();
            for (int index = 0; index < showings.Length; index++)
            {
                if (showings[index].Id == showing_id)
                {
                    return showings[index];
                }
            }
            return _database.FindShowingForDisplay(showing_id);
        }

        private string NameOf(Booking booking)
        {
            if (booking.MemberId == null)
            {
                return booking.GuestName;
            }
            Member? member = _database.GetMemberById(booking.MemberId.Value);
            return member == null ? "" : member.Name;
        }

        // the newest few bookings, by the time they were made
        private OverviewBooking[] NewestBookings(Booking[] bookings)
        {
            // insertion sort, newest first
            for (int sorted_end = 1; sorted_end < bookings.Length; sorted_end++)
            {
                Booking current = bookings[sorted_end];
                int compare_index = sorted_end - 1;
                while (compare_index >= 0 && bookings[compare_index].CreatedAt < current.CreatedAt)
                {
                    bookings[compare_index + 1] = bookings[compare_index];
                    compare_index--;
                }
                bookings[compare_index + 1] = current;
            }

            int count = Math.Min(LATEST_SHOWN, bookings.Length);
            OverviewBooking[] newest = new OverviewBooking[count];
            for (int index = 0; index < count; index++)
            {
                Booking booking = bookings[index];
                Showing? showing = FindShowing(booking.ShowingId);
                newest[index] = new OverviewBooking
                {
                    Reference = booking.Reference,
                    FilmTitle = showing == null ? "" : TitleOf(showing.FilmId),
                    Seats = booking.Seats,
                    CreatedAt = booking.CreatedAt
                };
            }
            return newest;
        }

        // ListShowings is already earliest first, ChainList gives them back newest added first
        private static OverviewShowing[] InOrder(OverviewShowing[] reversed)
        {
            OverviewShowing[] ordered = new OverviewShowing[reversed.Length];
            for (int index = 0; index < reversed.Length; index++)
            {
                ordered[index] = reversed[reversed.Length - 1 - index];
            }
            return ordered;
        }

        private static int CountTakenSeats(SeatGrid grid)
        {
            int taken = 0;
            for (int row = 0; row < grid.Rows; row++)
            {
                char row_letter = (char)('A' + row);
                for (int seat_number = 1; seat_number <= grid.SeatsPerRow; seat_number++)
                {
                    if (!grid.IsSeatFree(row_letter.ToString() + seat_number))
                    {
                        taken++;
                    }
                }
            }
            return taken;
        }
    }
}
