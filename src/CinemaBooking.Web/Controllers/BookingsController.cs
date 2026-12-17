// booking on the website (card 451): the price before booking, then the booking itself (owner: divyesh)
// my bookings, finding one by reference and cancelling it (card 452)
// every rule stays in C#: BookingService books, LoyaltyService prices, Viewer holds the age lock.
// the page only shows what this controller sends back, it never works out a price itself
using System.Globalization;
using System.Security.Claims;
using CinemaBooking.Data;
using CinemaBooking.DataStructures;
using CinemaBooking.Models;
using CinemaBooking.Services;
using Microsoft.AspNetCore.Mvc;

namespace CinemaBooking.Web.Controllers
{
    [ApiController]
    [Route("api/bookings")]
    public class BookingsController : ControllerBase
    {
        // the same words as BookingService and ShowingsController, so every page says the same thing
        private const string STARTED_MESSAGE = "this showing has already started";
        private const string NO_SEATS_MESSAGE = "pick at least one seat";
        private const string NOT_SAVED_MESSAGE = "the booking could not be saved, please try again";
        private const string MEMBER_ID_CLAIM = "member_id";
        private const char FIRST_ROW = 'A';
        private const string BIRTH_FORMAT = "yyyy-MM-dd";
        // the same words as BookingService.CancelBooking, so a wrong email and a missing reference look the same
        private const string NOT_FOUND_MESSAGE = "no booking found with this reference";

        private readonly ShowingTable _showing_table;
        private readonly FilmService _film_service;
        private readonly BookingService _booking_service;
        private readonly MemberService _member_service;
        private readonly IDatabase _database;

        public BookingsController(ShowingTable showing_table, FilmService film_service,
            BookingService booking_service, MemberService member_service, IDatabase database)
        {
            _database = database;
            _showing_table = showing_table;
            _film_service = film_service;
            _booking_service = booking_service;
            _member_service = member_service;
        }

        // GET api/bookings/quote?showing=10&seats=A1,A2&birth=yyyy-MM-dd&points=100
        // what the booking would cost this visitor, with their tier discount and points. saves nothing
        // a member can ask how much a number of points takes off (card 330), the same rules as the booking
        [HttpGet("quote")]
        public ActionResult<Quote> GetQuote(int showing, string? seats, string? birth, int points = 0)
        {
            Showing? found_showing = _showing_table.FindShowing(showing);
            Film? film = found_showing == null ? null : _film_service.FindById(found_showing.FilmId);
            if (found_showing == null || film == null)
            {
                return NotFound();
            }

            string[] seat_codes = SplitSeats(seats);
            string error_message;
            if (!CanBookHere(found_showing, film, seat_codes, birth, out error_message))
            {
                return BadRequest(new { message = error_message });
            }

            // a guest has no tier and earns no points, a member brings their own tier
            Member? member = SignedInMember();
            Tier tier = member == null ? Tier.Standard : member.Tier;
            decimal ticket_total = found_showing.Price * seat_codes.Length;
            decimal after_tier = LoyaltyService.ApplyTierDiscount(ticket_total, tier);
            int balance = member == null ? 0 : member.Points;
            if (member == null && points != 0)
            {
                return BadRequest(new { message = BookingService.ONLY_MEMBERS_POINTS_TEXT });
            }
            if (!LoyaltyService.IsPointsUseValid(points, balance, after_tier, out error_message))
            {
                return BadRequest(new { message = error_message });
            }
            decimal total = LoyaltyService.ApplyPointsDiscount(after_tier, points);

            Quote quote = new Quote
            {
                ShowingId = found_showing.Id,
                FilmId = film.Id,
                FilmTitle = film.Title,
                AgeRating = film.AgeRating,
                StartsAt = found_showing.StartsAt,
                ScreenId = found_showing.ScreenId,
                Price = found_showing.Price,
                Seats = seat_codes,
                SeatCount = seat_codes.Length,
                TicketTotal = ticket_total,
                DiscountPercent = member == null ? 0m : LoyaltyService.TierDiscountPercent(tier),
                AfterTier = after_tier,
                PointsToUse = points,
                PointsDiscount = LoyaltyService.PointsDiscount(points),
                PointsBalance = balance,
                MaxPointsToUse = MaxPointsToUse(balance, after_tier),
                Total = total,
                PointsEarned = member == null ? 0 : LoyaltyService.PointsEarned(total, tier),
                Viewer = Viewer.From(User, birth).Kind,
                Tier = member == null ? "" : tier.ToString(),
                Name = member == null ? "" : member.Name,
                Email = member == null ? "" : member.Email
            };
            return quote;
        }

        // POST api/bookings
        // books the seats through BookingService. a signed in member books as themselves,
        // anyone else must give a name, an email and a phone number
        [HttpPost]
        public ActionResult<Ticket> Book(BookingForm form)
        {
            Showing? found_showing = _showing_table.FindShowing(form.ShowingId);
            Film? film = found_showing == null ? null : _film_service.FindById(found_showing.FilmId);
            if (found_showing == null || film == null)
            {
                return NotFound();
            }

            string[] seat_codes = CleanSeats(form.Seats);

            // the age lock is checked here too, so editing the page cannot get round it
            Viewer viewer = Viewer.From(User, form.Birth);
            if (!viewer.CanBook(film.AgeRating))
            {
                return BadRequest(new { message = Viewer.LockMessageFor(film.AgeRating) });
            }

            Member? member = SignedInMember();
            int? member_id = member == null ? null : member.Id;
            string guest_name = member == null ? (form.GuestName ?? "").Trim() : "";
            string guest_email = member == null ? (form.GuestEmail ?? "").Trim() : "";
            string guest_phone = member == null ? (form.GuestPhone ?? "").Trim() : "";

            Booking? booking;
            string error_message;
            bool is_booked;
            try
            {
                // card 330: a member may pay part with points, BookingService checks the balance and the total again
                int points_to_use = member == null ? 0 : form.PointsToUse;
                if (viewer.SeesEverything)
                {
                    // staff and admin book for people at the counter and check the age there, so the core skips it
#pragma warning disable CS0618
                    is_booked = _booking_service.BookSeats(RoleOfVisitor(), member_id, guest_name, guest_email, guest_phone,
                        found_showing.Id, seat_codes, points_to_use, out booking, out error_message);
#pragma warning restore CS0618
                }
                else
                {
                    // BookingService checks the age again (card 507): a member's from the account, a guest's from the form
                    DateTime? guest_date_of_birth = member == null ? ParseBirth(form.Birth) : null;
                    is_booked = _booking_service.BookSeats(RoleOfVisitor(), member_id, guest_name, guest_email, guest_phone,
                        found_showing.Id, seat_codes, points_to_use, guest_date_of_birth, out booking, out error_message);
                }
            }
            catch (Exception)
            {
                // the database failed, BookingService has already given the seats back
                return StatusCode(StatusCodes.Status500InternalServerError, new { message = NOT_SAVED_MESSAGE });
            }

            if (!is_booked || booking == null)
            {
                return BadRequest(new { message = error_message });
            }

            Ticket ticket = new Ticket
            {
                Reference = booking.Reference,
                FilmId = film.Id,
                FilmTitle = film.Title,
                PosterFile = film.PosterFile,
                StartsAt = found_showing.StartsAt,
                ScreenId = found_showing.ScreenId,
                Seats = booking.Seats,
                Total = booking.Total,
                PointsEarned = booking.PointsEarned,
                Name = member == null ? booking.GuestName : member.Name,
                Email = member == null ? booking.GuestEmail : member.Email
            };
            return ticket;
        }

        // GET api/bookings/mine
        // the signed in member's own bookings, newest first. 401 for anyone who is not a member.
        // the database is awaited, so the request holds no thread while sql server reads (card 479)
        [HttpGet("mine")]
        public async Task<ActionResult<BookingView[]>> Mine()
        {
            Member? member = SignedInMember();
            if (member == null)
            {
                return Unauthorized(new { message = "sign in to see your bookings" });
            }

            Booking[] bookings = await _database.GetBookingsForMemberAsync(member.Id);
            BookingView[] views = new BookingView[bookings.Length];
            for (int index = 0; index < bookings.Length; index++)
            {
                // newest first, so the last booking made is at the top of the page
                views[bookings.Length - 1 - index] = ViewOf(bookings[index]);
            }
            return views;
        }

        // GET api/bookings/find?reference=CB-XXXXXX&email=...
        // a guest finds their booking with the reference and the email on it, a member finds their own,
        // staff and admin find any. a wrong email gets the same answer as a missing reference
        [HttpGet("find")]
        public ActionResult<BookingView> Find(string? reference, string? email)
        {
            string clean_reference = (reference ?? "").Trim().ToUpperInvariant();
            string error_message;
            Booking? booking = Booking.IsValidReference(clean_reference, out error_message)
                ? _database.FindBooking(clean_reference)
                : null;

            if (booking == null || !MaySee(booking, email))
            {
                return NotFound(new { message = NOT_FOUND_MESSAGE });
            }
            return ViewOf(booking);
        }

        // POST api/bookings/CB-XXXXXX/cancel   { email }
        // BookingService decides who may cancel, frees the seats and gives back the points
        [HttpPost("{reference}/cancel")]
        public ActionResult<BookingView> Cancel(string reference, CancelForm form)
        {
            string clean_reference = (reference ?? "").Trim().ToUpperInvariant();
            Member? member = SignedInMember();
            int? member_id = member == null ? null : member.Id;

            string error_message;
            if (!_booking_service.CancelBooking(RoleOfVisitor(), member_id, (form.Email ?? "").Trim(), clean_reference,
                out error_message))
            {
                return BadRequest(new { message = error_message });
            }

            Booking? cancelled = _database.FindBooking(clean_reference);
            if (cancelled == null)
            {
                return NotFound(new { message = NOT_FOUND_MESSAGE });
            }
            return ViewOf(cancelled);
        }

        // ---------- checks ----------

        // the same checks as BookingService, done before anything is priced:
        // the showing has not started, the visitor is old enough, and every seat is real and free
        private bool CanBookHere(Showing showing, Film film, string[] seat_codes, string? birth, out string error_message)
        {
            if (showing.StartsAt <= DateTime.Now)
            {
                error_message = STARTED_MESSAGE;
                return false;
            }
            if (!Viewer.From(User, birth).CanBook(film.AgeRating))
            {
                error_message = Viewer.LockMessageFor(film.AgeRating);
                return false;
            }
            if (seat_codes.Length == 0)
            {
                error_message = NO_SEATS_MESSAGE;
                return false;
            }
            if (!Booking.IsValidSeats(seat_codes, out error_message))
            {
                return false;
            }

            SeatGrid grid = showing.SeatGrid;
            for (int index = 0; index < seat_codes.Length; index++)
            {
                if (!IsOnThisScreen(seat_codes[index], grid))
                {
                    error_message = "seat " + seat_codes[index] + " is not on this screen";
                    return false;
                }
                if (!grid.IsSeatFree(seat_codes[index]))
                {
                    error_message = "seat " + seat_codes[index] + " is already taken";
                    return false;
                }
            }
            error_message = "";
            return true;
        }

        // the guest's date of birth from the form, or null when it is missing or not a date
        private static DateTime? ParseBirth(string? birth)
        {
            DateTime date_of_birth;
            if (string.IsNullOrWhiteSpace(birth)
                || !DateTime.TryParseExact(birth.Trim(), BIRTH_FORMAT, CultureInfo.InvariantCulture, DateTimeStyles.None, out date_of_birth))
            {
                return null;
            }
            return date_of_birth;
        }

        // a seat code like C5: a row letter inside the screen, then a seat number inside the row
        private static bool IsOnThisScreen(string seat_code, SeatGrid grid)
        {
            if (seat_code.Length < 2)
            {
                return false;
            }
            int row = seat_code[0] - FIRST_ROW;
            int seat_number;
            if (!int.TryParse(seat_code.Substring(1), out seat_number))
            {
                return false;
            }
            return row >= 0 && row < grid.Rows && seat_number >= 1 && seat_number <= grid.SeatsPerRow;
        }

        // "A1, a2" becomes A1 and A2
        private static string[] SplitSeats(string? seats)
        {
            if (string.IsNullOrWhiteSpace(seats))
            {
                return new string[0];
            }
            return CleanSeats(seats.Split(','));
        }

        // trims and upper-cases each code and drops empty ones
        private static string[] CleanSeats(string[]? seats)
        {
            if (seats == null)
            {
                return new string[0];
            }
            int count = 0;
            for (int index = 0; index < seats.Length; index++)
            {
                if (!string.IsNullOrWhiteSpace(seats[index]))
                {
                    count++;
                }
            }
            string[] clean = new string[count];
            int next = 0;
            for (int index = 0; index < seats.Length; index++)
            {
                if (!string.IsNullOrWhiteSpace(seats[index]))
                {
                    clean[next] = seats[index].Trim().ToUpperInvariant();
                    next++;
                }
            }
            return clean;
        }

        // ---------- who is asking ----------

        // the role from the sign in cookie, a visitor who has not signed in is a guest
        private Role RoleOfVisitor()
        {
            if (User.Identity == null || !User.Identity.IsAuthenticated)
            {
                return Role.Guest;
            }
            Role role;
            if (Enum.TryParse(User.FindFirstValue(ClaimTypes.Role), out role))
            {
                return role;
            }
            return Role.Guest;
        }

        // the signed in member, read again so the tier is up to date. staff and admin have no member
        private Member? SignedInMember()
        {
            int member_id;
            if (User.Identity == null || !User.Identity.IsAuthenticated
                || !int.TryParse(User.FindFirstValue(MEMBER_ID_CLAIM), out member_id))
            {
                return null;
            }
            return _member_service.ReloadMember(member_id);
        }

        // the same rule as BookingService uses for cancelling: staff and admin see any booking,
        // a member their own, a guest a guest booking whose email matches (capital letters ignored)
        private bool MaySee(Booking booking, string? email)
        {
            Role role = RoleOfVisitor();
            if (role == Role.Staff || role == Role.Admin)
            {
                return true;
            }

            Member? member = SignedInMember();
            if (member != null && booking.MemberId == member.Id)
            {
                return true;
            }

            if (string.IsNullOrWhiteSpace(email))
            {
                return false;
            }
            return booking.IsGuest
                && string.Equals(booking.GuestEmail, email.Trim(), StringComparison.OrdinalIgnoreCase);
        }

        // one booking as the pages show it, with the film and the showing it belongs to
        private BookingView ViewOf(Booking booking)
        {
            Showing? showing = _showing_table.FindShowing(booking.ShowingId);
            Film? film = showing == null ? null : _film_service.FindById(showing.FilmId);

            return new BookingView
            {
                Reference = booking.Reference,
                FilmTitle = film == null ? "" : film.Title,
                StartsAt = showing == null ? booking.CreatedAt : showing.StartsAt,
                ScreenId = showing == null ? 0 : showing.ScreenId,
                Seats = booking.Seats,
                Total = booking.Total,
                PointsEarned = booking.PointsEarned,
                Status = booking.Status.ToString(),
                CanCancel = booking.Status == BookingStatus.Confirmed && showing != null && showing.StartsAt > DateTime.Now
            };
        }

        // the most points this booking can take, in whole blocks of 100, never more than the balance or the amount to pay
        private static int MaxPointsToUse(int balance, decimal amount_after_tier)
        {
            int points = (balance / LoyaltyService.POINTS_PER_BLOCK) * LoyaltyService.POINTS_PER_BLOCK;
            while (points > 0 && LoyaltyService.PointsDiscount(points) > amount_after_tier)
            {
                points = points - LoyaltyService.POINTS_PER_BLOCK;
            }
            return points;
        }

        // ---------- what goes in and out ----------

        public class BookingForm
        {
            public int ShowingId { get; set; }
            public string[]? Seats { get; set; }
            public string? GuestName { get; set; }
            public string? GuestEmail { get; set; }
            public string? GuestPhone { get; set; }
            public string? Birth { get; set; }
            public int PointsToUse { get; set; }
        }

        public class CancelForm
        {
            public string? Email { get; set; }
        }

        public class BookingView
        {
            public string Reference { get; set; } = "";
            public string FilmTitle { get; set; } = "";
            public DateTime StartsAt { get; set; }
            public int ScreenId { get; set; }
            public string[] Seats { get; set; } = new string[0];
            public decimal Total { get; set; }
            public int PointsEarned { get; set; }
            public string Status { get; set; } = "";
            public bool CanCancel { get; set; }
        }

        public class Quote
        {
            public int ShowingId { get; set; }
            public int FilmId { get; set; }
            public string FilmTitle { get; set; } = "";
            public int AgeRating { get; set; }
            public DateTime StartsAt { get; set; }
            public int ScreenId { get; set; }
            public decimal Price { get; set; }
            public string[] Seats { get; set; } = new string[0];
            public int SeatCount { get; set; }
            public decimal TicketTotal { get; set; }
            public decimal DiscountPercent { get; set; }
            public decimal AfterTier { get; set; }
            public int PointsToUse { get; set; }
            public decimal PointsDiscount { get; set; }
            public int PointsBalance { get; set; }
            public int MaxPointsToUse { get; set; }
            public decimal Total { get; set; }
            public int PointsEarned { get; set; }
            public string Viewer { get; set; } = "guest";
            public string Tier { get; set; } = "";
            public string Name { get; set; } = "";
            public string Email { get; set; } = "";
        }

        public class Ticket
        {
            public string Reference { get; set; } = "";
            public int FilmId { get; set; }
            public string FilmTitle { get; set; } = "";
            // the poster picture of the film, empty when it has none (card 456)
            public string PosterFile { get; set; } = "";
            public DateTime StartsAt { get; set; }
            public int ScreenId { get; set; }
            public string[] Seats { get; set; } = new string[0];
            public decimal Total { get; set; }
            public int PointsEarned { get; set; }
            public string Name { get; set; } = "";
            public string Email { get; set; } = "";
        }
    }
}
