//booking rules: book seats, make reference and work out the total(owner: shankar)
using CinemaBooking.Models;
using CinemaBooking.Data;
using CinemaBooking.DataStructures;
using CinemaBooking.Agent;
using System;

namespace CinemaBooking.Services
{
    public class BookingService
    {
        //card 330: a guest has no points to use
        public const string ONLY_MEMBERS_POINTS_TEXT = "only members can use points";

        //screen size from row A to H and seats 1 to 12
        private const char FIRST_ROW_LETTER = 'A';
        private const char LAST_ROW_LETTER = 'H';
        private const int SEATS_PER_ROW = 12;

        //reference doesnt use 0 o 1 I because they look similar
        private const string REFERENCE_PREFIX = "CB-";
        private const int REFERENCE_LENGTH = 6;
        private const string REFERENCE_CHARS = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
        private const int MAX_REFERENCE_TRIES = 20;

        //random generator for whole service
        private static readonly Random _random = new Random();

        //one lock for every change to a seat grid. the app makes one BookingService,
        //static is a safeguard in case a test makes two
        private static readonly object _seat_lock = new object();

        //the database and the showings table are given to us, we do not create them here
        private readonly IDatabase _database;
        private readonly ShowingTable _showing_table;

        //the clock, given so a test can fix the time. the real program uses the computer clock
        private readonly Func<DateTime> _now;

        public BookingService(IDatabase database, ShowingTable showing_table)
            : this(database, showing_table, () => DateTime.Now)
        {
        }

        public BookingService(IDatabase database, ShowingTable showing_table, Func<DateTime> now)
        {
            _database = database;
            _showing_table = showing_table;
            _now = now;
        }

        //card 507: the same as the call below, and a film is refused when the person booking is younger than its age rating
        //a member's age comes from the account, a guest's from guest_date_of_birth
        public bool BookSeats(Role role, int? member_id, string guest_name, string guest_email,
            string guest_phone, int showing_id, string[] seat_codes, int points_to_use,
            DateTime? guest_date_of_birth, out Booking? booking, out string error_message)
        {
            return BookSeatsCore(role, member_id, guest_name, guest_email, guest_phone, showing_id,
                seat_codes, points_to_use, true, guest_date_of_birth, out booking, out error_message);
        }

        //book seats
        //true with the booking, false with a message
        //the old call, no age check, so nothing that already books has to change
        [Obsolete("use the overload with guest_date_of_birth")]
        public bool BookSeats(Role role, int? member_id, string guest_name, string guest_email,
            string guest_phone, int showing_id, string[] seat_codes, int points_to_use,
            out Booking? booking, out string error_message)
        {
            return BookSeatsCore(role, member_id, guest_name, guest_email, guest_phone, showing_id,
                seat_codes, points_to_use, false, null, out booking, out error_message);
        }

        //the booking itself, the age check only runs when check_age is true
        private bool BookSeatsCore(Role role, int? member_id, string guest_name, string guest_email,
            string guest_phone, int showing_id, string[] seat_codes, int points_to_use,
            bool check_age, DateTime? guest_date_of_birth, out Booking? booking, out string error_message)
        {
            booking = null;
            error_message = "";

            //role check
            if (!CanBook(role))
            {
                error_message = "your role isnt allowed to book seats";
                return false;
            }

            //check what the form sent
            if (!AreBookingDetailsValid(member_id, guest_name, guest_email, guest_phone,
                showing_id, seat_codes, points_to_use, out error_message))
            {
                return false;
            }

            //the showing must exist, it holds the price and the seat grid
            Showing? showing = _showing_table.FindShowing(showing_id);
            if (showing == null)
            {
                error_message = "this showing does not exist";
                return false;
            }

            //a showing that has started (or starts this minute) cannot be booked, the film page shows it as "started"
            if (showing.StartsAt <= _now())
            {
                error_message = "this showing has already started";
                return false;
            }
            SeatGrid grid = showing.SeatGrid;

            //check every seat before booking any, so a taken seat refuses the whole booking
            for (int index = 0; index < seat_codes.Length; index++)
            {
                if (!grid.IsSeatFree(seat_codes[index]))
                {
                    error_message = "seat " + seat_codes[index] + " is already taken";
                    return false;
                }
            }

            //a guest has no tier and no points, a member brings their own tier and points
            bool is_guest = !member_id.HasValue;
            Tier tier = Tier.Standard;
            DateTime? date_of_birth = guest_date_of_birth;
            int points_balance = 0;
            if (member_id.HasValue)
            {
                Member? member = FindMember(member_id.Value);
                if (member == null)
                {
                    error_message = "member not found";
                    return false;
                }
                tier = member.Tier;
                date_of_birth = member.DateOfBirth;
                points_balance = member.Points;
            }

            //card 507: nobody younger than the film's rating can book it, members and guests alike
            //a member's age comes from the account, a guest's from the date of birth typed for this booking
            if (check_age)
            {
                int age_rating = _database.GetFilmAgeRating(showing.FilmId);
                if (!AgeRule.CanBook(date_of_birth, age_rating, _now(), out error_message))
                {
                    return false;
                }
            }

            //money and points: the tier discount first, then the points discount (card 330, loyalty-rules.md steps 2 to 4)
            //points are earned on what is left to pay
            decimal amount_after_tier = AmountPaid(showing.Price, seat_codes.Length, tier);
            if (!LoyaltyService.IsPointsUseValid(points_to_use, points_balance, amount_after_tier, out error_message))
            {
                return false;
            }
            decimal amount_paid = LoyaltyService.ApplyPointsDiscount(amount_after_tier, points_to_use);
            int points_earned = PointsForBooking(is_guest, amount_paid, tier);

            //the reference
            string reference;
            if (!TryMakeUniqueReference(out reference, out error_message))
            {
                return false;
            }

            //build the booking, the id is 0 until the database gives us the real one
            Booking new_booking = new Booking(0, reference, showing_id, member_id, guest_name,
                guest_email, guest_phone, seat_codes, amount_paid, points_earned, points_to_use,
                BookingStatus.Confirmed, DateTime.Now);
            //book the seats in the grid, all or nothing
            //the lock is short: only the grid check and write are inside it, no database and no window
            bool is_booked;
            lock (_seat_lock)
            {
                is_booked = grid.BookSeats(seat_codes);
            }
            if (!is_booked)
            {
                error_message = "one of the seats was just taken, please choose again";
                return false;
            }

            //save outside the lock, it is a slow database call
            //the database is the last guard against a double booking, -1 means a seat is taken
            int new_id;
            try
            {
                new_id = _database.SaveBooking(new_booking);
            }
            catch
            {
                //the database failed, give the seats back and pass the error on
                lock (_seat_lock)
                {
                    grid.FreeSeats(seat_codes);
                }
                throw;
            }

            if (new_id <= 0)
            {
                lock (_seat_lock)
                {
                    grid.FreeSeats(seat_codes);
                }
                ReloadTakenSeats(showing_id, grid);
                error_message = "one of the seats was just taken, please choose again";
                return false;
            }
            new_booking.Id = new_id;

            booking = new_booking;
            error_message = "";
            return true;
        }

        //no date of birth given: a guest then only gets all-ages films, a member still uses the account
        public bool PrepareBooking(Role role, int? member_id, int showing_id, string[] seat_codes,
            out BookingProposal? proposal, out string error_message)
        {
            return PrepareBooking(role, member_id, showing_id, seat_codes, null, out proposal, out error_message);
        }

        //prices a booking for the user to confirm, saves nothing
        public bool PrepareBooking(Role role, int? member_id, int showing_id, string[] seat_codes,
            DateTime? guest_date_of_birth, out BookingProposal? proposal, out string error_message)
        {
            proposal = null;

            if (!CanBook(role))
            {
                error_message = "your role isnt allowed to book seats";
                return false;
            }
            if (!Booking.IsValidShowingId(showing_id, out error_message)) return false;
            if (!Booking.IsValidMemberId(member_id, out error_message)) return false;
            if (!Booking.IsValidSeats(seat_codes, out error_message)) return false;
            for (int index = 0; index < seat_codes.Length; index++)
            {
                if (!IsSeatOnScreen(seat_codes[index], out error_message)) return false;

                //BookSeats finds a repeat when it books the grid, we never book so we check here
                for (int earlier = 0; earlier < index; earlier++)
                {
                    if (seat_codes[earlier] == seat_codes[index])
                    {
                        error_message = "seat " + seat_codes[index] + " is listed twice";
                        return false;
                    }
                }
            }

            Showing? showing = _showing_table.FindShowing(showing_id);
            if (showing == null)
            {
                error_message = "this showing does not exist";
                return false;
            }
            if (showing.StartsAt <= _now())
            {
                error_message = "this showing has already started";
                return false;
            }
            for (int index = 0; index < seat_codes.Length; index++)
            {
                if (!showing.SeatGrid.IsSeatFree(seat_codes[index]))
                {
                    error_message = "seat " + seat_codes[index] + " is already taken";
                    return false;
                }
            }

            Tier tier = Tier.Standard;
            DateTime? date_of_birth = guest_date_of_birth;
            if (member_id.HasValue)
            {
                Member? member = FindMember(member_id.Value);
                if (member == null)
                {
                    error_message = "member not found";
                    return false;
                }
                tier = member.Tier;
                date_of_birth = member.DateOfBirth;
            }

            //card 507: the same rating and the same rule as BookSeats
            int age_rating = _database.GetFilmAgeRating(showing.FilmId);
            if (age_rating > 0 && !date_of_birth.HasValue)
            {
                error_message = "this film is rated " + age_rating + ", enter your date of birth on the sign-in page";
                return false;
            }
            if (!AgeRule.CanBook(date_of_birth, age_rating, _now(), out error_message))
            {
                return false;
            }

            //same two helpers as BookSeats, so the price shown is the price charged
            decimal amount_paid = AmountPaid(showing.Price, seat_codes.Length, tier);
            int points_earned = PointsForBooking(!member_id.HasValue, amount_paid, tier);
            decimal discount = showing.Price * seat_codes.Length - amount_paid;

            //no film title here, this service has no film list
            proposal = new BookingProposal(showing_id, "", showing.StartsAt, seat_codes,
                amount_paid, discount, points_earned, 0);
            error_message = "";
            return true;
        }

        //another pc booked a seat, so get the taken seats from the database and mark them in our grid
        //if the database is down, leave the grid as it is
        private void ReloadTakenSeats(int showing_id, SeatGrid grid)
        {
            string[] taken_seats;
            try
            {
                taken_seats = _database.GetTakenSeats(showing_id);
            }
            catch
            {
                return;
            }

            lock (_seat_lock)
            {
                for (int index = 0; index < taken_seats.Length; index++)
                {
                    if (grid.IsSeatFree(taken_seats[index]))
                    {
                        grid.BookSeats(new string[] { taken_seats[index] });
                    }
                }
            }
        }

        //what customer pays, price for every seat followed by tier discount
        //guest has no tier so Tier.Standard for a guest
        private static decimal AmountPaid(decimal showing_price, int seat_count, Tier tier)
        {
            decimal ticket_total = showing_price * seat_count;
            return LoyaltyService.ApplyTierDiscount(ticket_total, tier);
        }

        //points earned on amount paid, guest doesnt earn points
        private static int PointsForBooking(bool is_guest, decimal amount_paid, Tier tier)
        {
            if (is_guest) return 0;
            return LoyaltyService.PointsEarned(amount_paid, tier);
        }

        //cancel a booking, free the seats and fix the member's points
        //true when cancelled, false with a message
        public bool CancelBooking(Role role, int? acting_member_id, string guest_email, string reference,
            out string error_message)
        {
            error_message = "";

            //role check
            if (!CanCancel(role))
            {
                error_message = "your role isnt allowed to cancel bookings";
                return false;
            }

            if (!Booking.IsValidReference(reference, out error_message))
            {
                return false;
            }

            //find the booking, the seats and the points it earned come with it
            Booking? booking = _database.FindBooking(reference);
            if (booking == null)
            {
                error_message = "no booking found with this reference";
                return false;
            }

            if (!MayCancelThisBooking(role, acting_member_id, guest_email, booking))
            {
                //a guest gets the same message as not found...
                error_message = role == Role.Guest
                    ? "no booking found with this reference"
                    : "you can only cancel your own booking";
                return false;
            }

            //early check so user gets a clear message
            if (booking.Status == BookingStatus.Cancelled)
            {
                error_message = "this booking is already cancelled";
                return false;
            }

            //read the member before changing anything, so a missing member stops us early
            Member? member = null;
            if (booking.MemberId.HasValue)
            {
                member = FindMember(booking.MemberId.Value);
                if (member == null)
                {
                    error_message = "member not found";
                    return false;
                }
            }

            //the booking and the member's points change in one transaction, so if the database fails nothing was changed
            bool is_cancelled;
            try
            {
                is_cancelled = _database.CancelBooking(booking.Id);
            }
            catch
            {
                error_message = "the booking could not be cancelled, please try again";
                return false;
            }

            //the database is the real guard against cancelling twice, false means already cancelled
            if (!is_cancelled)
            {
                error_message = "this booking is already cancelled";
                return false;
            }

            //free the seats in the grid, if the showing is not loaded there is no grid to fix
            Showing? showing = _showing_table.FindShowing(booking.ShowingId);
            if (showing != null)
            {
                lock (_seat_lock)
                {
                    showing.SeatGrid.FreeSeats(booking.Seats);
                }
            }


            return true;
        }

        //looks for one member by id, null if there is none
        private Member? FindMember(int member_id)
        {
            return _database.GetMemberById(member_id);
        }

        //all roles can book
        private static bool CanBook(Role role)
        {
            return role == Role.Guest || role == Role.Customer || role == Role.Staff || role == Role.Admin;
        }

        //all roles can cancel, but see MayCancelThisBooking for whose booking
        private static bool CanCancel(Role role)
        {
            return role == Role.Guest || role == Role.Customer || role == Role.Staff || role == Role.Admin;
        }


        //staff and admin can cancel any booking, a customer only their own,
        //a guest only a guest booking whose saved email matches (capital letters ignored)
        private static bool MayCancelThisBooking(Role role, int? acting_member_id, string guest_email, Booking booking)
        {
            if (role == Role.Staff || role == Role.Admin) return true;
            if (role == Role.Customer) return acting_member_id.HasValue && booking.MemberId == acting_member_id;

            //an empty email never matches
            if (string.IsNullOrWhiteSpace(guest_email)) return false;
            return booking.IsGuest
                && string.Equals(booking.GuestEmail, guest_email.Trim(), StringComparison.OrdinalIgnoreCase);
        }

        //checks one seat is on our screens, rows A to H and seats 1 to 12
        //Booking.IsValidSeats already checked the format, this checks the real screen size
        private static bool IsSeatOnScreen(string seat_code, out string error_message)
        {
            if (string.IsNullOrEmpty(seat_code) || seat_code.Length < 2)
            {
                error_message = "seat code must be a letter then a number, for example C5";
                return false;
            }
            if (seat_code[0] < FIRST_ROW_LETTER || seat_code[0] > LAST_ROW_LETTER)
            {
                error_message = "seat " + seat_code + ": row must be " + FIRST_ROW_LETTER + " to " + LAST_ROW_LETTER;
                return false;
            }
            int seat_number;
            if (!int.TryParse(seat_code.Substring(1), out seat_number) || seat_number < 1 || seat_number > SEATS_PER_ROW)
            {
                error_message = "seat " + seat_code + ": seat number must be 1 to " + SEATS_PER_ROW;
                return false; 
            }
            error_message = "";
            return true;
        }

        //check what the form sent before touching data
        private static bool AreBookingDetailsValid(int? member_id, string guest_name, string guest_email, string guest_phone,
            int showing_id, string[] seat_codes, int points_to_use,out string error_message)
        {
            if (!Booking.IsValidShowingId(showing_id, out error_message)) return false;
            if (!Booking.IsValidMemberId(member_id, out error_message)) return false;
            if (!Booking.IsValidGuestName(member_id, guest_name, out error_message)) return false;
            if (!Booking.IsValidGuestEmail(member_id, guest_email, out error_message)) return false;
            if (!Booking.IsValidGuestPhone(member_id, guest_phone, out error_message)) return false;
            if (!Booking.IsValidSeats(seat_codes, out error_message)) return false;
            for (int index = 0; index < seat_codes.Length; index++)
            {
                if (!IsSeatOnScreen(seat_codes[index], out error_message)) return false;
            }

            //card 330: only a member has points to use, a guest always uses 0
            if (!member_id.HasValue && points_to_use != 0)
            {
                error_message = ONLY_MEMBERS_POINTS_TEXT;
                return false;
            }
            error_message = "";
            return true;
        }

        //builds a reference from random characters
        private static string GenerateReference()
        {
            string random_part = "";
            for (int count  = 0;count < REFERENCE_LENGTH; count++)
            {
                int char_index = _random.Next(REFERENCE_CHARS.Length);
                random_part += REFERENCE_CHARS[char_index];
            }
            return REFERENCE_PREFIX + random_part;
        }

        //keeps making references until one is not used yet, gives up after MAX_REFERENCE_TRIES
        private bool TryMakeUniqueReference(out string reference, out string error_message)
        {
            for (int attempt = 0; attempt < MAX_REFERENCE_TRIES; attempt++)
            {
                string new_reference = GenerateReference();
                string check_message;
                if (Booking.IsValidReference(new_reference, out check_message) && !_database.ReferenceExists(new_reference))
                {
                    reference = new_reference;
                    error_message = "";
                    return true;
                }
            }
            reference = "";
            error_message = "Could not make a unique reference, please try again!";
            return false;
        }
    }
}
