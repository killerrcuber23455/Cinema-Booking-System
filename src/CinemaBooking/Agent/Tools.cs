// the arms of the ai agent: each one calls our own services after the role check (owner: shankar)
using CinemaBooking.Data;
using CinemaBooking.DataStructures;
using CinemaBooking.Models;
using CinemaBooking.Services;
using System;
using System.Globalization;

namespace CinemaBooking.Agent
{
    public class Tools
    {
        private const string SEARCH_FILMS = "search_films";
        private const string LIST_SHOWINGS = "list_showings";
        private const string REFUSED_TEXT = "this is not allowed for your role";
        private const string BAD_FILM_ID = "bad input: film_id must be a number";
        private const string ACTION_DONE = "agent_done";
        private const string ACTION_DENIED = "agent_denied";
        private const string ACTION_BAD_INPUT = "agent_bad_input";

        // a short list keeps the groq token use low
        private const int MAX_FILMS_SHOWN = 10;
        private const int MAX_SHOWINGS_SHOWN = 10;
        private const string CHECK_FREE_SEATS = "check_free_seats";
        private const string BAD_SHOWING_ID = "bad input: showing_id must be a number";
        private const string PREPARE_BOOKING = "prepare_booking";
        private const string BAD_SEATS = "bad input: seat_codes must list seats such as A1,A2";
        private const string FIND_BOOKING = "find_booking";
        private const string BAD_REFERENCE = "bad input: reference must look like CB-ABC234";
        private const string NO_BOOKING_TEXT = "no booking found with this reference";
        private const string SUGGEST_SEATS = "suggest_seats";
        private const string BAD_SEAT_COUNT = "bad input: seat_count must be a number from 1 to 6";
        private const string NO_SUCH_SHOWING = "bad input: this showing does not exist";
        private const string NO_SEATS_TOGETHER = "no seats together";
        private const string SUGGEST_STARTED = "this showing has already started";
        private const int MAX_SUGGEST_SEATS = 6;
        private const int MAX_SUGGESTIONS = 3;
        private const string NEXT_BEST_SHOWING = "next_best_showing";
        private const string POINTS_TO_NEXT_TIER = "points_to_next_tier";
        private const string BAD_RANGE = "bad input: from and to must be dates like 2026-12-31, from not after to, not in the past, at most 14 days apart";
        private const string NO_NEXT_SHOWING = "no showing found with room for these seats";
        private const string SHOWING_NOT_FOUND = "showing not found";
        private const string TOP_TIER_TEXT = "you are at the top tier";
        private const string DAY_FORMAT = "yyyy-MM-dd";
        private const int MAX_RANGE_DAYS = 14;
        private const string DOUBLE_FEATURE = "double_feature";
        private const string MY_BOOKINGS = "my_bookings";
        private const string BAD_DATE = "bad input: date must look like 2026-12-31";
        private const string NO_DOUBLE_FEATURE = "no double feature found for this day";
        private const string NO_UPCOMING = "you have no upcoming bookings";
        private const int MIN_GAP_MINUTES = 15;
        private const int MAX_GAP_MINUTES = 45;
        private const string MEMBER_BENEFIT = "member_benefit";
        private const string BAD_TOTAL = "bad input: total must be a price in rupees such as 250";
        private const string BENEFIT_ALREADY_TOLD = "the guest was already told about membership in this conversation, do not mention it again";

        // the biggest total member_benefit works out, so a silly number from the ai is refused (card 521)
        private const decimal MAX_BENEFIT_TOTAL = 100000m;
        private const string WHATS_ON = "whats_on";
        private const string RECOMMEND_FILMS = "recommend_films";
        private const string NO_FILM_TO_START = "bad input: give a film_id or a title, or sign in as a member to get films like the ones you booked";
        private const string NO_RECOMMENDATION = "no other films to recommend for this";
        private const int ADULT_RATING = 18;
        private const string BAD_WHATS_ON_DATE = "bad input: date must look like 2026-12-31, today or later, at most 14 days ahead, and days a number from 1 to 7";
        private const string NOTHING_ON = "no showings left on this day";
        private const string NOTHING_ON_DAYS = "no showings left on these days";
        private const int MAX_WHATS_ON_DAYS = 7;
        private const int MAX_WHATS_ON_LINES = 20;

        // the shape every arm has, false means the input was bad
        private delegate bool ArmHandler(AgentInput[] inputs, AgentSession session, out string result, out string audit_note);

        private readonly KeywordTable<ArmHandler> _arms = new KeywordTable<ArmHandler>();
        private readonly FilmService _film_service;

        private readonly IUserRepository _user_repository;
        private readonly ShowingService _showing_service;
        private readonly BookingService _booking_service;
        private readonly IDatabase _database;

        // true once member_benefit has answered, so a guest hears about membership at most once
        // one Tools is made for each conversation, the same as LastProposal (card 521, irwin)
        private bool _is_benefit_told;

        public Tools(FilmService film_service, ShowingService showing_service, BookingService booking_service, IDatabase database, IUserRepository user_repository)
        {
            _film_service = film_service;
            _showing_service = showing_service;
            _user_repository = user_repository;
            _booking_service = booking_service;
            _database = database;

            Role[] everyone = { Role.Guest, Role.Customer, Role.Staff, Role.Admin };
            _arms.Add(SEARCH_FILMS, everyone, SearchFilms);
            _arms.Add(LIST_SHOWINGS, everyone, ListShowings);
            _arms.Add(CHECK_FREE_SEATS, everyone, CheckFreeSeats);
            _arms.Add(PREPARE_BOOKING, everyone, PrepareBooking);
            _arms.Add(FIND_BOOKING, everyone, FindBooking);
            _arms.Add(SUGGEST_SEATS, everyone, SuggestSeats);
            _arms.Add(NEXT_BEST_SHOWING, everyone, NextBestShowing);
            _arms.Add(POINTS_TO_NEXT_TIER, new Role[] { Role.Customer }, PointsToNextTier);
            _arms.Add(DOUBLE_FEATURE, everyone, DoubleFeature);
            _arms.Add(MY_BOOKINGS, new Role[] { Role.Customer }, MyBookings);
            _arms.Add(MEMBER_BENEFIT, new Role[] { Role.Guest }, MemberBenefit);
            _arms.Add(WHATS_ON, everyone, WhatsOn);
            _arms.Add(RECOMMEND_FILMS, everyone, RecommendFilms);
        }

        // set by prepare_booking so the person can check it and confirm
        public BookingProposal? LastProposal { get; private set; }

        // the stored title when the whole text is exactly the title of a film (trimmed, any case), otherwise "" (card 469).
        // the loop uses it to answer a title without asking the model
        public string FindExactFilmTitle(string text)
        {
            Film? film = _film_service.FindByExactTitle(text);
            return film == null ? "" : film.Title;
        }

        // the arms as the ai is told about them (card 410)
        public ArmInfo[] ListArms()
        {
            return new ArmInfo[]
            {
                new ArmInfo(SEARCH_FILMS, "find films by title or genre", new string[] { "title", "genre" }),
                new ArmInfo(LIST_SHOWINGS, "list the showings of a film that have not started, optionally only from and to a date (yyyy-MM-dd, at most 14 days)", new string[] { "film_id", "from", "to" }),
                new ArmInfo(CHECK_FREE_SEATS, "list the free seats of a showing", new string[] { "showing_id" }),
                new ArmInfo(PREPARE_BOOKING, "price seats for a showing, nothing is saved until the person confirms", new string[] { "showing_id", "seat_codes" }),
                new ArmInfo(FIND_BOOKING, "find a booking by its reference", new string[] { "reference", "email" }),
                new ArmInfo(SUGGEST_SEATS, "suggests up to three blocks of seats for a showing, nothing is saved", new string[] { "showing_id", "seat_count" }),
                new ArmInfo(NEXT_BEST_SHOWING, "when a showing is full, find the nearest other showing of the same film or genre that has seats together", new string[] { "showing_id", "seat_count" }),
                new ArmInfo(POINTS_TO_NEXT_TIER, "for a member: points needed for the next tier and the points a booking earns", new string[] { "showing_id", "seat_codes" }),
                new ArmInfo(DOUBLE_FEATURE, "two films one after the other on one day: the second starts 15 to 45 minutes after the first ends", new string[] { "date" }),
                new ArmInfo(MY_BOOKINGS, "for a member: own upcoming bookings with film, time, seats and reference", new string[0]),
                new ArmInfo(MEMBER_BENEFIT, "for a guest only: the points and discounts they would get as a member on this total. say it once, never push, offer the sign up page", new string[] { "total" }),
                new ArmInfo(WHATS_ON, "every showing still to start, all films, with time, screen, price and free seats. date is yyyy-MM-dd, empty for today. days is 1 to 7, empty for one day, 7 for this week", new string[] { "date", "days" }),
                new ArmInfo(RECOMMEND_FILMS, "films like a film (give film_id or title), or for a signed in member with neither, films like the ones they booked. only films the person is old enough for", new string[] { "film_id", "title" })
            };
        }

        public string Run(string arm_name, AgentInput[] inputs, AgentSession session)
        {
            LastProposal = null;
            KeywordEntry<ArmHandler>? arm = _arms.Find(arm_name);

            //the name came from the ai, so it is not copied into the log
            if (arm == null)
            {
                Audit(session, ACTION_DENIED, "unknown arm");
                return REFUSED_TEXT;
            }

            // same idea as a button: no right role, no service call
            if (!arm.Allows(session.Role))
            {
                Audit(session, ACTION_DENIED, arm.Name);
                return REFUSED_TEXT;
            }

            if (inputs == null)
            {
                inputs = new AgentInput[0];
            }

            string result;
            string audit_note;
            if (!arm.Handler(inputs, session, out result, out audit_note))
            {
                Audit(session, ACTION_BAD_INPUT, arm.Name);
                return result;
            }

            Audit(session, ACTION_DONE, arm.Name + ", " + audit_note);
            return result;
        }

        // what a guest would get as a member on this total, with the real numbers from LoyaltyService (card 521, irwin)
        // only guests may call it (the role table), and it answers with the numbers only once per conversation
        private bool MemberBenefit(AgentInput[] inputs, AgentSession session, out string result, out string audit_note)
        {
            result = "";
            audit_note = "";

            if (!decimal.TryParse(ReadInput(inputs, "total"), NumberStyles.Number, CultureInfo.InvariantCulture, out decimal total)
                || total <= 0m || total > MAX_BENEFIT_TOTAL)
            {
                result = BAD_TOTAL;
                return false;
            }

            if (_is_benefit_told)
            {
                result = BENEFIT_ALREADY_TOLD;
                audit_note = "already told";
                return true;
            }

            _is_benefit_told = true;

            int standard_points = LoyaltyService.PointsEarned(total, Tier.Standard);
            decimal silver_percent = LoyaltyService.TierDiscountPercent(Tier.Silver);
            decimal gold_percent = LoyaltyService.TierDiscountPercent(Tier.Gold);
            decimal silver_price = LoyaltyService.ApplyTierDiscount(total, Tier.Silver);
            decimal gold_price = LoyaltyService.ApplyTierDiscount(total, Tier.Gold);

            result = "on Rs " + Money(total) + " a Standard member earns " + standard_points + " points"
                + " | Silver members get " + Percent(silver_percent) + "% off and pay Rs " + Money(silver_price)
                + " | Gold members get " + Percent(gold_percent) + "% off and pay Rs " + Money(gold_price)
                + " | joining is free on the sign up page";
            audit_note = "told";
            return true;
        }

        // a price with two decimals, the same way the other arms show prices
        private static string Money(decimal amount)
        {
            return amount.ToString("0.00", CultureInfo.InvariantCulture);
        }

        // a percent without decimals that are not needed, for example 5 or 10
        private static string Percent(decimal percent)
        {
            return percent.ToString("0.##", CultureInfo.InvariantCulture);
        }

        private void Audit(AgentSession session, string action, string details)
        {
            _user_repository.WriteAudit(session.UserId, action, details);
        }

        private bool SearchFilms(AgentInput[] inputs, AgentSession session, out string result, out string audit_note)
        {
            Film[] found = FindFilms(ReadInput(inputs, "title"), ReadInput(inputs, "genre"));
            audit_note = found.Length + " films";
            result = DescribeFilms(found);
            return true;
        }

        // picks the same service search the films page would use
        private Film[] FindFilms(string title, string genre)
        {
            if (genre == "")
            {
                return _film_service.SearchByTitle(title);
            }
            if (title == "")
            {
                return _film_service.SearchByGenre(genre);
            }
            return _film_service.Search(title, genre);
        }

        // the value of one input, empty text if the ai did not send it
        private static string ReadInput(AgentInput[] inputs, string name)
        {
            for (int index = 0; index < inputs.Length; index++)
            {
                if (inputs[index] != null && string.Equals(inputs[index].Name, name, StringComparison.OrdinalIgnoreCase))
                {
                    return (inputs[index].Value ?? "").Trim();
                }
            }

            return "";
        }

        // only id, title and genre go to the ai
        private static string DescribeFilms(Film[] films)
        {
            if (films.Length == 0)
            {
                return "no films found";
            }

            int shown_count = Math.Min(films.Length, MAX_FILMS_SHOWN);
            string result = "";

            for (int index =0; index < shown_count; index++)
            {
                if (index > 0)
                {
                    result += "\n";
                }
                result += films[index].Id + " | " + films[index].Title + " | " + films[index].Genre;
            }
            if (films.Length > shown_count)
            {
                result += "\nand " + (films.Length - shown_count) + " more";
            }
            return result;
        }

        private bool ListShowings(AgentInput[] inputs, AgentSession session, out string result, out string audit_note)
        {
            //the ai sends text, so it is checked before and service call
            int film_id;
            if (!int.TryParse(ReadInput(inputs, "film_id"), out film_id) || film_id <= 0)
            {
                result = BAD_FILM_ID;
                audit_note = "";
                return false;
            }

            // from and to turn the list into a date range (card 513), without them the answer is as before
            string from_text = ReadInput(inputs, "from");
            string to_text = ReadInput(inputs, "to");

            if (from_text != "" || to_text != "")
            {
                return ListShowingsInRange(film_id, from_text, to_text, out result, out audit_note);
            }

            result = DescribeShowings(_showing_service.GetShowingsForFilm(film_id), out int upcoming_count);
            audit_note = upcoming_count + " showings";
            return true;
        }

        // the service already sorts by start time, started showings are skipped
        private static string DescribeShowings(Showing[] showings, out int upcoming_count)
        {
            upcoming_count = 0;
            string result = "";
            DateTime now = DateTime.Now;

            for (int index = 0; index < showings.Length; index++)
            {
                Showing showing = showings[index];
                if (showing.StartsAt <= now)
                {
                    continue;
                }

                upcoming_count++;
                if (upcoming_count > MAX_SHOWINGS_SHOWN)
                {
                    continue;
                }

                if (result != "")
                {
                    result += "\n";
                }
                result += showing.Id + " | screen " + showing.ScreenId + " | " + showing.StartsAt.ToString("yyyy-MM-dd HH:mm",
                    CultureInfo.InvariantCulture) + " | Rs " + showing.Price.ToString("0.00", CultureInfo.InvariantCulture);
            }

            if (upcoming_count == 0)
            {
                return "no showings found";
            }
            if (upcoming_count > MAX_SHOWINGS_SHOWN)
            {
                result += "\nand " + (upcoming_count - MAX_SHOWINGS_SHOWN) + " more";
            }
            return result;
            
        }

        private bool CheckFreeSeats(AgentInput[] inputs, AgentSession session, out string result, out string audit_note)
        {
            int showing_id;
            if (!int.TryParse(ReadInput(inputs, "showing_id"), out showing_id) || showing_id <= 0)
            {
                result = BAD_SHOWING_ID;
                audit_note = "";
                return false;
            }

            string[]? free_seats = _showing_service.GetFreeSeats(showing_id);
            if (free_seats == null)
            {
                result = "showing not found";
                audit_note = result;
                return true;
            }

            // same rule as list_showings. A started showing cannot be booked
            if (_showing_service.HasStarted(showing_id))
            {
                result = "this showing has already started";
                audit_note = "already started";
                return true;
            }

            audit_note = free_seats.Length + " free";
            result = free_seats.Length == 0 ? "no free seats" : audit_note + ": " + string.Join(", ", free_seats);
            return true;
        }

        private bool PrepareBooking(AgentInput[] inputs, AgentSession session, out string result, out string audit_note)
        {
            audit_note = "";
            int showing_id;
            if (!int.TryParse(ReadInput(inputs, "showing_id"), out showing_id) || showing_id <= 0)
            {
                result = BAD_SHOWING_ID;
                return false;
            }

            string[] seat_codes;
            if (!TryReadSeats(ReadInput(inputs, "seat_codes"), out seat_codes))
            {
                result = BAD_SEATS;
                return false;
            }

            // the member id comes from the sign in, never from the ai
            BookingProposal? priced;
            string error_message;
            if (!_booking_service.PrepareBooking(session.Role, session.MemberId, showing_id, seat_codes,
                session.DateOfBirth, out priced, out error_message) || priced == null)
            {
                result = error_message;
                audit_note = "refused";
                return true;
            }

            string film_title = "";
            Film? film = _film_service.FindById(_showing_service.GetFilmId(showing_id));
            if (film != null) film_title = film.Title;

            LastProposal = new BookingProposal(showing_id, film_title, priced.StartTime, priced.SeatCodes,
                priced.TotalPrice, priced.DiscountAmount, priced.PointsEarned, priced.PointsToUse);

            result = "proposal, not booked yet: " + film_title
                + " | " + priced.StartTime.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)
                + " | seats " + string.Join(", ", seat_codes)
                + " | Rs " + priced.TotalPrice.ToString("0.00", CultureInfo.InvariantCulture)
                + " | discount Rs " + priced.DiscountAmount.ToString("0.00", CultureInfo.InvariantCulture)
                + " | points earned " + priced.PointsEarned;
            audit_note = seat_codes.Length + " seats";
            result = result + ClashWarning(session, showing_id, priced.StartTime, film);
            return true;
        }

        // read only: it looks a booking up and never changes one
        private bool FindBooking(AgentInput[] inputs, AgentSession session, out string result, out string audit_note)
        {
            string reference = ReadInput(inputs, "reference").ToUpperInvariant();
            if (!IsReferenceShape(reference))
            {
                result = BAD_REFERENCE;
                audit_note = "";
                return false;
            }

            Booking? booking;
            string not_found_text = NO_BOOKING_TEXT;
            if (session.Role == Role.Guest)
            {
                // same lookup as the website: the email must match, a member booking is never found
                booking = BookingLookup.Find(_database, reference, ReadInput(inputs, "email"), out not_found_text);
            }
            else
            {
                booking = _database.FindBooking(reference);
                // a customer only sees their own bookings, staff and admin see any
                if (booking != null && session.Role == Role.Customer && (!session.MemberId.HasValue || booking.MemberId != session.MemberId))
                {
                    booking = null;
                }
            }

            // a booking that is missing and one that is not theirs give the same text
            if (booking == null)
            {
                result = not_found_text;
                audit_note = not_found_text == BookingLookup.EMAIL_TEXT ? "email needed" : "not found";
                return true;
            }

            result = DescribeBooking(booking);
            audit_note = booking.Reference;
            return true;
        }

        // suggests up to 3 blocks of seats for a showing, it only reads the seat grid and saves nothing (card 511)
        private bool SuggestSeats(AgentInput[] inputs, AgentSession session, out string result, out string audit_note)
        {
            result = "";
            audit_note = "";

            if (!int.TryParse(ReadInput(inputs, "showing_id"), out int showing_id) || showing_id <= 0)
            {
                result = BAD_SHOWING_ID;
                return false;
            }

            if (!int.TryParse(ReadInput(inputs, "seat_count"), out int seat_count) || seat_count < 1 || seat_count > MAX_SUGGEST_SEATS)
            {
                result = BAD_SEAT_COUNT;
                return false;
            }

            Showing? showing = _showing_service.FindShowing(showing_id);

            if (showing == null)
            {
                result = NO_SUCH_SHOWING;
                return false;
            }

            if (_showing_service.HasStarted(showing_id))
            {
                result = SUGGEST_STARTED;
                audit_note = "already started";
                return true;
            }

            string[][] together = showing.SeatGrid.FindTogether(seat_count);
            string[][] with_space = showing.SeatGrid.FindWithSpace(seat_count);

            if (together.Length == 0)
            {
                result = NO_SEATS_TOGETHER;
                audit_note = "0 suggestions";
                return true;
            }

            int[] scores = new int[together.Length];
            bool[] used = new bool[together.Length];

            for (int block_index = 0; block_index < together.Length; block_index++)
            {
                for (int seat_index = 0; seat_index < together[block_index].Length; seat_index++)
                {
                    scores[block_index] += showing.SeatGrid.MiddleScore(together[block_index][seat_index]);
                }
            }

            int suggestion_count = together.Length < MAX_SUGGESTIONS ? together.Length : MAX_SUGGESTIONS;

            for (int line_number = 0; line_number < suggestion_count; line_number++)
            {
                // best unused block, the block found first wins a tie
                int best = -1;

                for (int block_index = 0; block_index < together.Length; block_index++)
                {
                    if (!used[block_index] && (best == -1 || scores[block_index] > scores[best]))
                    {
                        best = block_index;
                    }
                }

                used[best] = true;

                string line = "";

                for (int seat_index = 0; seat_index < together[best].Length; seat_index++)
                {
                    line = line + (seat_index == 0 ? "" : ", ") + together[best][seat_index];
                }

                line = line + " | together";

                if (IsInBlockList(with_space, together[best][0]))
                {
                    line = line + ", with space";
                }

                if (line_number == 0)
                {
                    line = line + ", better spot";
                }

                result = result + (line_number == 0 ? "" : "\n") + line;
            }

            audit_note = suggestion_count + " suggestions";
            return true;
        }

        // blocks of the same size are told apart by their first seat
        private static bool IsInBlockList(string[][] blocks, string first_seat)
        {
            for (int index = 0; index < blocks.Length; index++)
            {
                if (blocks[index][0] == first_seat)
                {
                    return true;
                }
            }

            return false;
        }

        // list_showings with from and to: only the days in the range, the title is added to every line (card 513)
        private bool ListShowingsInRange(int film_id, string from_text, string to_text, out string result, out string audit_note)
        {
            audit_note = "";

            if (!TryReadDay(from_text, out DateTime from_day) || !TryReadDay(to_text, out DateTime to_day)
                || to_day < from_day || to_day < DateTime.Today || (to_day - from_day).TotalDays > MAX_RANGE_DAYS)
            {
                result = BAD_RANGE;
                return false;
            }

            string title = TitleOf(film_id);
            Showing[] showings = _showing_service.GetShowingsForFilm(film_id);
            DateTime now = DateTime.Now;
            int found_count = 0;
            result = "";

            for (int index = 0; index < showings.Length; index++)
            {
                Showing showing = showings[index];

                if (showing.StartsAt <= now || showing.StartsAt.Date < from_day || showing.StartsAt.Date > to_day)
                {
                    continue;
                }

                found_count++;

                if (found_count > MAX_SHOWINGS_SHOWN)
                {
                    continue;
                }

                result = result + (result == "" ? "" : "\n") + ShowingLine(showing, title);
            }

            audit_note = found_count + " showings";

            if (found_count == 0)
            {
                result = "no showings found";
            }
            else if (found_count > MAX_SHOWINGS_SHOWN)
            {
                result = result + "\nand " + (found_count - MAX_SHOWINGS_SHOWN) + " more";
            }

            return true;
        }

        // a date as yyyy-MM-dd and nothing else, the ai must turn words like "tomorrow" into dates
        private static bool TryReadDay(string text, out DateTime day)
        {
            return DateTime.TryParseExact(text, DAY_FORMAT, CultureInfo.InvariantCulture, DateTimeStyles.None, out day);
        }

        // id | screen | time | price, and the title when there is one
        private static string ShowingLine(Showing showing, string title)
        {
            string line = showing.Id + " | screen " + showing.ScreenId + " | "
                + showing.StartsAt.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)
                + " | Rs " + showing.Price.ToString("0.00", CultureInfo.InvariantCulture);

            return title == "" ? line : line + " | " + title;
        }

        private string TitleOf(int film_id)
        {
            Film? film = _film_service.FindById(film_id);
            return film == null ? "" : film.Title;
        }

        // when a showing is full: the nearest other showing of the same film, then of the same genre,
        // that has not started and still has seat_count seats together in one row (card 513)
        private bool NextBestShowing(AgentInput[] inputs, AgentSession session, out string result, out string audit_note)
        {
            result = "";
            audit_note = "";

            if (!int.TryParse(ReadInput(inputs, "showing_id"), out int showing_id) || showing_id <= 0)
            {
                result = BAD_SHOWING_ID;
                return false;
            }

            if (!int.TryParse(ReadInput(inputs, "seat_count"), out int seat_count) || seat_count < 1 || seat_count > MAX_SUGGEST_SEATS)
            {
                result = BAD_SEAT_COUNT;
                return false;
            }

            Showing? asked = _showing_service.FindShowing(showing_id);

            if (asked == null)
            {
                result = SHOWING_NOT_FOUND;
                audit_note = "not found";
                return true;
            }

            Showing? best = FindNearestWithRoom(_showing_service.GetShowingsForFilm(asked.FilmId), asked, seat_count, null);

            if (best == null)
            {
                Film? film = _film_service.FindById(asked.FilmId);
                Film[] same_genre = film == null ? new Film[0] : _film_service.SearchByGenre(film.Genre);

                for (int index = 0; index < same_genre.Length; index++)
                {
                    if (same_genre[index].Id != asked.FilmId)
                    {
                        best = FindNearestWithRoom(_showing_service.GetShowingsForFilm(same_genre[index].Id), asked, seat_count, best);
                    }
                }
            }

            if (best == null)
            {
                result = NO_NEXT_SHOWING;
                audit_note = "none found";
                return true;
            }

            result = ShowingLine(best, TitleOf(best.FilmId));
            audit_note = "showing " + best.Id;
            return true;
        }

        // the best of the candidates and the best found so far: not the asked showing, not started,
        // seats together, and the smallest time distance to the asked showing (the one found first wins a tie)
        private static Showing? FindNearestWithRoom(Showing[] candidates, Showing asked, int seat_count, Showing? best_so_far)
        {
            Showing? best = best_so_far;
            DateTime now = DateTime.Now;

            for (int index = 0; index < candidates.Length; index++)
            {
                Showing candidate = candidates[index];

                if (candidate.Id == asked.Id || candidate.StartsAt <= now || candidate.SeatGrid.FindTogether(seat_count).Length == 0)
                {
                    continue;
                }

                if (best == null || DistanceTicks(candidate, asked) < DistanceTicks(best, asked))
                {
                    best = candidate;
                }
            }

            return best;
        }

        private static long DistanceTicks(Showing first, Showing second)
        {
            return Math.Abs((first.StartsAt - second.StartsAt).Ticks);
        }

        // members only: the points still needed for the next tier and the points this booking earns (card 513)
        private bool PointsToNextTier(AgentInput[] inputs, AgentSession session, out string result, out string audit_note)
        {
            result = "";
            audit_note = "";

            if (!int.TryParse(ReadInput(inputs, "showing_id"), out int showing_id) || showing_id <= 0)
            {
                result = BAD_SHOWING_ID;
                return false;
            }

            if (!TryReadSeats(ReadInput(inputs, "seat_codes"), out string[] seat_codes))
            {
                result = BAD_SEATS;
                return false;
            }

            Showing? showing = _showing_service.FindShowing(showing_id);

            if (showing == null)
            {
                result = SHOWING_NOT_FOUND;
                audit_note = "not found";
                return true;
            }

            // the member id comes from the sign in, never from the ai
            Member? member = session.MemberId.HasValue ? _database.GetMemberById(session.MemberId.Value) : null;

            if (member == null)
            {
                result = "member not found";
                audit_note = "no member";
                return true;
            }

            // the same loyalty rules as prepare_booking: tier discount first, then the points of the price paid
            decimal after_discount = LoyaltyService.ApplyTierDiscount(showing.Price * seat_codes.Length, member.Tier);
            int earned = LoyaltyService.PointsEarned(after_discount, member.Tier);
            TierRuleRow? next_row = NextTierRow(member.LifetimePoints);

            if (next_row == null)
            {
                result = TOP_TIER_TEXT + " (" + member.Tier + "), this booking earns " + earned + " points";
            }
            else
            {
                result = (next_row.FromPoints - member.LifetimePoints) + " more points for " + next_row.Tier
                    + ", this booking earns " + earned + " points";
            }

            audit_note = "points";
            return true;
        }

        // the tier with the smallest FromPoints above the lifetime points, null when there is none (top tier)
        private static TierRuleRow? NextTierRow(int lifetime_points)
        {
            TierRuleRow[] rows = TierRuleList.Rows();
            TierRuleRow? next_row = null;

            for (int index = 0; index < rows.Length; index++)
            {
                if (rows[index].FromPoints > lifetime_points && (next_row == null || rows[index].FromPoints < next_row.FromPoints))
                {
                    next_row = rows[index];
                }
            }

            return next_row;
        }

        // members only: a line for every other confirmed booking that runs at the same time as the new showing (card 519).
        // a Showing has no end time, so the end is the start plus the length of its film
        private string ClashWarning(AgentSession session, int showing_id, DateTime new_start, Film? new_film)
        {
            // the member id comes from the sign in, a guest has no booking list to compare
            if (!session.MemberId.HasValue || new_film == null)
            {
                return "";
            }

            DateTime new_end = new_start.AddMinutes(new_film.DurationMinutes);
            Booking[] bookings = _database.GetBookingsForMember(session.MemberId.Value);
            string warning = "";

            for (int index = 0; index < bookings.Length; index++)
            {
                Booking booking = bookings[index];

                if (booking.Status != BookingStatus.Confirmed || booking.ShowingId == showing_id)
                {
                    continue;
                }

                Showing? other = _showing_service.FindShowing(booking.ShowingId);
                Film? other_film = other == null ? null : _film_service.FindById(other.FilmId);

                if (other == null || other_film == null)
                {
                    continue;
                }

                DateTime other_end = other.StartsAt.AddMinutes(other_film.DurationMinutes);

                // touching is not an overlap: a showing that starts when the other one ends is fine
                if (new_start < other_end && other.StartsAt < new_end)
                {
                    warning = warning + "\nwarning: this overlaps with " + other_film.Title + ", which ends at "
                        + other_end.ToString("HH:mm", CultureInfo.InvariantCulture);
                }
            }

            return warning;
        }

        // two films one after the other on one day: the second starts 15 to 45 minutes after the first ends (card 519)
        private bool DoubleFeature(AgentInput[] inputs, AgentSession session, out string result, out string audit_note)
        {
            result = "";
            audit_note = "";

            if (!TryReadDay(ReadInput(inputs, "date"), out DateTime day))
            {
                result = BAD_DATE;
                return false;
            }

            Showing[] day_showings = ShowingsOnDay(day);
            DateTime[] ends = new DateTime[day_showings.Length];

            for (int index = 0; index < day_showings.Length; index++)
            {
                ends[index] = day_showings[index].StartsAt.AddMinutes(MinutesOf(day_showings[index].FilmId));
            }

            int pair_count = 0;

            for (int first_index = 0; first_index < day_showings.Length; first_index++)
            {
                for (int second_index = 0; second_index < day_showings.Length; second_index++)
                {
                    if (first_index == second_index)
                    {
                        continue;
                    }

                    // a second film that starts before the first ends has a negative gap, so an overlap is never a pair
                    double gap = (day_showings[second_index].StartsAt - ends[first_index]).TotalMinutes;

                    if (gap < MIN_GAP_MINUTES || gap > MAX_GAP_MINUTES)
                    {
                        continue;
                    }

                    pair_count++;

                    if (pair_count > MAX_SHOWINGS_SHOWN)
                    {
                        continue;
                    }

                    Showing first = day_showings[first_index];
                    Showing second = day_showings[second_index];
                    result = result + (result == "" ? "" : "\n") + TitleOf(first.FilmId) + " | showing " + first.Id + " | "
                        + first.StartsAt.ToString("HH:mm", CultureInfo.InvariantCulture) + " to "
                        + ends[first_index].ToString("HH:mm", CultureInfo.InvariantCulture)
                        + " then " + TitleOf(second.FilmId) + " | showing " + second.Id + " | "
                        + second.StartsAt.ToString("HH:mm", CultureInfo.InvariantCulture) + " | gap " + (int)gap + " min";
                }
            }

            audit_note = pair_count + " pairs";

            if (pair_count == 0)
            {
                result = NO_DOUBLE_FEATURE;
            }
            else if (pair_count > MAX_SHOWINGS_SHOWN)
            {
                result = result + "\nand " + (pair_count - MAX_SHOWINGS_SHOWN) + " more";
            }

            return true;
        }

        // every showing of one day that has not started yet. the services have no "all showings" method,
        // so every film is reached through the genre list
        private Showing[] ShowingsOnDay(DateTime day)
        {
            Film[] films = AllFilms();
            Showing[][] per_film = new Showing[films.Length][];
            DateTime now = DateTime.Now;
            int match_count = 0;

            for (int film_index = 0; film_index < films.Length; film_index++)
            {
                per_film[film_index] = _showing_service.GetShowingsForFilm(films[film_index].Id);

                for (int showing_index = 0; showing_index < per_film[film_index].Length; showing_index++)
                {
                    if (IsUpcomingOn(per_film[film_index][showing_index], day, now))
                    {
                        match_count++;
                    }
                }
            }

            Showing[] found = new Showing[match_count];
            int next = 0;

            for (int film_index = 0; film_index < per_film.Length; film_index++)
            {
                for (int showing_index = 0; showing_index < per_film[film_index].Length; showing_index++)
                {
                    if (IsUpcomingOn(per_film[film_index][showing_index], day, now))
                    {
                        found[next] = per_film[film_index][showing_index];
                        next++;
                    }
                }
            }

            return found;
        }

        // whats_on (card 522): one call answers what is on tonight, what today looks like and which showings are quiet
        // days (1 to 7, default 1) covers a week in one call, so "quiet this week" is one step
        private bool WhatsOn(AgentInput[] inputs, AgentSession session, out string result, out string audit_note)
        {
            audit_note = "";
            string date_text = ReadInput(inputs, "date");
            string days_text = ReadInput(inputs, "days");
            DateTime first_day = DateTime.Today;
            int day_count = 1;

            if ((date_text != "" && (!TryReadDay(date_text, out first_day) || first_day < DateTime.Today
                    || (first_day - DateTime.Today).TotalDays > MAX_RANGE_DAYS))
                || (days_text != "" && (!int.TryParse(days_text, out day_count) || day_count < 1 || day_count > MAX_WHATS_ON_DAYS)))
            {
                result = BAD_WHATS_ON_DATE;
                return false;
            }

            result = "";
            int found_count = 0;
            int shown_count = 0;

            for (int offset = 0; offset < day_count; offset++)
            {
                DateTime day = first_day.AddDays(offset);
                Showing[] showings = SortByStart(ShowingsOnDay(day));
                found_count += showings.Length;
                if (showings.Length == 0)
                {
                    continue;
                }

                result += (result == "" ? "" : "\n") + day.ToString("dddd " + DAY_FORMAT, CultureInfo.InvariantCulture);
                for (int index = 0; index < showings.Length; index++)
                {
                    if (shown_count >= MAX_WHATS_ON_LINES)
                    {
                        break;
                    }
                    shown_count++;
                    result += "\n" + DescribeOnLine(showings[index]);
                }
            }

            audit_note = found_count + " showings from " + first_day.ToString(DAY_FORMAT, CultureInfo.InvariantCulture)
                + (day_count > 1 ? " for " + day_count + " days" : "");
            if (found_count == 0)
            {
                // say when the next showing is, so the answer is never a dead end (card 522)
                result = (day_count > 1 ? NOTHING_ON_DAYS : NOTHING_ON) + NextShowingAfter(first_day.AddDays(day_count));
                return true;
            }
            if (found_count > shown_count)
            {
                result += "\nand " + (found_count - shown_count) + " more";
            }
            return true;
        }

        // the first showing from this day on, as text for the end of an empty answer, or "" when there is none
        private string NextShowingAfter(DateTime from_day)
        {
            Showing? next = null;
            foreach (Film film in AllFilms())
            {
                Showing[] showings = _showing_service.GetShowingsForFilm(film.Id);
                for (int index = 0; index < showings.Length; index++)
                {
                    if (showings[index].StartsAt >= from_day && (next == null || showings[index].StartsAt < next.StartsAt))
                    {
                        next = showings[index];
                    }
                }
            }
            if (next == null)
            {
                return ", and none are planned after that";
            }
            return ", the next showing is " + DescribeOnLine(next) + " on "
                + next.StartsAt.ToString("dddd " + DAY_FORMAT, CultureInfo.InvariantCulture);
        }

        // one showing as a line: id, film, time, screen, price and how full it is
        private string DescribeOnLine(Showing showing)
        {
            int total_seats = showing.SeatGrid.Rows * showing.SeatGrid.SeatsPerRow;
            int free_seats = total_seats - showing.SeatGrid.ListTakenSeats().Length;
            return showing.Id + " | " + TitleOf(showing.FilmId) + " | "
                + showing.StartsAt.ToString("HH:mm", CultureInfo.InvariantCulture) + " | screen " + showing.ScreenId
                + " | Rs " + showing.Price.ToString("0.00", CultureInfo.InvariantCulture)
                + " | " + free_seats + " of " + total_seats + " seats free";
        }

        // insertion sort by start time, the list of one day is short
        private static Showing[] SortByStart(Showing[] showings)
        {
            for (int index = 1; index < showings.Length; index++)
            {
                Showing current = showings[index];
                int place = index - 1;
                while (place >= 0 && showings[place].StartsAt > current.StartsAt)
                {
                    showings[place + 1] = showings[place];
                    place--;
                }
                showings[place + 1] = current;
            }
            return showings;
        }

        private static bool IsUpcomingOn(Showing showing, DateTime day, DateTime now)
        {
            return showing.StartsAt.Date == day.Date && showing.StartsAt > now;
        }

        // every film, found genre by genre (a film has one genre, so none is counted twice)
        private Film[] AllFilms()
        {
            string[] genres = _film_service.ListGenres();
            Film[][] groups = new Film[genres.Length][];
            int total = 0;

            for (int index = 0; index < genres.Length; index++)
            {
                groups[index] = _film_service.SearchByGenre(genres[index]);
                total += groups[index].Length;
            }

            Film[] films = new Film[total];
            int next = 0;

            for (int index = 0; index < groups.Length; index++)
            {
                for (int inner = 0; inner < groups[index].Length; inner++)
                {
                    films[next] = groups[index][inner];
                    next++;
                }
            }

            return films;
        }

        // recommend_films (card 515): the recommender of card 486 on a graph built from the catalogue and every member's bookings.
        // a film_id or title gives films like that film, a member with neither gets films like the ones they booked
        private bool RecommendFilms(AgentInput[] inputs, AgentSession session, out string result, out string audit_note)
        {
            audit_note = "";
            string film_id_text = ReadInput(inputs, "film_id");
            string title = ReadInput(inputs, "title");
            int max_rating = MaxRatingFor(session);
            RecommendService recommender = new RecommendService(FilmGraph.Build(AllFilms(), BookedFilmsPerMember()), _film_service);
            int[] film_ids;

            if (film_id_text != "" || title != "")
            {
                Film? start_film = null;
                if (int.TryParse(film_id_text, out int film_id))
                {
                    start_film = _film_service.FindById(film_id);
                }
                if (start_film == null && title != "")
                {
                    start_film = _film_service.FindByExactTitle(title);
                    if (start_film == null)
                    {
                        Film[] close = _film_service.SearchByTitle(title);
                        start_film = close.Length > 0 ? close[0] : null;
                    }
                }
                if (start_film == null)
                {
                    result = "bad input: no film matches that film_id or title";
                    return false;
                }

                film_ids = recommender.ForFilm(start_film.Id, max_rating);
                audit_note = "like " + start_film.Id + ", " + film_ids.Length + " films";
            }
            else if (session.MemberId.HasValue)
            {
                film_ids = recommender.ForMember(BookedFilmsOf(session.MemberId.Value), max_rating);
                audit_note = "for the member, " + film_ids.Length + " films";
            }
            else
            {
                result = NO_FILM_TO_START;
                return false;
            }

            if (film_ids.Length == 0)
            {
                result = NO_RECOMMENDATION;
                return true;
            }

            result = "";
            for (int index = 0; index < film_ids.Length; index++)
            {
                Film? film = _film_service.FindById(film_ids[index]);
                if (film != null)
                {
                    result += (result == "" ? "" : "\n") + film.Id + " | " + film.Title + " | " + film.Genre + " | rated " + film.AgeRating;
                }
            }
            return true;
        }

        // the highest age rating the person may see: staff and admin see every film, a person with a date of birth
        // sees films rated at or below their age, anyone else only all ages films (0)
        private static int MaxRatingFor(AgentSession session)
        {
            if (session.Role == Role.Staff || session.Role == Role.Admin)
            {
                return ADULT_RATING;
            }
            if (!session.DateOfBirth.HasValue)
            {
                return 0;
            }

            DateTime born = session.DateOfBirth.Value;
            int age = DateTime.Today.Year - born.Year;
            if (born.Date > DateTime.Today.AddYears(-age))
            {
                age--;
            }
            return age;
        }

        // the films each member booked, read once from every booking, for the booked together edges of the graph
        private int[][] BookedFilmsPerMember()
        {
            Booking[] bookings = _database.GetBookingsSince(DateTime.MinValue);
            HashTable<int, ChainList<int>> by_member = new HashTable<int, ChainList<int>>();

            for (int index = 0; index < bookings.Length; index++)
            {
                Booking booking = bookings[index];
                if (!booking.MemberId.HasValue || booking.Status != BookingStatus.Confirmed)
                {
                    continue;
                }

                ChainList<int>? films = by_member.Find(booking.MemberId.Value);
                if (films == null)
                {
                    films = new ChainList<int>();
                    by_member.Add(booking.MemberId.Value, films);
                }
                films.Add(_showing_service.GetFilmId(booking.ShowingId));
            }

            ChainList<int>[] lists = by_member.ListAll();
            int[][] per_member = new int[lists.Length][];
            for (int index = 0; index < lists.Length; index++)
            {
                per_member[index] = lists[index].ListAll();
            }
            return per_member;
        }

        // the films one member booked and did not cancel
        private int[] BookedFilmsOf(int member_id)
        {
            Booking[] bookings = _database.GetBookingsForMember(member_id);
            ChainList<int> films = new ChainList<int>();
            for (int index = 0; index < bookings.Length; index++)
            {
                if (bookings[index].Status == BookingStatus.Confirmed)
                {
                    films.Add(_showing_service.GetFilmId(bookings[index].ShowingId));
                }
            }
            return films.ListAll();
        }

        private int MinutesOf(int film_id)
        {
            Film? film = _film_service.FindById(film_id);
            return film == null ? 0 : film.DurationMinutes;
        }

        // members only: the upcoming confirmed bookings of the signed in member.
        // never the email or the phone number, and never another member's booking (card 519)
        private bool MyBookings(AgentInput[] inputs, AgentSession session, out string result, out string audit_note)
        {
            result = "";
            audit_note = "";

            // the member id comes from the sign in, anything the ai sends is ignored
            if (!session.MemberId.HasValue)
            {
                result = NO_UPCOMING;
                return true;
            }

            Booking[] bookings = _database.GetBookingsForMember(session.MemberId.Value);
            DateTime now = DateTime.Now;
            int found_count = 0;

            for (int index = 0; index < bookings.Length; index++)
            {
                Booking booking = bookings[index];
                Showing? showing = _showing_service.FindShowing(booking.ShowingId);

                if (booking.Status != BookingStatus.Confirmed || showing == null || showing.StartsAt <= now)
                {
                    continue;
                }

                found_count++;

                if (found_count > MAX_SHOWINGS_SHOWN)
                {
                    continue;
                }

                result = result + (result == "" ? "" : "\n") + booking.Reference + " | " + TitleOf(showing.FilmId) + " | "
                    + showing.StartsAt.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)
                    + " | seats " + string.Join(", ", booking.Seats);
            }

            audit_note = found_count + " bookings";

            if (found_count == 0)
            {
                result = NO_UPCOMING;
            }
            else if (found_count > MAX_SHOWINGS_SHOWN)
            {
                result = result + "\nand " + (found_count - MAX_SHOWINGS_SHOWN) + " more";
            }

            return true;
        }

        // reference, film, time, seats and status. never the email, phone or name
        private string DescribeBooking(Booking booking)
        {
            string showing_text = "showing no longer listed";
            Showing? showing = _showing_service.FindShowing(booking.ShowingId)
                ?? _database.FindShowingForDisplay(booking.ShowingId);

            if (showing != null)
            {
                Film? film = _film_service.FindById(showing.FilmId);
                string title = film == null ? "film no longer listed" : film.Title;
                showing_text = title + " | " + showing.StartsAt.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
            }

            return "booking " + booking.Reference + " | " + showing_text + " | seats " 
                + string.Join(", ", booking.Seats) + " | " + booking.Status;
        }

        // CB- and then letters or digits, so the ai cannot send free text into the lookup
        private static bool IsReferenceShape(string reference)
        {
            if (!reference.StartsWith("CB-", StringComparison.Ordinal) || reference.Length < 4 || reference.Length > 16)
            {
                return false;
            }

            for (int position = 3; position < reference.Length; position++)
            {
                char letter = reference[position];
                bool is_capital = letter >= 'A' && letter <= 'Z';
                bool is_digit = letter >= '0' && letter <= '9';
                if (!is_capital && !is_digit) return false;
            }
            return true;
        }

        // splits "a1, b2" into A1 and B2, false for anything not shaped like a seat code
        private static bool TryReadSeats(string typed, out string[] seat_codes)
        {
            seat_codes = typed.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            for (int index = 0; index < seat_codes.Length; index++)
            {
                string code = seat_codes[index].ToUpperInvariant();
                if (code.Length < 2 || code.Length > 3 || code[0] < 'A' || code[0] > 'Z') return false;
                for (int position = 1; position < code.Length; position++)
                {
                    if (code[position] < '0' || code[position] > '9') return false;
                }
                seat_codes[index] = code;
            }
            return seat_codes.Length > 0;
        }
    }
}
