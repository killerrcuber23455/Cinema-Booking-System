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
        private const string BAD_MAX_TOTAL = "bad input: max_total must be a number above 0";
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
        private const string SHOWING_OCCUPANCY = "showing_occupancy";
        private const string SALES_SUMMARY = "sales_summary";
        private const string FIND_MEMBERS = "find_members";
        private const string PREPARE_SHOWING = "prepare_showing";
        private const string BAD_REPORT_RANGE = "bad input: from and to must be dates like 2026-12-31, from not after to, at most 31 days apart";
        private const int MAX_REPORT_DAYS = 31;
        private const int MAX_REPORT_ROWS = 20;
        private const string BAD_TIER = "bad input: tier must be Standard, Silver or Gold";
        private const string BAD_SCREEN_ID = "bad input: screen_id must be a number above 0";
        private const string BAD_START = "bad input: starts_at must look like 2026-12-31 20:00 and be in the future";
        private const string BAD_PRICE = "bad input: price must be a number above 0";
        private const string START_FORMAT = "yyyy-MM-dd HH:mm";
        private const string DAILY_BRIEF = "daily_brief";
        private const string SUGGEST_SHOWING = "suggest_showing";
        private const string RECENT_ACTIVITY = "recent_activity";
        private const int QUIET_PERCENT = 10;
        private const int BUSY_PERCENT = 70;
        private const int RECENT_COUNT = 20;
        private const int SUGGEST_TRIES = 8;
        private const string PROBLEM_ALERTS = "problem_alerts";
        private const string SUGGEST_PRICE = "suggest_price";
        private const int QUIET_FILM_PERCENT = 15;
        private const decimal PRICE_CUT = 0.8m;
        private const int MAX_HINTS = 3;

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

        // card 523: open_page and the only pages it may open
        private const string OPEN_PAGE = "open_page";
        private const int MAX_PAGE_SEATS = 6;
        private const int MAX_PAGE_TITLE = 100;
        private const string NOT_ON_THE_LIST = "bad input: this page is not on the list. page must be one of: sign_in, create_account, whats_on, film, seat_map, my_bookings, front_desk, admin_overview, admin_films, admin_showings, admin_members, admin_tiers, admin_staff, admin_assistant";
        private const string PAGE_NOT_FOR_ROLE = "this page is not for your role, tell the person what they can do instead";
        private const string PAGE_SEATS_BAD = "bad input: seat_codes must be up to 6 seats of this showing such as C5,C6";
        private const string PAGE_NO_FILM = "bad input: no film with this film_id";
        private const string PAGE_OPENED = "the page is opening now, tell the person in one short sentence. they still " +
            "type their own details and press the buttons themselves";
        private const int MAX_WHATS_ON_DAYS = 7;
        private const int MAX_WHATS_ON_LINES = 20;
        private const string FIND_OPTIONS = "find_options";
        private const int MAX_FIND_OPTIONS_LINES = 10;
        private const string REMEMBER_FACT = "remember_fact";
        private const int MEMORY_FACTS = 5;
        private const int MAX_FACT_LENGTH = 80;
        private const int MAX_REMEMBER_SCREEN = 2;
        private const string BAD_REMEMBER = "bad input: kind must be genre (a genre of our films) or screen (1 or 2), and value must fit the kind";
        private const string BAD_REMEMBER_MEMBER = "bad input: only a signed in member can have notes remembered";
        private const string NO_OPTIONS = "no showings found, try another day, genre or price";
        private const string BAD_FIND_OPTIONS = "bad input: date must look like 2026-12-31, today or later, at most 14 " +
            "days ahead, days a number from 1 to 7 and max_price a number above 0";

        // the shape every arm has, false means the input was bad
        private delegate bool ArmHandler(AgentInput[] inputs, AgentSession session, out string result, out string audit_note);

        private readonly KeywordTable<ArmHandler> _arms = new KeywordTable<ArmHandler>();
        private readonly FilmService _film_service;

        private readonly IUserRepository _user_repository;
        private readonly ShowingService _showing_service;
        private readonly BookingService _booking_service;
        private readonly IDatabase _database;
        private readonly ShowingAdminService? _showing_admin_service;

        // true once member_benefit has answered, so a guest hears about membership at most once
        // one Tools is made for each conversation, the same as LastProposal (card 521, irwin)
        private bool _is_benefit_told;

        public Tools(FilmService film_service, ShowingService showing_service, BookingService booking_service, IDatabase database, IUserRepository user_repository, ShowingAdminService? showing_admin_service = null)
        {
            _film_service = film_service;
            _showing_service = showing_service;
            _user_repository = user_repository;
            _booking_service = booking_service;
            _database = database;
            _showing_admin_service = showing_admin_service;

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
            Role[] admin_only = { Role.Admin };
            _arms.Add(SHOWING_OCCUPANCY, admin_only, ReportOccupancy);
            _arms.Add(SALES_SUMMARY, admin_only, ReportSales);
            _arms.Add(FIND_MEMBERS, admin_only, FindMembers);
            _arms.Add(PREPARE_SHOWING, admin_only, PrepareShowing);
            _arms.Add(DAILY_BRIEF, admin_only, DailyBrief);
            _arms.Add(SUGGEST_SHOWING, admin_only, SuggestShowing);
            _arms.Add(RECENT_ACTIVITY, admin_only, RecentActivity);
            _arms.Add(PROBLEM_ALERTS, admin_only, ProblemAlerts);
            _arms.Add(SUGGEST_PRICE, admin_only, SuggestPrice);
            _arms.Add(MEMBER_BENEFIT, new Role[] { Role.Guest }, MemberBenefit);
            _arms.Add(WHATS_ON, everyone, WhatsOn);
            _arms.Add(RECOMMEND_FILMS, everyone, RecommendFilms);
            _arms.Add(OPEN_PAGE, everyone, OpenPage);
            _arms.Add(FIND_OPTIONS, everyone, FindOptions);
            _arms.Add(REMEMBER_FACT, new Role[] { Role.Customer }, RememberFact);
        }

        // set by prepare_booking so the person can check it and confirm
        public BookingProposal? LastProposal { get; private set; }
        // BUG-20: the warnings that go with the proposal (a clash, a cheaper or quieter showing), "" when there is none.
        // the person sees these and the price line, never the raw tool text
        public string LastProposalNotes { get; private set; } = "";

        // set by prepare_showing so the admin can check it and confirm
        public ShowingProposal? LastShowingProposal { get; private set; }

        // the last price change suggested by suggest_price, nothing is changed until the admin confirms it (card 520)
        public PriceProposal? LastPriceProposal { get; private set; }

        // the page open_page chose for the person, the chat panel moves there (card 523)
        public PageLink? LastPage { get; private set; }

        private bool ProblemAlerts(AgentInput[] inputs, AgentSession session, out string result, out string audit_note)
        {
            DateTime now = DateTime.Now;
            ShowingOccupancy[] rows = _database.GetShowingOccupancy(now, now.AddDays(2));
            int this_week = _database.GetCancelledCount(now.AddDays(-7), now);
            int last_week = _database.GetCancelledCount(now.AddDays(-14), now.AddDays(-7));
            audit_note = rows.Length + " showings";

            // a showing in the next two days with no sold seat at all
            result = "";
            int listed = 0;
            int hidden = 0;
            for (int index = 0; index < rows.Length; index++)
            {
                ShowingOccupancy row = rows[index];
                if (row.SeatsSold > 0)
                {
                    continue;
                }
                if (listed >= MAX_REPORT_ROWS)
                {
                    hidden++;
                    continue;
                }

                listed++;
                result = result + (result == "" ? "" : "\n") + "no bookings | " + row.ShowingId + " | " + TitleOf(row.FilmId) + " | screen " + row.ScreenId
                    + " | " + row.StartsAt.ToString(START_FORMAT, CultureInfo.InvariantCulture) + " | " + row.SeatsSold + "/" + row.SeatsTotal;
            }
            if (hidden > 0)
            {
                result = result + "\nand " + hidden + " more";
            }

            // there is no cancel date, so a cancelled booking counts in the week it was made
            if (this_week > last_week)
            {
                result = result + (result == "" ? "" : "\n") + "cancellations are up: " + this_week + " this week, " + last_week
                    + " last week (counted by the day the booking was made)";
            }
            if (result == "")
            {
                result = "no problems found";
            }
            return true;
        }

        private bool SuggestPrice(AgentInput[] inputs, AgentSession session, out string result, out string audit_note)
        {
            audit_note = "";
            DateTime today = DateTime.Today;
            ShowingOccupancy[] rows = _database.GetShowingOccupancy(today.AddDays(-14), today);

            // each film once, over all its showings of the last two weeks: the quietest film under 15% full
            bool found = false;
            int quiet_film_id = 0;
            int quiet_percent = 100;
            for (int index = 0; index < rows.Length; index++)
            {
                int film_id = rows[index].FilmId;
                bool seen = false;
                for (int earlier = 0; earlier < index; earlier++)
                {
                    if (rows[earlier].FilmId == film_id)
                    {
                        seen = true;
                    }
                }
                if (seen)
                {
                    continue;
                }

                int sold = 0;
                int total = 0;
                for (int other = 0; other < rows.Length; other++)
                {
                    if (rows[other].FilmId == film_id)
                    {
                        sold = sold + rows[other].SeatsSold;
                        total = total + rows[other].SeatsTotal;
                    }
                }
                if (total == 0)
                {
                    continue;
                }

                int percent = sold * 100 / total;
                if (percent < QUIET_FILM_PERCENT && (!found || percent < quiet_percent))
                {
                    found = true;
                    quiet_percent = percent;
                    quiet_film_id = film_id;
                }
            }

            if (!found)
            {
                result = "no suggestion: no film was under " + QUIET_FILM_PERCENT + "% full in the last two weeks";
                return true;
            }
            if (_showing_admin_service == null)
            {
                result = "this arm is not available right now";
                return false;
            }

            // the next showing of that film that has not started
            string title = TitleOf(quiet_film_id);
            Showing[] all_showings = _showing_admin_service.ListShowings();
            Showing? next_showing = null;
            for (int index = 0; index < all_showings.Length; index++)
            {
                if (all_showings[index].FilmId == quiet_film_id && all_showings[index].StartsAt > DateTime.Now
                    && (next_showing == null || all_showings[index].StartsAt < next_showing.StartsAt))
                {
                    next_showing = all_showings[index];
                }
            }
            if (next_showing == null)
            {
                result = "no suggestion: " + title + " has no upcoming showing";
                return true;
            }

            // 20% off in whole rupees, and only if that is really lower and above zero
            decimal old_price = next_showing.Price;
            decimal new_price = Math.Round(old_price * PRICE_CUT, 0, MidpointRounding.AwayFromZero);
            if (new_price <= 0 || new_price >= old_price)
            {
                result = "no suggestion: the price of showing " + next_showing.Id + " cannot go lower";
                return true;
            }

            LastPriceProposal = new PriceProposal(next_showing.Id, old_price, new_price);
            result = "price proposal, not changed yet: " + title + " | showing " + next_showing.Id
                + " | " + next_showing.StartsAt.ToString(START_FORMAT, CultureInfo.InvariantCulture)
                + " | from Rs " + old_price.ToString("0.00", CultureInfo.InvariantCulture)
                + " to Rs " + new_price.ToString("0.00", CultureInfo.InvariantCulture)
                + " | " + quiet_percent + "% full over the last two weeks";
            audit_note = "film " + quiet_film_id + ", showing " + next_showing.Id;
            return true;
        }

        private bool DailyBrief(AgentInput[] inputs, AgentSession session, out string result, out string audit_note)
        {
            DateTime today = DateTime.Today;
            FilmSales[] sales = _database.GetFilmSales(today, today.AddDays(1));
            ShowingOccupancy[] rows = _database.GetShowingOccupancy(today, today.AddDays(1));
            audit_note = rows.Length + " showings";

            int total_seats = 0;
            decimal total_money = 0;
            for (int index = 0; index < sales.Length; index++)
            {
                total_seats = total_seats + sales[index].SeatsSold;
                total_money = total_money + sales[index].MoneyTaken;
            }
            result = "money taken today: Rs " + total_money.ToString("0.00", CultureInfo.InvariantCulture) + " for " + total_seats + " seats";

            if (rows.Length == 0)
            {
                result = result + "\nno showings today";
                return true;
            }

            // the emptiest first, then only the sold out showings and the ones under 10% full
            SortOccupancy(rows);
            int listed = 0;
            int hidden = 0;
            for (int index = 0; index < rows.Length; index++)
            {
                ShowingOccupancy row = rows[index];
                bool sold_out = row.SeatsTotal > 0 && row.SeatsSold >= row.SeatsTotal;
                bool quiet = !sold_out && PercentSold(row) < QUIET_PERCENT;
                if (!sold_out && !quiet)
                {
                    continue;
                }
                if (listed >= MAX_REPORT_ROWS)
                {
                    hidden++;
                    continue;
                }

                listed++;
                result = result + "\n" + (sold_out ? "sold out" : "quiet") + " | " + row.ShowingId + " | " + TitleOf(row.FilmId) + " | screen " + row.ScreenId
                    + " | " + row.StartsAt.ToString(START_FORMAT, CultureInfo.InvariantCulture)
                    + " | " + row.SeatsSold + "/" + row.SeatsTotal + " (" + PercentSold(row) + "%)";
            }

            if (listed == 0)
            {
                result = result + "\nno sold out or quiet showings today";
            }
            if (hidden > 0)
            {
                result = result + "\nand " + hidden + " more";
            }
            return true;
        }

        private bool SuggestShowing(AgentInput[] inputs, AgentSession session, out string result, out string audit_note)
        {
            audit_note = "";
            DateTime today = DateTime.Today;
            ShowingOccupancy[] rows = _database.GetShowingOccupancy(today.AddDays(-7), today);

            // the fullest showing of last week, the later one if two are as full
            ShowingOccupancy? busiest = null;
            for (int index = 0; index < rows.Length; index++)
            {
                if (PercentSold(rows[index]) >= BUSY_PERCENT && (busiest == null || OccupancyComesAfter(rows[index], busiest)))
                {
                    busiest = rows[index];
                }
            }

            if (busiest == null)
            {
                result = "no suggestion: no showing was at least " + BUSY_PERCENT + "% full last week";
                return true;
            }
            if (_showing_admin_service == null)
            {
                result = "this arm is not available right now";
                return false;
            }

            Film? film = _film_service.FindById(busiest.FilmId);
            if (film == null)
            {
                result = "no suggestion: film " + busiest.FilmId + " does not exist any more";
                return true;
            }

            // the price of that showing, or of any other showing of the same film
            Showing[] all_showings = _showing_admin_service.ListShowings();
            decimal price = 0;
            for (int index = 0; index < all_showings.Length; index++)
            {
                if (all_showings[index].Id == busiest.ShowingId)
                {
                    price = all_showings[index].Price;
                    break;
                }
                if (all_showings[index].FilmId == busiest.FilmId && price == 0)
                {
                    price = all_showings[index].Price;
                }
            }
            if (price <= 0)
            {
                result = "no suggestion: no price is known for " + film.Title;
                return true;
            }

            // the same screen and time of day one week later, then a week further while that time is taken
            DateTime candidate = busiest.StartsAt.AddDays(7);
            while (candidate <= DateTime.Now)
            {
                candidate = candidate.AddDays(7);
            }

            for (int attempt = 0; attempt < SUGGEST_TRIES; attempt++)
            {
                bool clash = false;
                for (int index = 0; index < all_showings.Length; index++)
                {
                    if (all_showings[index].ScreenId == busiest.ScreenId && all_showings[index].StartsAt == candidate)
                    {
                        clash = true;
                    }
                }

                if (!clash)
                {
                    LastShowingProposal = new ShowingProposal(busiest.FilmId, busiest.ScreenId, candidate, price);
                    result = "proposal: " + film.Title + " on screen " + busiest.ScreenId + " at " + candidate.ToString(START_FORMAT, CultureInfo.InvariantCulture)
                        + " for Rs " + price.ToString("0.00", CultureInfo.InvariantCulture) + ", nothing is saved until the admin confirms it on the card";
                    audit_note = "film " + busiest.FilmId + ", screen " + busiest.ScreenId;
                    return true;
                }
                candidate = candidate.AddDays(7);
            }

            result = "no suggestion: no free time found in the next " + SUGGEST_TRIES + " weeks";
            return true;
        }

        private bool RecentActivity(AgentInput[] inputs, AgentSession session, out string result, out string audit_note)
        {
            AuditLogEntry[] entries = _user_repository.GetRecentAudit(RECENT_COUNT);
            audit_note = entries.Length + " entries";
            if (entries.Length == 0)
            {
                result = "no activity yet";
                return true;
            }

            // time, user and action only: the details can hold emails or other personal data
            result = "";
            for (int index = 0; index < entries.Length && index < RECENT_COUNT; index++)
            {
                AuditLogEntry entry = entries[index];
                result = result + (result == "" ? "" : "\n") + entry.CreatedAt.ToString(START_FORMAT, CultureInfo.InvariantCulture)
                    + " | " + (entry.UserId.HasValue ? "user " + entry.UserId.Value : "nobody") + " | " + entry.Action;
            }
            return true;
        }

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
                new ArmInfo(LIST_SHOWINGS, "list the showings of a film that have not started, " +
                "optionally only from and to a date (yyyy-MM-dd, at most 14 days)", new string[] { "film_id", "from", "to" }),
                new ArmInfo(CHECK_FREE_SEATS, "list the free seats of a showing", new string[] { "showing_id" }),
                new ArmInfo(PREPARE_BOOKING, "price seats for a showing, nothing is saved until the person confirms", 
                new string[] { "showing_id", "seat_codes", "max_total" }),
                new ArmInfo(FIND_BOOKING, "find a booking by its reference", new string[] { "reference", "email" }),
                new ArmInfo(SUGGEST_SEATS, "suggests up to three blocks of seats for a showing, nothing is saved", 
                new string[] { "showing_id", "seat_count" }),
                new ArmInfo(NEXT_BEST_SHOWING, "when a showing is full, find the nearest other showing of the same film or " +
                "genre that has seats together", new string[] { "showing_id", "seat_count" }),
                new ArmInfo(POINTS_TO_NEXT_TIER, "for a member: points needed for the next tier and the points a booking earns",
                new string[] { "showing_id", "seat_codes" }),
                new ArmInfo(DOUBLE_FEATURE, "two films one after the other on one day: the second starts 15 to 45 minutes after " +
                "the first ends", new string[] { "date" }),
                new ArmInfo(MY_BOOKINGS, "for a member: own upcoming bookings with film, time, seats and reference",
                new string[0]),
                new ArmInfo(MEMBER_BENEFIT, "for a guest only: the points and discounts they would get as a member on this total." +
                " say it once, never push, offer the sign up page", new string[] { "total" }),
                new ArmInfo(WHATS_ON, "every showing still to start, all films, with time, screen, price and free seats. " +
                "date is yyyy-MM-dd, empty for today. days is 1 to 7, empty for one day, 7 for this week", new string[] { "date", "days" }),
                new ArmInfo(RECOMMEND_FILMS, "films like a film (give film_id or title), or for a signed in member with neither, " +
                "films like the ones they booked. only films the person is old enough for", new string[] { "film_id", "title" }),
                new ArmInfo(OPEN_PAGE, "take the person to a page of the site instead of only telling them. " +
                "page is one of sign_in, create_account, whats_on (title to search), film (film_id), seat_map (showing_id, " +
                "seat_codes to pick), my_bookings (members), front_desk (staff and admin), admin_overview, admin_films, " +
                "admin_showings, admin_members, admin_tiers, admin_staff, admin_assistant (admin only). it never fills in or " +
                "sends a form", new string[] { "page", "film_id", "showing_id", "seat_codes", "title" }),
                new ArmInfo(FIND_OPTIONS, "films and showings by genre, day and price in one call, nothing is saved. " +
                "genre is optional and ignores case. date is yyyy-MM-dd, empty for today. days is 1 to 7. " +
                "max_price is the most one ticket may cost in Rs", new string[] { "genre", "date", "days", "max_price" }),
                new ArmInfo(REMEMBER_FACT, "for a member: remember one liking for next time, only when the member says it. " +
                "kind is genre (a genre of our films) or screen (1 or 2), value is that genre or screen number", 
                new string[] { "kind", "value" }),
                new ArmInfo(SHOWING_OCCUPANCY, "admin only: seats sold out of seats for each showing in a date range (yyyy-MM-dd, " +
                "at most 31 days), the emptiest first", new string[] { "from", "to" }),
                new ArmInfo(SALES_SUMMARY, "admin only: seats sold and money taken per film in a date range (yyyy-MM-dd, " +
                "at most 31 days)", new string[] { "from", "to" }),
                new ArmInfo(FIND_MEMBERS, "admin only: find members by tier (Standard, Silver or Gold) or by part of the name", 
                new string[] { "tier", "name" }),
                new ArmInfo(PREPARE_SHOWING, "admin only: propose a new showing, nothing is saved until the admin confirms it on " +
                "the card", new string[] { "film_id", "screen_id", "starts_at", "price" }),
                new ArmInfo(DAILY_BRIEF, "admin only: today in one look, the money taken, the sold out showings and the showings " +
                "under 10% full", new string[0]),
                new ArmInfo(SUGGEST_SHOWING, "admin only: from last week occupancy, propose one more showing of the busiest film, " +
                "nothing is saved until the admin confirms it on the card", new string[0]),
                new ArmInfo(RECENT_ACTIVITY, "admin only: the last 20 audit log entries, time, user and action only", 
                new string[0]),
                new ArmInfo(PROBLEM_ALERTS, "admin only: showings in the next two days with no bookings, and whether " +
                "cancellations are up on last week", new string[0]),
                new ArmInfo(SUGGEST_PRICE, "admin only: when a film was under 15% full over the last two weeks, propose a " +
                "lower price for its next showing, nothing is changed until the admin confirms it", new string[0])
            };
        }

        // card 509: the admin only arms, filled in one by one after their red tests
        private bool ReportOccupancy(AgentInput[] inputs, AgentSession session, out string result, out string audit_note)
        {
            audit_note = "";
            if (!TryReadReportRange(inputs, out DateTime from_time, out DateTime to_time))
            {
                result = BAD_REPORT_RANGE;
                return false;
            }

            ShowingOccupancy[] rows = _database.GetShowingOccupancy(from_time, to_time);
            SortOccupancy(rows);
            audit_note = rows.Length + " showings";
            if (rows.Length == 0)
            {
                result = "no showings found";
                return true;
            }

            result = "";
            for (int index = 0; index < rows.Length && index < MAX_REPORT_ROWS; index++)
            {
                ShowingOccupancy row = rows[index];
                result = result + (result == "" ? "" : "\n") + row.ShowingId + " | " + TitleOf(row.FilmId) + " | screen " + row.ScreenId
                    + " | " + row.StartsAt.ToString(START_FORMAT, CultureInfo.InvariantCulture)
                    + " | " + row.SeatsSold + "/" + row.SeatsTotal + " (" + PercentSold(row) + "%)";
            }

            if (rows.Length > MAX_REPORT_ROWS)
            {
                result = result + "\nand " + (rows.Length - MAX_REPORT_ROWS) + " more";
            }
            return true;
        }

        // the from and to days of a report as whole days: from the start of from up to the start of the day after to.
        // false if a day is bad, from is after to, or they are more than 31 days apart (card 509)
        private static bool TryReadReportRange(AgentInput[] inputs, out DateTime from_time, out DateTime to_time)
        {
            to_time = DateTime.MinValue;
            if (!TryReadDay(ReadInput(inputs, "from"), out from_time) || !TryReadDay(ReadInput(inputs, "to"), out DateTime to_day)
                || to_day < from_time || (to_day - from_time).TotalDays > MAX_REPORT_DAYS)
            {
                return false;
            }

            to_time = to_day.AddDays(1);
            return true;
        }

        private static int PercentSold(ShowingOccupancy row)
        {
            return row.SeatsTotal > 0 ? row.SeatsSold * 100 / row.SeatsTotal : 0;
        }

        // true when first goes after second: fuller, or as full and later
        private static bool OccupancyComesAfter(ShowingOccupancy first, ShowingOccupancy second)
        {
            if (PercentSold(first) != PercentSold(second))
            {
                return PercentSold(first) > PercentSold(second);
            }
            return first.StartsAt > second.StartsAt;
        }

        // emptiest first, by insertion: a report is a few dozen rows
        private static void SortOccupancy(ShowingOccupancy[] rows)
        {
            for (int index = 1; index < rows.Length; index++)
            {
                ShowingOccupancy current = rows[index];
                int position = index - 1;
                while (position >= 0 && OccupancyComesAfter(rows[position], current))
                {
                    rows[position + 1] = rows[position];
                    position--;
                }
                rows[position + 1] = current;
            }
        }

        private bool ReportSales(AgentInput[] inputs, AgentSession session, out string result, out string audit_note)
        {
            audit_note = "";
            if (!TryReadReportRange(inputs, out DateTime from_time, out DateTime to_time))
            {
                result = BAD_REPORT_RANGE;
                return false;
            }

            FilmSales[] rows = _database.GetFilmSales(from_time, to_time);
            audit_note = rows.Length + " films";
            if (rows.Length == 0)
            {
                result = "no sales found";
                return true;
            }

            // the best film first, by insertion
            for (int index = 1; index < rows.Length; index++)
            {
                FilmSales current = rows[index];
                int position = index - 1;
                while (position >= 0 && rows[position].MoneyTaken < current.MoneyTaken)
                {
                    rows[position + 1] = rows[position];
                    position--;
                }
                rows[position + 1] = current;
            }

            result = "";
            int total_seats = 0;
            decimal total_money = 0;
            for (int index = 0; index < rows.Length; index++)
            {
                total_seats = total_seats + rows[index].SeatsSold;
                total_money = total_money + rows[index].MoneyTaken;
                if (index < MAX_REPORT_ROWS)
                {
                    result = result + (result == "" ? "" : "\n") + TitleOf(rows[index].FilmId) + " | " + rows[index].SeatsSold
                        + " seats | Rs " + rows[index].MoneyTaken.ToString("0.00", CultureInfo.InvariantCulture);
                }
            }

            if (rows.Length > MAX_REPORT_ROWS)
            {
                result = result + "\nand " + (rows.Length - MAX_REPORT_ROWS) + " more";
            }
            result = result + "\ntotal | " + total_seats + " seats | Rs " + total_money.ToString("0.00", CultureInfo.InvariantCulture);
            return true;
        }

        private bool FindMembers(AgentInput[] inputs, AgentSession session, out string result, out string audit_note)
        {
            audit_note = "";
            string tier_text = ReadInput(inputs, "tier").Trim();
            string name_part = ReadInput(inputs, "name").Trim();
            Tier wanted_tier = Tier.Standard;
            bool has_tier = tier_text != "";

            if (has_tier && (!Enum.TryParse(tier_text, true, out wanted_tier) || !Enum.IsDefined(wanted_tier)))
            {
                result = BAD_TIER;
                return false;
            }

            // only id, name, tier and points: never email, phone or anything secret
            Member[] members = _database.GetAllMembers();
            int found_count = 0;
            result = "";
            for (int index = 0; index < members.Length; index++)
            {
                Member member = members[index];
                if (has_tier && member.Tier != wanted_tier)
                {
                    continue;
                }
                if (name_part != "" && member.Name.IndexOf(name_part, StringComparison.OrdinalIgnoreCase) < 0)
                {
                    continue;
                }

                found_count++;
                if (found_count <= MAX_REPORT_ROWS)
                {
                    result = result + (result == "" ? "" : "\n") + member.Id + " | " + member.Name + " | " + member.Tier + " | " + member.Points + " points";
                }
            }

            audit_note = found_count + " members";
            if (found_count == 0)
            {
                result = "no members found";
            }
            else if (found_count > MAX_REPORT_ROWS)
            {
                result = result + "\nand " + (found_count - MAX_REPORT_ROWS) + " more";
            }
            return true;
        }

        private bool PrepareShowing(AgentInput[] inputs, AgentSession session, out string result, out string audit_note)
        {
            audit_note = "";
            result = "";
            if (!int.TryParse(ReadInput(inputs, "film_id"), NumberStyles.None, CultureInfo.InvariantCulture, out int film_id))
            {
                result = BAD_FILM_ID;
                return false;
            }
            if (!int.TryParse(ReadInput(inputs, "screen_id"), NumberStyles.None, CultureInfo.InvariantCulture, out int screen_id) || screen_id <= 0)
            {
                result = BAD_SCREEN_ID;
                return false;
            }
            if (!DateTime.TryParseExact(ReadInput(inputs, "starts_at"), START_FORMAT, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime starts_at)
                || starts_at <= DateTime.Now)
            {
                result = BAD_START;
                return false;
            }
            if (!decimal.TryParse(ReadInput(inputs, "price"), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out decimal price) || price <= 0)
            {
                result = BAD_PRICE;
                return false;
            }

            Film? film = _film_service.FindById(film_id);
            if (film == null)
            {
                result = "bad input: film " + film_id + " does not exist";
                return false;
            }
            if (_showing_admin_service == null)
            {
                result = "this arm is not available right now";
                return false;
            }

            // the same clash rule as the admin page: one screen cannot start two showings at the same time
            Showing[] all_showings = _showing_admin_service.ListShowings();
            for (int index = 0; index < all_showings.Length; index++)
            {
                if (all_showings[index].ScreenId == screen_id && all_showings[index].StartsAt == starts_at)
                {
                    result = "cannot propose: screen " + screen_id + " already has a showing at " + starts_at.ToString(START_FORMAT, CultureInfo.InvariantCulture);
                    audit_note = "clash";
                    return true;
                }
            }

            LastShowingProposal = new ShowingProposal(film_id, screen_id, starts_at, price);
            result = "proposal: " + film.Title + " on screen " + screen_id + " at " + starts_at.ToString(START_FORMAT, CultureInfo.InvariantCulture)
                + " for Rs " + price.ToString("0.00", CultureInfo.InvariantCulture) + ", nothing is saved until the admin confirms it on the card";
            audit_note = "film " + film_id + ", screen " + screen_id;
            return true;
        }

        public string Run(string arm_name, AgentInput[] inputs, AgentSession session)
        {
            LastProposal = null;
            LastProposalNotes = "";
            LastShowingProposal = null;
            LastPriceProposal = null;
            LastPage = null;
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
        private string DescribeShowings(Showing[] showings, out int upcoming_count)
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
                result += ShowingLine(showing, "");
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


            // card 512: an optional budget, a total above it never becomes a proposal
            string max_total_text = ReadInput(inputs, "max_total");
            bool has_budget = max_total_text != "";
            decimal max_total = 0m;
            if (has_budget && (!decimal.TryParse(max_total_text, NumberStyles.Number, CultureInfo.InvariantCulture, out max_total)
                || max_total <= 0))
            {
                result = BAD_MAX_TOTAL;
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

            if (has_budget && priced.TotalPrice > max_total)
            {
                result = "the total is Rs " + priced.TotalPrice.ToString("0.00", CultureInfo.InvariantCulture)
                    + ", above the budget of Rs " + max_total.ToString("0.00", CultureInfo.InvariantCulture)
                    + ", no proposal was made. Suggest fewer seats or another showing";
                audit_note = "over budget";
                return true;
            }

            LastProposal = new BookingProposal(showing_id, film_title, priced.StartTime, priced.SeatCodes,
                priced.TotalPrice, priced.DiscountAmount, priced.PointsEarned, priced.PointsToUse);

            result = "proposal, not booked yet: " + film_title
                + " | " + priced.StartTime.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)
                + " | seats " + string.Join(", ", seat_codes)
                + " | Rs " + priced.TotalPrice.ToString("0.00", CultureInfo.InvariantCulture)
                + " | discount Rs " + priced.DiscountAmount.ToString("0.00", CultureInfo.InvariantCulture)
                + " | points earned " + priced.PointsEarned;

            string end_text = EndText(priced.StartTime, film == null ? 0 : film.DurationMinutes);
            if (end_text != "")
            {
                result = result + " | " + end_text;
            }

            audit_note = seat_codes.Length + " seats";
            string notes = ClashWarning(session, showing_id, priced.StartTime, film)
                + CheaperOrQuieter(session, showing_id, seat_codes.Length);
            LastProposalNotes = notes.Trim();
            result = result + notes;
            return true;
        }

        private string CheaperOrQuieter(AgentSession session, int showing_id, int seat_count)
        {
            if (session.Role != Role.Customer)
            {
                return "";
            }

            Showing? chosen = _showing_service.FindShowing(showing_id);
            if (chosen == null)
            {
                return "";
            }

            // the other showings of the same film on the same day with enough free seats, cheaper or less than half full
            Showing[] same_film = _showing_service.GetShowingsForFilm(chosen.FilmId);
            Showing[] found = new Showing[same_film.Length];
            int found_count = 0;
            for (int index = 0; index < same_film.Length; index++)
            {
                Showing other = same_film[index];
                if (other.Id == showing_id || other.StartsAt.Date != chosen.StartsAt.Date)
                {
                    continue;
                }

                string[]? free_seats = _showing_service.GetFreeSeats(other.Id);
                if (free_seats == null || free_seats.Length < seat_count)
                {
                    continue;
                }

                if (other.Price < chosen.Price || IsQuiet(other))
                {
                    found[found_count] = other;
                    found_count++;
                }
            }

            // the earliest first, by insertion
            for (int index = 1; index < found_count; index++)
            {
                Showing current = found[index];
                int position = index - 1;
                while (position >= 0 && found[position].StartsAt > current.StartsAt)
                {
                    found[position + 1] = found[position];
                    position--;
                }
                found[position + 1] = current;
            }

            string hints = "";
            for (int index = 0; index < found_count && index < MAX_HINTS; index++)
            {
                Showing other = found[index];
                bool cheaper = other.Price < chosen.Price;
                bool quiet = IsQuiet(other);
                string what = "";
                if (cheaper)
                {
                    what = "Rs " + (chosen.Price - other.Price).ToString("0.##", CultureInfo.InvariantCulture) + " cheaper";
                }
                if (cheaper && quiet)
                {
                    what = what + " and quieter";
                }
                else if (quiet)
                {
                    what = "quieter";
                }

                hints = hints + "\nalso that day: the " + other.StartsAt.ToString("HH:mm", CultureInfo.InvariantCulture)
                    + " is " + what + " (showing " + other.Id + ")";
            }
            return hints;
        }

        // less than half of the seats of the showing are taken
        private static bool IsQuiet(Showing showing)
        {
            int total = showing.SeatGrid.Rows * showing.SeatGrid.SeatsPerRow;
            return showing.SeatGrid.ListTakenSeats().Length * 2 < total;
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

        // the end of a showing as text, from its start and the length of its film (card 518).
        // empty when the length is unknown, so we never guess. no date after midnight: the start time already shows the day
        private static string EndText(DateTime starts_at, int duration_minutes)
        {
            if (duration_minutes <= 0)
            {
                return "";
            }

            DateTime ends_at = starts_at.AddMinutes(duration_minutes);
            string text = "ends " + ends_at.ToString("HH:mm", CultureInfo.InvariantCulture);

            return ends_at.Date == starts_at.Date ? text : text + " the next day";
        }

        // id | screen | time | price, the title when there is one, and when it ends (card 518)
        private string ShowingLine(Showing showing, string title)
        {
            string line = showing.Id + " | screen " + showing.ScreenId + " | "
                + showing.StartsAt.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)
                + " | Rs " + showing.Price.ToString("0.00", CultureInfo.InvariantCulture);

            if (title != "")
            {
                line = line + " | " + title;
            }

            Film? film = _film_service.FindById(showing.FilmId);
            string end_text = EndText(showing.StartsAt, film == null ? 0 : film.DurationMinutes);

            return end_text == "" ? line : line + " | " + end_text;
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

        // remember_fact (card 501): a liking for next time. the text is built here from a kind and a value, so free text
        // from the person can never be saved: no name, no phone number, no password
        private bool RememberFact(AgentInput[] inputs, AgentSession session, out string result, out string audit_note)
        {
            audit_note = "";
            if (!session.MemberId.HasValue)
            {
                result = BAD_REMEMBER_MEMBER;
                return false;
            }

            string kind = ReadInput(inputs, "kind").Trim().ToLowerInvariant();
            string value = ReadInput(inputs, "value").Trim();
            string fact = "";
            if (kind == "genre")
            {
                string genre = RealGenre(value);
                if (genre != "")
                {
                    fact = "likes genre " + genre;
                }
            }
            else if (kind == "screen" && int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out int screen_number)
                && screen_number >= 1 && screen_number <= MAX_REMEMBER_SCREEN)
            {
                fact = "usual screen " + screen_number;
            }

            if (fact == "" || !IsSafeFact(fact))
            {
                result = BAD_REMEMBER;
                return false;
            }

            int member_id = session.MemberId.Value;
            string[] last_facts = _database.GetLastAgentFacts(member_id, MEMORY_FACTS);
            for (int index = 0; index < last_facts.Length; index++)
            {
                if (string.Equals(last_facts[index], fact, StringComparison.OrdinalIgnoreCase))
                {
                    audit_note = "already noted";
                    result = "already noted: " + fact;
                    return true;
                }
            }

            _database.SaveAgentFact(member_id, fact, DateTime.Now);
            audit_note = "fact saved";
            result = "noted for next time: " + fact;
            return true;
        }

        // the genre as the films spell it, or "" when no film has this genre (any case)
        private string RealGenre(string value)
        {
            string[] genres = _film_service.ListGenres();
            for (int index = 0; index < genres.Length; index++)
            {
                if (string.Equals(genres[index], value, StringComparison.OrdinalIgnoreCase))
                {
                    return genres[index];
                }
            }
            return "";
        }

        // a short text of letters, digits, spaces and , . - ' with none of the words password, key or card
        private static bool IsSafeFact(string fact)
        {
            if (fact.Length == 0 || fact.Length > MAX_FACT_LENGTH)
            {
                return false;
            }

            string word = "";
            for (int index = 0; index <= fact.Length; index++)
            {
                char letter = index < fact.Length ? fact[index] : ' ';
                if (char.IsLetterOrDigit(letter))
                {
                    word += char.ToLowerInvariant(letter);
                    continue;
                }
                if (letter != ' ' && letter != ',' && letter != '.' && letter != '-' && letter != '\'')
                {
                    return false;
                }
                if (IsBlockedWord(word))
                {
                    return false;
                }
                word = "";
            }
            return true;
        }

        // whole words only, so "monkey" and "cardigan" are fine
        private static bool IsBlockedWord(string word)
        {
            return word == "password" || word == "passwords" || word == "key" || word == "keys"
                || word == "card" || word == "cards";
        }

        // card 501: the last facts of a signed in member, newest first, for the loop. a guest, staff and admin have none.
        // the memory is a help, so a broken database never stops the chat
        public string[] GetMemoryNotes(AgentSession session)
        {
            if (session.Role != Role.Customer || !session.MemberId.HasValue)
            {
                return new string[0];
            }

            try
            {
                return _database.GetLastAgentFacts(session.MemberId.Value, MEMORY_FACTS);
            }
            catch (Exception)
            {
                return new string[0];
            }
        }

        // find_options (card 470): genre, day and price in one call, so one request is one step. it only reads
        private bool FindOptions(AgentInput[] inputs, AgentSession session, out string result, out string audit_note)
        {
            audit_note = "";
            string genre = ReadInput(inputs, "genre").Trim();
            string date_text = ReadInput(inputs, "date");
            string days_text = ReadInput(inputs, "days");
            string price_text = ReadInput(inputs, "max_price");
            DateTime first_day = DateTime.Today;
            int day_count = 1;
            decimal max_price = decimal.MaxValue;

            // the same date and days rules as whats_on
            if ((date_text != "" && (!TryReadDay(date_text, out first_day) || first_day < DateTime.Today
                    || (first_day - DateTime.Today).TotalDays > MAX_RANGE_DAYS))
                || (days_text != "" && (!int.TryParse(days_text, out day_count) || day_count < 1 || day_count > MAX_WHATS_ON_DAYS))
                || (price_text != "" && (!decimal.TryParse(price_text, NumberStyles.Number, CultureInfo.InvariantCulture, out max_price)
                    || max_price <= 0)))
            {
                result = BAD_FIND_OPTIONS;
                return false;
            }

            FindOptionsTool finder = new FindOptionsTool(_showing_service);
            Showing[] found = finder.Find(AllFilms(), genre, first_day, day_count, max_price);
            audit_note = found.Length + " options";
            if (found.Length == 0)
            {
                result = NO_OPTIONS;
                return true;
            }

            int shown_count = found.Length < MAX_FIND_OPTIONS_LINES ? found.Length : MAX_FIND_OPTIONS_LINES;
            result = "";
            for (int index = 0; index < shown_count; index++)
            {
                result += (index == 0 ? "" : "\n") + found[index].StartsAt.ToString(DAY_FORMAT, CultureInfo.InvariantCulture)
                    + " | " + DescribeOnLine(found[index]);
            }
            if (found.Length > shown_count)
            {
                result += "\nand " + (found.Length - shown_count) + " more";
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

        // card 523: picks one page from the fixed list, the address is built here and never taken from the ai
        // the page only opens, the person still types their details and presses Confirm
        private bool OpenPage(AgentInput[] inputs, AgentSession session, out string result, out string audit_note)
        {
            string page = ReadInput(inputs, "page").ToLowerInvariant();
            audit_note = page;
            result = PAGE_OPENED;
            PageLink? link = null;

            switch (page)
            {
                case "sign_in":
                case "create_account":
                    if (session.Role != Role.Guest)
                    {
                        result = PAGE_NOT_FOR_ROLE;
                        return false;
                    }
                    link = page == "sign_in" ? new PageLink("/?open=signin", "the sign in page") : new PageLink("/?open=signup", "the sign up page");
                    break;

                case "whats_on":
                    string title = ReadInput(inputs, "title");
                    if (title.Length > MAX_PAGE_TITLE)
                    {
                        title = title.Substring(0, MAX_PAGE_TITLE);
                    }
                    link = title == ""
                        ? new PageLink("/films.html", "What's on")
                        : new PageLink("/films.html?title=" + Uri.EscapeDataString(title), "What's on");
                    break;

                case "film":
                    if (!int.TryParse(ReadInput(inputs, "film_id"), out int film_id) || _film_service.FindById(film_id) == null)
                    {
                        result = PAGE_NO_FILM;
                        return false;
                    }
                    link = new PageLink("/film.html?id=" + film_id, _film_service.FindById(film_id)!.Title);
                    break;

                case "seat_map":
                    if (!TrySeatMapLink(inputs, out link, out result))
                    {
                        return false;
                    }
                    break;

                case "my_bookings":
                    if (session.Role != Role.Customer)
                    {
                        result = PAGE_NOT_FOR_ROLE;
                        return false;
                    }
                    link = new PageLink("/bookings.html", "My bookings");
                    break;

                case "front_desk":
                    if (session.Role != Role.Staff && session.Role != Role.Admin)
                    {
                        result = PAGE_NOT_FOR_ROLE;
                        return false;
                    }
                    link = new PageLink("/admin.html#desk", "the front desk");
                    break;

                case "admin_overview":
                case "admin_films":
                case "admin_showings":
                case "admin_members":
                case "admin_tiers":
                case "admin_staff":
                case "admin_assistant":
                    if (session.Role != Role.Admin)
                    {
                        result = PAGE_NOT_FOR_ROLE;
                        return false;
                    }
                    string panel = page.Substring("admin_".Length);
                    link = new PageLink("/admin.html#" + panel, "the admin " + panel + " page");
                    break;

                default:
                    audit_note = "not on the list";
                    result = NOT_ON_THE_LIST;
                    return false;
            }

            LastPage = link;
            return true;
        }

        // the seat map of a showing that exists, with up to 6 seats of its grid already picked
        private bool TrySeatMapLink(AgentInput[] inputs, out PageLink? link, out string result)
        {
            link = null;
            result = "";
            if (!int.TryParse(ReadInput(inputs, "showing_id"), out int showing_id))
            {
                result = BAD_SHOWING_ID;
                return false;
            }
            Showing? showing = _showing_service.FindShowing(showing_id);
            if (showing == null)
            {
                result = NO_SUCH_SHOWING;
                return false;
            }

            string url = "/seats.html?showing=" + showing_id;
            string typed = ReadInput(inputs, "seat_codes");
            if (typed != "")
            {
                if (!TryReadSeats(typed, out string[] seat_codes) || seat_codes.Length > MAX_PAGE_SEATS
                    || !AreSeatsOnTheGrid(seat_codes, showing.SeatGrid))
                {
                    result = PAGE_SEATS_BAD;
                    return false;
                }
                url += "&seats=" + string.Join(",", seat_codes);
            }

            link = new PageLink(url, "the seat map");
            result = PAGE_OPENED;
            return true;
        }

        // every seat is a row letter and a number that this showing's grid has
        private static bool AreSeatsOnTheGrid(string[] seat_codes, SeatGrid grid)
        {
            for (int index = 0; index < seat_codes.Length; index++)
            {
                int row = seat_codes[index][0] - 'A';
                if (row < 0 || row >= grid.Rows)
                {
                    return false;
                }
                if (!int.TryParse(seat_codes[index].Substring(1), out int number) || number < 1 || number > grid.SeatsPerRow)
                {
                    return false;
                }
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
