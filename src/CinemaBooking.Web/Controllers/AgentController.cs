// the chat panel's api: one message in, the assistant's answer out (cards 508 and 522) (owner: divyesh)
// who is asking comes from the sign in cookie, never from the chat, so the arms get the same rights as the buttons
// the agent never saves anything: a booking comes back as a proposal and the person books it on the normal details page
// in admin mode a new showing or a new price comes back as a card, and only the admin's Confirm saves it (card 510)
using System.Globalization;
using System.Security.Claims;
using CinemaBooking.Agent;
using CinemaBooking.Data;
using CinemaBooking.DataStructures;
using CinemaBooking.Models;
using CinemaBooking.Services;
using CinemaBooking.Web.Chat;
using Microsoft.AspNetCore.Mvc;

namespace CinemaBooking.Web.Controllers
{
    [ApiController]
    [Route("api/agent")]
    public class AgentController : ControllerBase
    {
        public const int MAX_MESSAGE_LENGTH = 500;
        public const string OFFLINE_TEXT = "The assistant is resting right now. Everything else on the site works as normal.";
        public const string EMPTY_MESSAGE = "type a question first";
        public const string LONG_MESSAGE = "please keep your question under 500 characters";

        private const string MEMBER_ID_CLAIM = "member_id";
        private const string BIRTH_CLAIM = "birth";
        private const string BIRTH_FORMAT = "yyyy-MM-dd";

        private readonly IAiClient _ai_client;
        private readonly AgentMemoryStore _memory_store;
        private readonly AssistantSwitch _assistant_switch;
        private readonly IConfiguration _configuration;
        private readonly FilmService _film_service;
        private readonly ShowingService _showing_service;
        private readonly BookingService _booking_service;
        private readonly ShowingTable _showing_table;
        private readonly IDatabase _database;
        private readonly IUserRepository _user_repository;
        private readonly ShowingAdminService _showing_admin_service;
        private readonly ShowingStore _showing_store;

        public const string ADMIN_ONLY_TEXT = "only the admin can confirm this";
        public const string SIGN_IN_TEXT = "sign in as the admin first";
        private const string ACTION_CONFIRMED = "agent_confirmed";
        private const string START_FORMAT = "ddd d MMM HH:mm";

        public AgentController(IAiClient ai_client, AgentMemoryStore memory_store, AssistantSwitch assistant_switch,
            IConfiguration configuration, FilmService film_service, ShowingService showing_service,
            BookingService booking_service, ShowingTable showing_table, IDatabase database, IUserRepository user_repository,
            ShowingAdminService showing_admin_service, ShowingStore showing_store)
        {
            _ai_client = ai_client;
            _memory_store = memory_store;
            _assistant_switch = assistant_switch;
            _configuration = configuration;
            _film_service = film_service;
            _showing_service = showing_service;
            _booking_service = booking_service;
            _showing_table = showing_table;
            _database = database;
            _user_repository = user_repository;
            _showing_admin_service = showing_admin_service;
            _showing_store = showing_store;
        }

        public class ChatForm
        {
            public string? Message { get; set; }
            public string? Page { get; set; }
            public string? Birth { get; set; }
            public int? FilmId { get; set; }
        }

        public class ProposalView
        {
            public int ShowingId { get; set; }
            public int FilmId { get; set; }
            public string FilmTitle { get; set; } = "";
            public DateTime StartsAt { get; set; }
            public int ScreenId { get; set; }
            public decimal Price { get; set; }
            public string[] Seats { get; set; } = new string[0];
            public decimal Total { get; set; }
            public decimal Discount { get; set; }
            public int PointsEarned { get; set; }
        }

        // a new showing the admin can confirm in the chat (card 510)
        public class ShowingProposalView
        {
            public int FilmId { get; set; }
            public string FilmTitle { get; set; } = "";
            public int ScreenId { get; set; }
            public DateTime StartsAt { get; set; }
            public decimal Price { get; set; }
        }

        // a new price for one showing the admin can confirm in the chat (card 510)
        public class PriceProposalView
        {
            public int ShowingId { get; set; }
            public string FilmTitle { get; set; } = "";
            public int ScreenId { get; set; }
            public DateTime StartsAt { get; set; }
            public decimal OldPrice { get; set; }
            public decimal NewPrice { get; set; }
        }

        public class ConfirmShowingForm
        {
            public int FilmId { get; set; }
            public int ScreenId { get; set; }
            public DateTime StartsAt { get; set; }
            public decimal Price { get; set; }
        }

        public class ConfirmPriceForm
        {
            public int ShowingId { get; set; }
            public decimal Price { get; set; }
        }

        // the page the agent opened, the chat panel moves there (card 523)
        public class PageView
        {
            public string Url { get; set; } = "";
            public string Label { get; set; } = "";
        }

        public class ChatAnswer
        {
            public bool Offline { get; set; }
            public string Text { get; set; } = "";
            public ProposalView? Proposal { get; set; }
            public ShowingProposalView? ShowingProposal { get; set; }
            public PriceProposalView? PriceProposal { get; set; }
            public PageView? Page { get; set; }
            public string[] Replies { get; set; } = new string[0];
        }

        // GET api/agent/starters?page=film   whether the assistant is on, which mode, and three starter questions
        [HttpGet("starters")]
        public IActionResult Starters(string? page)
        {
            Role role = RoleOf(User);
            return Ok(new
            {
                enabled = IsReady(),
                mode = role == Role.Admin ? "admin" : role == Role.Staff ? "staff" : role == Role.Customer ? "member" : "guest",
                starters = ChatStarters.For(page, role)
            });
        }

        // POST api/agent/chat   { message, page, birth }
        [HttpPost("chat")]
        public async Task<IActionResult> Chat(ChatForm form)
        {
            if (!IsReady())
            {
                return Ok(new ChatAnswer { Offline = true, Text = OFFLINE_TEXT });
            }

            string message = (form.Message ?? "").Trim();
            if (message == "")
            {
                return BadRequest(new { message = EMPTY_MESSAGE });
            }
            if (message.Length > MAX_MESSAGE_LENGTH)
            {
                return BadRequest(new { message = LONG_MESSAGE });
            }

            AgentSession session = SessionFor(form.Birth);
            Tools tools = new Tools(_film_service, _showing_service, _booking_service, _database, _user_repository, _showing_admin_service);
            AgentLoop loop = new AgentLoop(_ai_client, tools, _memory_store.MemoryFor(HttpContext), _user_repository);

            // on a film page the agent is told which film, so "any film like this one" works (card 515)
            if (form.FilmId.HasValue && form.FilmId.Value > 0 && (form.Page ?? "") == "film")
            {
                message = "(on the page of film_id " + form.FilmId.Value + ") " + message;
            }

            AgentResult result = await loop.RunAsync(message, session, HttpContext.RequestAborted);

            return Ok(new ChatAnswer
            {
                Text = result.Text,
                Proposal = ViewOf(result.Proposal),
                ShowingProposal = ViewOf(result.ShowingProposal),
                PriceProposal = ViewOf(result.PriceProposal),
                Page = result.Page == null ? null : new PageView { Url = result.Page.Url, Label = result.Page.Label },
                Replies = ChatStarters.RepliesAfter(result, session.Role)
            });
        }

        // POST api/agent/confirm-showing   the admin pressed Confirm on a new showing card (card 510)
        // ShowingStore checks the film and the screen clash again, so an old card cannot add a clashing showing
        [HttpPost("confirm-showing")]
        public IActionResult ConfirmShowing(ConfirmShowingForm form)
        {
            IActionResult? refused = RefuseIfNotAdmin();
            if (refused != null)
            {
                return refused;
            }

            int new_id = NextShowingId();
            string error_message;
            if (!_showing_store.AddShowing(new_id, form.FilmId, form.ScreenId, form.StartsAt, form.Price, Role.Admin, out error_message))
            {
                return BadRequest(new { message = error_message });
            }

            string title = _film_service.FindById(form.FilmId)?.Title ?? "the film";
            AuditConfirmed("showing " + new_id + " added");
            return Ok(new
            {
                id = new_id,
                message = "Added: " + title + " on screen " + form.ScreenId + ", " + form.StartsAt.ToString(START_FORMAT, CultureInfo.InvariantCulture)
                    + ", Rs " + form.Price.ToString("0.00", CultureInfo.InvariantCulture)
            });
        }

        // POST api/agent/confirm-price   the admin pressed Confirm on a new price card (card 510)
        [HttpPost("confirm-price")]
        public IActionResult ConfirmPrice(ConfirmPriceForm form)
        {
            IActionResult? refused = RefuseIfNotAdmin();
            if (refused != null)
            {
                return refused;
            }

            string error_message;
            if (!_showing_store.ChangePrice(form.ShowingId, form.Price, Role.Admin, out error_message))
            {
                return BadRequest(new { message = error_message });
            }

            AuditConfirmed("showing " + form.ShowingId + " price " + form.Price.ToString("0.00", CultureInfo.InvariantCulture));
            return Ok(new
            {
                id = form.ShowingId,
                message = "Price changed: showing " + form.ShowingId + " is now Rs " + form.Price.ToString("0.00", CultureInfo.InvariantCulture)
            });
        }

        // the assistant answers only when the admin left it on and a key is set
        private bool IsReady()
        {
            return _assistant_switch.IsOn && AssistantSwitch.HasKey(_configuration["Ai:ApiKey"]);
        }

        // the confirm buttons are for the admin only, the role comes from the cookie like everywhere else
        private IActionResult? RefuseIfNotAdmin()
        {
            if (User.Identity == null || !User.Identity.IsAuthenticated)
            {
                return Unauthorized(new { message = SIGN_IN_TEXT });
            }
            if (RoleOf(User) != Role.Admin)
            {
                return StatusCode(StatusCodes.Status403Forbidden, new { message = ADMIN_ONLY_TEXT });
            }
            return null;
        }

        // the next id after the highest one in use, the same rule as the admin page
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

        private void AuditConfirmed(string details)
        {
            UserRecord? account = _user_repository.FindByEmail(User.FindFirstValue(ClaimTypes.Email) ?? "");
            _user_repository.WriteAudit(account?.Id, ACTION_CONFIRMED, details);
        }

        // role, member id and user id from the cookie. a guest's date of birth is the one the page kept, a member's comes from the account
        private AgentSession SessionFor(string? guest_birth)
        {
            Role role = RoleOf(User);
            int? member_id = null;
            int? user_id = null;
            DateTime? birth = null;

            if (role != Role.Guest)
            {
                string? member_text = User.FindFirstValue(MEMBER_ID_CLAIM);
                if (int.TryParse(member_text, out int parsed_member))
                {
                    member_id = parsed_member;
                }
                UserRecord? account = _user_repository.FindByEmail(User.FindFirstValue(ClaimTypes.Email) ?? "");
                user_id = account?.Id;
                birth = ParseBirth(User.FindFirstValue(BIRTH_CLAIM));
            }
            else
            {
                birth = ParseBirth(guest_birth);
            }

            return new AgentSession(role, member_id, user_id, birth);
        }

        private static Role RoleOf(ClaimsPrincipal user)
        {
            if (user.Identity == null || !user.Identity.IsAuthenticated)
            {
                return Role.Guest;
            }
            Role role;
            return Enum.TryParse(user.FindFirstValue(ClaimTypes.Role), out role) ? role : Role.Guest;
        }

        private static DateTime? ParseBirth(string? text)
        {
            DateTime parsed;
            if (DateTime.TryParseExact((text ?? "").Trim(), BIRTH_FORMAT, CultureInfo.InvariantCulture, DateTimeStyles.None, out parsed))
            {
                return parsed;
            }
            return null;
        }

        // the proposal with what the details page needs to open with those seats
        private ProposalView? ViewOf(BookingProposal? proposal)
        {
            if (proposal == null)
            {
                return null;
            }

            Showing? showing = _showing_table.FindShowing(proposal.ShowingId);
            return new ProposalView
            {
                ShowingId = proposal.ShowingId,
                FilmId = showing == null ? 0 : showing.FilmId,
                FilmTitle = proposal.FilmTitle,
                StartsAt = proposal.StartTime,
                ScreenId = showing == null ? 0 : showing.ScreenId,
                Price = showing == null ? 0 : showing.Price,
                Seats = proposal.SeatCodes,
                Total = proposal.TotalPrice,
                Discount = proposal.DiscountAmount,
                PointsEarned = proposal.PointsEarned
            };
        }

        private ShowingProposalView? ViewOf(ShowingProposal? proposal)
        {
            if (proposal == null)
            {
                return null;
            }

            return new ShowingProposalView
            {
                FilmId = proposal.FilmId,
                FilmTitle = _film_service.FindById(proposal.FilmId)?.Title ?? "",
                ScreenId = proposal.ScreenId,
                StartsAt = proposal.StartsAt,
                Price = proposal.Price
            };
        }

        private PriceProposalView? ViewOf(PriceProposal? proposal)
        {
            if (proposal == null)
            {
                return null;
            }

            Showing? showing = _showing_table.FindShowing(proposal.ShowingId);
            return new PriceProposalView
            {
                ShowingId = proposal.ShowingId,
                FilmTitle = showing == null ? "" : _film_service.FindById(showing.FilmId)?.Title ?? "",
                ScreenId = showing == null ? 0 : showing.ScreenId,
                StartsAt = showing == null ? DateTime.MinValue : showing.StartsAt,
                OldPrice = proposal.OldPrice,
                NewPrice = proposal.NewPrice
            };
        }
    }
}
