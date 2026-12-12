// sign up, sign in, sign out and "who is signed in" for the website (owner: divyesh)
// changing the password from the settings page (card 452)
// the rules stay where they are: SignUpInput and LoginInput check the boxes, AuthService checks the account.
// this controller only passes the boxes on and keeps a sign in cookie with the email, name, role, member id and date of birth, never the password
using System.Globalization;
using System.Security.Claims;
using CinemaBooking.Models;
using CinemaBooking.Services;
using CinemaBooking.UI;
using CinemaBooking.Web.Chat;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;

namespace CinemaBooking.Web.Controllers
{
    [ApiController]
    [Route("api/account")]
    public class AccountController : ControllerBase
    {
        private const string MEMBER_ID_CLAIM = "member_id";
        private const string BIRTH_CLAIM = "birth";
        private const string BIRTH_FORMAT = "yyyy-MM-dd";

        private readonly AuthService _auth_service;
        private readonly MemberService _member_service;
        private readonly AgentMemoryStore _memory_store;

        public AccountController(AuthService auth_service, MemberService member_service, AgentMemoryStore memory_store)
        {
            _auth_service = auth_service;
            _member_service = member_service;
            _memory_store = memory_store;
        }

        // what the sign up page sends. the date of birth is saved with the member (card 507), as yyyy-MM-dd
        public class SignUpForm
        {
            public string? Name { get; set; }
            public string? Email { get; set; }
            public string? Phone { get; set; }
            public string? Password { get; set; }
            public string? ConfirmPassword { get; set; }
            public string? DateOfBirth { get; set; }
        }

        // what the settings page sends to change the password
        public class PasswordForm
        {
            public string? CurrentPassword { get; set; }
            public string? NewPassword { get; set; }
        }

        public class SignInForm
        {
            public string? Email { get; set; }
            public string? Password { get; set; }
        }

        // POST api/account/signup
        // 400 with a message for each box, 400 with one message from AuthService, or 200 and the member is signed in
        [HttpPost("signup")]
        public async Task<IActionResult> SignUpUser(SignUpForm form)
        {
            string[] box_messages = SignUpInput.CheckBoxes(form.Name ?? "", form.Email ?? "", form.Phone ?? "",
                form.Password ?? "", form.ConfirmPassword ?? "");

            if (HasAnyMessage(box_messages))
            {
                return BadRequest(new
                {
                    boxes = new
                    {
                        name = box_messages[SignUpInput.BOX_NAME],
                        email = box_messages[SignUpInput.BOX_EMAIL],
                        phone = box_messages[SignUpInput.BOX_PHONE],
                        password = box_messages[SignUpInput.BOX_PASSWORD],
                        confirmPassword = box_messages[SignUpInput.BOX_CONFIRM_PASSWORD]
                    }
                });
            }

            string error_message;
            string name = (form.Name ?? "").Trim();
            string email = (form.Email ?? "").Trim();
            string phone = (form.Phone ?? "").Trim();
            bool is_signed_up;

            // with a date of birth the member rules of card 507 check it and save it with the member.
            // without one the account is made as before, and that member can only book films for all ages
            if (string.IsNullOrWhiteSpace(form.DateOfBirth))
            {
                is_signed_up = _auth_service.SignUp(name, email, phone, form.Password ?? "", out error_message);
            }
            else
            {
                DateTime date_of_birth;
                if (!DateTime.TryParseExact(form.DateOfBirth.Trim(), BIRTH_FORMAT, CultureInfo.InvariantCulture,
                    DateTimeStyles.None, out date_of_birth))
                {
                    return BadRequest(new { message = "date of birth must be a date" });
                }
                is_signed_up = _auth_service.SignUp(name, email, phone, form.Password ?? "", date_of_birth, out error_message);
            }

            if (!is_signed_up)
            {
                return BadRequest(new { message = error_message });
            }

            // the account now exists, so we sign in with it the normal way
            return await SignInAndAnswer((form.Email ?? "").Trim(), form.Password ?? "");
        }

        // POST api/account/signin
        // 400 with a message for each box, 401 when the email or password is wrong, or 200 and the user is signed in
        [HttpPost("signin")]
        public async Task<IActionResult> SignInUser(SignInForm form)
        {
            string[] box_messages = LoginInput.CheckBoxes(form.Email ?? "", form.Password ?? "");

            if (HasAnyMessage(box_messages))
            {
                return BadRequest(new
                {
                    boxes = new
                    {
                        email = box_messages[LoginInput.BOX_EMAIL],
                        password = box_messages[LoginInput.BOX_PASSWORD]
                    }
                });
            }

            return await SignInAndAnswer((form.Email ?? "").Trim(), form.Password ?? "");
        }

        // POST api/account/signout
        [HttpPost("signout")]
        public async Task<IActionResult> SignOutUser()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            // the chat of this visit is forgotten, so the next person on this browser starts clean (card 508)
            _memory_store.Forget(HttpContext);
            return Ok(new { signedIn = false });
        }

        // POST api/account/password   { currentPassword, newPassword }
        // AuthService checks the current password, the lock and the new password rules. 401 when nobody is signed in
        [HttpPost("password")]
        public IActionResult ChangePassword(PasswordForm form)
        {
            if (User.Identity == null || !User.Identity.IsAuthenticated)
            {
                return Unauthorized(new { message = "sign in to change your password" });
            }

            Role role;
            if (!Enum.TryParse(User.FindFirstValue(ClaimTypes.Role), out role))
            {
                role = Role.Guest;
            }
            string email = User.FindFirstValue(ClaimTypes.Email) ?? "";

            string error_message;
            if (!_auth_service.ChangePassword(role, email, form.CurrentPassword ?? "", form.NewPassword ?? "", out error_message))
            {
                return BadRequest(new { message = error_message });
            }
            return Ok(new { changed = true });
        }

        // GET api/account/me
        // always 200: signedIn false for a visitor, or the name, email, role, current points and tier of the signed in user
        // the tier is sent so the account page shows it without working it out (card 452)
        [HttpGet("me")]
        public IActionResult Me()
        {
            if (User.Identity == null || !User.Identity.IsAuthenticated)
            {
                return Ok(new { signedIn = false });
            }

            string name = User.FindFirstValue(ClaimTypes.Name) ?? "";
            string role = User.FindFirstValue(ClaimTypes.Role) ?? Role.Guest.ToString();
            string email = User.FindFirstValue(ClaimTypes.Email) ?? "";
            int points = 0;
            // staff and admin have no member row, so no tier
            string tier = "";

            // points change after every booking, so they are read again instead of being kept in the cookie
            int member_id;
            if (int.TryParse(User.FindFirstValue(MEMBER_ID_CLAIM), out member_id))
            {
                Member? member = _member_service.ReloadMember(member_id);
                if (member != null)
                {
                    points = member.Points;
                    name = member.Name;
                    tier = member.Tier.ToString();
                }
            }

            return Ok(new { signedIn = true, name, email, role, points, tier });
        }

        // checks the account with AuthService and, when it is right, writes the sign in cookie
        private async Task<IActionResult> SignInAndAnswer(string email, string password)
        {
            Role role;
            Member? member;
            string error_message;

            if (!_auth_service.Login(email, password, out role, out member, out error_message))
            {
                return Unauthorized(new { message = error_message });
            }

            // staff and admin have no member row, so their name is the part of the email before the @
            string name = member != null ? member.Name : email.Split('@')[0];

            List<Claim> claims = new List<Claim>
            {
                new Claim(ClaimTypes.Email, email),
                new Claim(ClaimTypes.Name, name),
                new Claim(ClaimTypes.Role, role.ToString())
            };

            if (member != null)
            {
                claims.Add(new Claim(MEMBER_ID_CLAIM, member.Id.ToString()));

                // the pages read a member's age from here, never from the address (card 507)
                if (member.DateOfBirth.HasValue)
                {
                    claims.Add(new Claim(BIRTH_CLAIM, member.DateOfBirth.Value.ToString(BIRTH_FORMAT, CultureInfo.InvariantCulture)));
                }
            }

            // a new person signing in never sees the chat of whoever used this browser before (card 508)
            _memory_store.Forget(HttpContext);

            ClaimsIdentity identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity));

            return Ok(new { signedIn = true, name, role = role.ToString(), points = member != null ? member.Points : 0 });
        }

        private static bool HasAnyMessage(string[] messages)
        {
            foreach (string message in messages)
            {
                if (message != "")
                {
                    return true;
                }
            }
            return false;
        }
    }
}
