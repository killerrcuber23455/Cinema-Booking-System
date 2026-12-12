// the admin api for films, showings, members, tiers and staff accounts on the website (card 453) (owner: divyesh)
// every rule stays in C#: CatalogStore adds, edits, removes and loads films, ShowingStore adds and removes showings,
// and the services decide which role may do what. this controller only lets staff and admin in, then passes the request on
using System.Security.Claims;
using CinemaBooking.Agent;
using CinemaBooking.Data;
using CinemaBooking.DataStructures;
using CinemaBooking.Models;
using CinemaBooking.Services;
using Microsoft.AspNetCore.Mvc;

namespace CinemaBooking.Web.Controllers
{
    [ApiController]
    [Route("api/admin")]
    public class AdminController : ControllerBase
    {
        private const string NO_FILE_MESSAGE = "choose a film file to upload";
        private const string NOT_CSV_MESSAGE = "the film file must be a .csv file";
        private const string CSV_EXTENSION = ".csv";
        private const string TMDB_ADMIN_ONLY_MESSAGE = "only an admin can refresh the films from TMDB";
        private const string NO_TMDB_KEY_MESSAGE = "no TMDB key is set, add Tmdb:ApiKey to appsettings.json";
        private const string TMDB_AUDIT_ACTION = "tmdb_refresh";
        private const int SEARCH_RESULTS = 5;
        private const string AGENT_AUDIT_PREFIX = "agent_";
        private const int RECENT_ACTIVITY = 25;

        private readonly CatalogStore _catalog_store;
        private readonly ShowingStore _showing_store;
        private readonly ShowingAdminService _showing_admin_service;
        private readonly FilmService _film_service;
        private readonly MemberService _member_service;
        private readonly AuthService _auth_service;
        private readonly AdminOverviewService _overview_service;
        private readonly AssistantSwitch _assistant_switch;
        private readonly IConfiguration _configuration;
        private readonly IUserRepository _user_repository;
        private readonly TmdbRefreshHolder _tmdb_holder;

        public AdminController(CatalogStore catalog_store, ShowingStore showing_store,
            ShowingAdminService showing_admin_service, FilmService film_service,
            MemberService member_service, AuthService auth_service, AdminOverviewService overview_service,
            AssistantSwitch assistant_switch, IConfiguration configuration, IUserRepository user_repository,
            TmdbRefreshHolder tmdb_holder)
        {
            _tmdb_holder = tmdb_holder;
            _assistant_switch = assistant_switch;
            _configuration = configuration;
            _user_repository = user_repository;
            _overview_service = overview_service;
            _catalog_store = catalog_store;
            _showing_store = showing_store;
            _showing_admin_service = showing_admin_service;
            _film_service = film_service;
            _member_service = member_service;
            _auth_service = auth_service;
        }

        // ---------- overview and the staff desk ----------

        // GET api/admin/overview   today's numbers, showings and newest bookings, worked out by AdminOverviewService
        [HttpGet("overview")]
        public IActionResult Overview()
        {
            IActionResult? refused = RefuseIfNotStaff(out Role role);
            if (refused != null)
            {
                return refused;
            }

            string error_message;
            OverviewReport? report = _overview_service.BuildReport(role, out error_message);
            if (report == null)
            {
                return BadRequest(new { message = error_message });
            }
            return Ok(report);
        }

        // GET api/admin/bookings/ILE-4821   the staff desk looks up any booking by its reference
        [HttpGet("bookings/{reference}")]
        public IActionResult FindBooking(string reference)
        {
            IActionResult? refused = RefuseIfNotStaff(out Role role);
            if (refused != null)
            {
                return refused;
            }

            string error_message;
            DeskBooking? booking = _overview_service.FindForDesk(role, reference, out error_message);
            if (booking == null)
            {
                return NotFound(new { message = error_message });
            }
            return Ok(booking);
        }

        // ---------- the chat assistant (card 510) ----------

        // GET api/admin/assistant   is it on, is a key set, which model, and what it did lately. admin only
        [HttpGet("assistant")]
        public IActionResult AssistantStatus()
        {
            IActionResult? refused = RefuseIfNotStaff(out Role role);
            if (refused != null)
            {
                return refused;
            }
            if (role != Role.Admin)
            {
                return BadRequest(new { message = AssistantSwitch.ADMIN_ONLY_MESSAGE });
            }

            AuditEntry[] recent = _user_repository.GetRecentAudit(AGENT_AUDIT_PREFIX, RECENT_ACTIVITY);
            ActivityRow[] rows = new ActivityRow[recent.Length];
            for (int index = 0; index < recent.Length; index++)
            {
                rows[index] = new ActivityRow { When = recent[index].When, Action = recent[index].Action, Details = recent[index].Details };
            }

            return Ok(new
            {
                isOn = _assistant_switch.IsOn,
                hasKey = AssistantSwitch.HasKey(_configuration["Ai:ApiKey"]),
                model = _configuration["Ai:Model"] ?? "",
                recent = rows
            });
        }

        // POST api/admin/assistant   { isOn }   AssistantSwitch lets only an admin change it
        [HttpPost("assistant")]
        public IActionResult SetAssistant(AssistantForm form)
        {
            IActionResult? refused = RefuseIfNotStaff(out Role role);
            if (refused != null)
            {
                return refused;
            }

            string error_message;
            if (!_assistant_switch.Set(role, form.IsOn, out error_message))
            {
                return BadRequest(new { message = error_message });
            }
            return Ok(new { isOn = _assistant_switch.IsOn });
        }

        // ---------- films ----------

        // POST api/admin/films   the new film's details. CatalogStore lets only an admin add a film
        [HttpPost("films")]
        public IActionResult AddFilm(FilmForm form)
        {
            IActionResult? refused = RefuseIfNotStaff(out Role role);
            if (refused != null)
            {
                return refused;
            }

            string error_message;
            if (!_catalog_store.AddFilm(form.ToFilm(), role, out error_message))
            {
                return BadRequest(new { message = error_message });
            }
            return Ok(new { id = form.Id });
        }

        // PUT api/admin/films/7   the film's new details. CatalogStore lets only an admin edit a film
        [HttpPut("films/{film_id:int}")]
        public IActionResult EditFilm(int film_id, FilmForm form)
        {
            IActionResult? refused = RefuseIfNotStaff(out Role role);
            if (refused != null)
            {
                return refused;
            }

            // the id comes from the address, so the page cannot edit one film while naming another
            form.Id = film_id;
            string error_message;
            if (!_catalog_store.EditFilm(form.ToFilm(), role, out error_message))
            {
                return BadRequest(new { message = error_message });
            }
            return Ok(new { id = film_id });
        }

        // DELETE api/admin/films/7   CatalogStore lets only an admin remove a film
        [HttpDelete("films/{film_id:int}")]
        public IActionResult RemoveFilm(int film_id)
        {
            IActionResult? refused = RefuseIfNotStaff(out Role role);
            if (refused != null)
            {
                return refused;
            }

            string error_message;
            if (!_catalog_store.RemoveFilm(film_id, role, out error_message))
            {
                return BadRequest(new { message = error_message });
            }
            return Ok(new { id = film_id });
        }

        // POST api/admin/films/upload   a .csv film file as form data, named "file".
        // the file is written to a temporary file so CatalogStore can read it the same way as any film file
        [HttpPost("films/upload")]
        public async Task<IActionResult> UploadFilmFile(IFormFile? file)
        {
            IActionResult? refused = RefuseIfNotStaff(out Role role);
            if (refused != null)
            {
                return refused;
            }

            if (file == null || file.Length == 0)
            {
                return BadRequest(new { message = NO_FILE_MESSAGE });
            }
            if (!file.FileName.EndsWith(CSV_EXTENSION, StringComparison.OrdinalIgnoreCase))
            {
                return BadRequest(new { message = NOT_CSV_MESSAGE });
            }

            string temp_path = Path.Combine(Path.GetTempPath(), "films_" + Guid.NewGuid().ToString("N") + CSV_EXTENSION);
            try
            {
                using (FileStream stream = new FileStream(temp_path, FileMode.CreateNew))
                {
                    await file.CopyToAsync(stream);
                }

                string message;
                bool loaded = _catalog_store.LoadFilmFile(temp_path, role, out message);

                // the message names the file the admin chose, not the server's copy (BUG-14, card 367)
                message = message.Replace(Path.GetFileName(temp_path), Path.GetFileName(file.FileName));
                if (!loaded)
                {
                    return BadRequest(new { message });
                }
                return Ok(new { message });
            }
            finally
            {
                // the uploaded copy is never kept on the server
                if (System.IO.File.Exists(temp_path))
                {
                    System.IO.File.Delete(temp_path);
                }
            }
        }

        // POST api/admin/films/tmdb   adds the films now playing from TMDB, admin only (card 485)
        // TmdbRefreshService saves each new film to SQL first and keeps the ones already there
        [HttpPost("films/tmdb")]
        public async Task<IActionResult> RefreshFromTmdb(CancellationToken cancel)
        {
            IActionResult? refused = RefuseIfNotStaff(out Role role);
            if (refused != null)
            {
                return refused;
            }
            if (role != Role.Admin)
            {
                return StatusCode(StatusCodes.Status403Forbidden, new { message = TMDB_ADMIN_ONLY_MESSAGE });
            }
            if (_tmdb_holder.Service == null)
            {
                return BadRequest(new { message = NO_TMDB_KEY_MESSAGE });
            }

            TmdbRefreshResult result = await _tmdb_holder.Service.RefreshAsync(role, cancel);
            if (!result.Ok)
            {
                return BadRequest(new { message = result.Message });
            }

            UserRecord? account = _user_repository.FindByEmail(User.FindFirstValue(ClaimTypes.Email) ?? "");
            _user_repository.WriteAudit(account?.Id, TMDB_AUDIT_ACTION, result.Message);
            return Ok(new { message = result.Message, added = result.Added });
        }

        // ---------- showings ----------

        // GET api/admin/showings   every showing in time order, with its film title
        [HttpGet("showings")]
        public ActionResult<ShowingRow[]> ListShowings()
        {
            IActionResult? refused = RefuseIfNotStaff(out _);
            if (refused != null)
            {
                return (ActionResult)refused;
            }

            Showing[] showings = _showing_admin_service.ListShowings();
            ShowingRow[] rows = new ShowingRow[showings.Length];
            for (int index = 0; index < showings.Length; index++)
            {
                Showing showing = showings[index];
                Film? film = _film_service.FindById(showing.FilmId);
                rows[index] = new ShowingRow
                {
                    Id = showing.Id,
                    FilmId = showing.FilmId,
                    FilmTitle = film == null ? "" : film.Title,
                    ScreenId = showing.ScreenId,
                    StartsAt = showing.StartsAt,
                    Price = showing.Price,
                    SeatsTaken = CountTakenSeats(showing.SeatGrid)
                };
            }
            return rows;
        }

        // POST api/admin/showings   film, screen, start and price. the id is the next one after the highest in use
        [HttpPost("showings")]
        public IActionResult AddShowing(ShowingForm form)
        {
            IActionResult? refused = RefuseIfNotStaff(out Role role);
            if (refused != null)
            {
                return refused;
            }

            int new_id = NextShowingId();
            string error_message;
            if (!_showing_store.AddShowing(new_id, form.FilmId, form.ScreenId, form.StartsAt, form.Price, role, out error_message))
            {
                return BadRequest(new { message = error_message });
            }
            return Ok(new { id = new_id });
        }

        // DELETE api/admin/showings/10   ShowingStore refuses a showing that has booked seats
        [HttpDelete("showings/{showing_id:int}")]
        public IActionResult RemoveShowing(int showing_id)
        {
            IActionResult? refused = RefuseIfNotStaff(out Role role);
            if (refused != null)
            {
                return refused;
            }

            string error_message;
            if (!_showing_store.RemoveShowing(showing_id, role, out error_message))
            {
                return BadRequest(new { message = error_message });
            }
            return Ok(new { id = showing_id });
        }

        // ---------- members and tiers ----------

        // GET api/admin/members   every member with tier and points. MemberService lets only staff and admin see them
        [HttpGet("members")]
        public ActionResult<MemberRow[]> ListMembers()
        {
            IActionResult? refused = RefuseIfNotStaff(out Role role);
            if (refused != null)
            {
                return (ActionResult)refused;
            }

            string error_message;
            Member[] members = _member_service.GetAllMembers(role, out error_message);
            if (error_message != "")
            {
                return BadRequest(new { message = error_message });
            }

            MemberRow[] rows = new MemberRow[members.Length];
            for (int index = 0; index < members.Length; index++)
            {
                Member member = members[index];
                rows[index] = new MemberRow
                {
                    Id = member.Id,
                    Name = member.Name,
                    Email = member.Email,
                    Tier = member.Tier.ToString(),
                    Points = member.Points,
                    LifetimePoints = member.LifetimePoints,
                    JoinedAt = member.JoinedAt
                };
            }
            return rows;
        }

        // GET api/admin/members/search?text=sal   up to 5 members whose name or email holds the text, for the desk's list.
        // only the name, email and tier go out, the card with the points comes from members/find
        [HttpGet("members/search")]
        public IActionResult SearchMembers(string? text)
        {
            IActionResult? refused = RefuseIfNotStaff(out Role role);
            if (refused != null)
            {
                return refused;
            }

            string error_message;
            Member[] found = _member_service.SearchMembers(role, text ?? "", SEARCH_RESULTS, out error_message);
            if (error_message != "")
            {
                return BadRequest(new { message = error_message });
            }

            MemberMatch[] matches = new MemberMatch[found.Length];
            for (int index = 0; index < found.Length; index++)
            {
                matches[index] = new MemberMatch { Name = found[index].Name, Email = found[index].Email, Tier = found[index].Tier.ToString() };
            }
            return Ok(matches);
        }

        // GET api/admin/members/find?email=...   one member by email, for staff at the desk. MemberService checks the role
        [HttpGet("members/find")]
        public IActionResult FindMember(string? email)
        {
            IActionResult? refused = RefuseIfNotStaff(out Role role);
            if (refused != null)
            {
                return refused;
            }

            string error_message;
            Member? member = _member_service.FindMember(role, email ?? "", out error_message);
            if (member == null)
            {
                return NotFound(new { message = error_message });
            }
            return Ok(new MemberRow
            {
                Id = member.Id,
                Name = member.Name,
                Email = member.Email,
                Tier = member.Tier.ToString(),
                Points = member.Points,
                LifetimePoints = member.LifetimePoints,
                JoinedAt = member.JoinedAt
            });
        }

        // GET api/admin/tiers   the three tiers in order and the points rate, all read from TierRuleList
        [HttpGet("tiers")]
        public IActionResult ListTiers()
        {
            IActionResult? refused = RefuseIfNotStaff(out _);
            if (refused != null)
            {
                return refused;
            }

            TierRuleRow[] tier_rows = TierRuleList.Rows();
            TierRow[] rows = new TierRow[tier_rows.Length];
            for (int index = 0; index < tier_rows.Length; index++)
            {
                rows[index] = new TierRow
                {
                    Tier = tier_rows[index].Tier.ToString(),
                    FromPoints = tier_rows[index].FromPoints,
                    DiscountPercent = tier_rows[index].DiscountPercent,
                    PointsMultiplier = tier_rows[index].PointsMultiplier
                };
            }
            return Ok(new { rows, pointsRate = TierRuleList.PointsRateText() });
        }

        // ---------- staff accounts ----------

        // GET api/admin/staff   every staff and admin account. only the email and role go out, never a hash
        [HttpGet("staff")]
        public IActionResult ListStaff()
        {
            IActionResult? refused = RefuseIfNotStaff(out Role role);
            if (refused != null)
            {
                return refused;
            }

            string error_message;
            UserRecord[] accounts = _auth_service.ListStaff(role, out error_message);
            if (error_message != "")
            {
                return BadRequest(new { message = error_message });
            }

            StaffRow[] rows = new StaffRow[accounts.Length];
            for (int index = 0; index < accounts.Length; index++)
            {
                rows[index] = new StaffRow { Email = accounts[index].Email, Role = accounts[index].Role.ToString() };
            }
            return Ok(rows);
        }

        // POST api/admin/staff   email, role and password. AuthService lets only an admin make the account
        [HttpPost("staff")]
        public IActionResult CreateStaff(StaffForm form)
        {
            IActionResult? refused = RefuseIfNotStaff(out Role role);
            if (refused != null)
            {
                return refused;
            }

            string error_message;
            if (!_auth_service.CreateStaff(role, ActingEmail(), form.Email ?? "", RoleFromText(form.Role), form.Password ?? "", out error_message))
            {
                return BadRequest(new { message = error_message });
            }
            return Ok(new { email = (form.Email ?? "").Trim() });
        }

        // POST api/admin/role   email and new role. AuthService lets only an admin change a role, never their own
        [HttpPost("role")]
        public IActionResult ChangeRole(RoleForm form)
        {
            IActionResult? refused = RefuseIfNotStaff(out Role role);
            if (refused != null)
            {
                return refused;
            }

            string error_message;
            if (!_auth_service.ChangeRole(role, ActingEmail(), form.Email ?? "", RoleFromText(form.Role), out error_message))
            {
                return BadRequest(new { message = error_message });
            }
            return Ok(new { email = (form.Email ?? "").Trim() });
        }

        // the signed in email from the cookie, AuthService checks it against the saved account
        private string ActingEmail()
        {
            return User.FindFirstValue(ClaimTypes.Email) ?? "";
        }

        // text from the page to a role. anything unknown becomes Guest, which AuthService refuses with its own message
        private static Role RoleFromText(string? text)
        {
            Role role;
            if (Enum.TryParse(text ?? "", true, out role) && Enum.IsDefined(typeof(Role), role) && !int.TryParse(text, out _))
            {
                return role;
            }
            return Role.Guest;
        }

        // ---------- who is asking ----------

        // 401 for a visitor, 403 for a member, null for staff and admin (role is then theirs).
        // this only keeps members out of the admin pages: what staff and admin may each do is decided by the services
        private IActionResult? RefuseIfNotStaff(out Role role)
        {
            role = Role.Guest;
            if (User.Identity == null || !User.Identity.IsAuthenticated)
            {
                return Unauthorized(new { message = "sign in as staff or admin" });
            }
            if (!Enum.TryParse(User.FindFirstValue(ClaimTypes.Role), out role) || (role != Role.Staff && role != Role.Admin))
            {
                return StatusCode(StatusCodes.Status403Forbidden, new { message = "only staff and admin can use this page" });
            }
            return null;
        }

        // how many seats of a showing are booked, so the page can say why a showing cannot be removed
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

        private int NextShowingId()
        {
            Showing[] showings = _showing_admin_service.ListShowings();
            int next_id = 1;
            for (int index = 0; index < showings.Length; index++)
            {
                if (showings[index].Id >= next_id)
                {
                    next_id = showings[index].Id + 1;
                }
            }
            return next_id;
        }

        // ---------- what goes in and out ----------

        public class FilmForm
        {
            public int Id { get; set; }
            public string? Title { get; set; }
            public string? Genre { get; set; }
            public int Year { get; set; }
            public int DurationMinutes { get; set; }
            public int AgeRating { get; set; }
            public string? Description { get; set; }
            public string? PosterFile { get; set; }
            public string? TrailerUrl { get; set; }

            // the services check every value, so the form is passed on as it came
            public Film ToFilm()
            {
                Film film = new Film(Id, (Title ?? "").Trim(), (Genre ?? "").Trim(), Year, DurationMinutes, AgeRating,
                    (Description ?? "").Trim(), (PosterFile ?? "").Trim());
                film.TrailerUrl = (TrailerUrl ?? "").Trim();
                return film;
            }
        }

        public class ShowingForm
        {
            public int FilmId { get; set; }
            public int ScreenId { get; set; }
            public DateTime StartsAt { get; set; }
            public decimal Price { get; set; }
        }

        public class StaffForm
        {
            public string? Email { get; set; }
            public string? Role { get; set; }
            public string? Password { get; set; }
        }

        public class RoleForm
        {
            public string? Email { get; set; }
            public string? Role { get; set; }
        }

        public class StaffRow
        {
            public string Email { get; set; } = "";
            public string Role { get; set; } = "";
        }

        public class AssistantForm
        {
            public bool IsOn { get; set; }
        }

        public class ActivityRow
        {
            public DateTime When { get; set; }
            public string Action { get; set; } = "";
            public string Details { get; set; } = "";
        }

        public class MemberMatch
        {
            public string Name { get; set; } = "";
            public string Email { get; set; } = "";
            public string Tier { get; set; } = "";
        }

        public class MemberRow
        {
            public int Id { get; set; }
            public string Name { get; set; } = "";
            public string Email { get; set; } = "";
            public string Tier { get; set; } = "";
            public int Points { get; set; }
            public int LifetimePoints { get; set; }
            public DateTime JoinedAt { get; set; }
        }

        public class TierRow
        {
            public string Tier { get; set; } = "";
            public int FromPoints { get; set; }
            public decimal DiscountPercent { get; set; }
            public decimal PointsMultiplier { get; set; }
        }

        public class ShowingRow
        {
            public int Id { get; set; }
            public int FilmId { get; set; }
            public string FilmTitle { get; set; } = "";
            public int ScreenId { get; set; }
            public DateTime StartsAt { get; set; }
            public decimal Price { get; set; }
            public int SeatsTaken { get; set; }
        }
    }
}
