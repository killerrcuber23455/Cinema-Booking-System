// the chat panel's api: one message in, the assistant's answer out (cards 508 and 522) (owner: divyesh)
// who is asking comes from the sign in cookie, never from the chat, so the arms get the same rights as the buttons
// the agent never saves anything: a booking comes back as a proposal and the person books it on the normal details page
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

        public AgentController(IAiClient ai_client, AgentMemoryStore memory_store, AssistantSwitch assistant_switch,
            IConfiguration configuration, FilmService film_service, ShowingService showing_service,
            BookingService booking_service, ShowingTable showing_table, IDatabase database, IUserRepository user_repository)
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

        // card 510: the admin cards and the confirm forms, filled in after the red tests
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

        public class ChatAnswer
        {
            public bool Offline { get; set; }
            public string Text { get; set; } = "";
            public ProposalView? Proposal { get; set; }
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
            Tools tools = new Tools(_film_service, _showing_service, _booking_service, _database, _user_repository);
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
                Replies = ChatStarters.RepliesAfter(result, session.Role)
            });
        }

        [HttpPost("confirm-showing")]
        public IActionResult ConfirmShowing(ConfirmShowingForm form)
        {
            return StatusCode(StatusCodes.Status501NotImplemented);
        }

        [HttpPost("confirm-price")]
        public IActionResult ConfirmPrice(ConfirmPriceForm form)
        {
            return StatusCode(StatusCodes.Status501NotImplemented);
        }

        // the assistant answers only when the admin left it on and a key is set
        private bool IsReady()
        {
            return _assistant_switch.IsOn && AssistantSwitch.HasKey(_configuration["Ai:ApiKey"]);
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
    }
}
