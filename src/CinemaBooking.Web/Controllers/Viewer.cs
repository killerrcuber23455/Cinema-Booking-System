// who is looking at a page, and how old they are, for the age lock of the films, film and seat pages (owner: divyesh)
// a guest's age comes from the date of birth in the address, a member's from the account, never from the address.
// staff and admin book for people at the counter, so they see every film open.
// a member's date of birth is put in the sign in cookie from the account (card 507), so a member with none sees only films for all ages
using System.Globalization;
using System.Security.Claims;
using CinemaBooking.Models;

namespace CinemaBooking.Web.Controllers
{
    public class Viewer
    {
        private const string BIRTH_FORMAT = "yyyy-MM-dd";
        private const string BIRTH_CLAIM = "birth";

        // rating 0 is for all ages, so anyone can book it, even with no date of birth
        private const int ALL_AGES = 0;

        public string Kind { get; private set; } = "guest";
        public int? Age { get; private set; }
        public bool SeesEverything { get; private set; }

        // true when the page should ask for a date of birth
        public bool NeedsBirthDate
        {
            get { return !SeesEverything && Age == null; }
        }

        public static Viewer From(ClaimsPrincipal user, string? birth)
        {
            Viewer viewer = new Viewer();

            if (user.Identity != null && user.Identity.IsAuthenticated)
            {
                string role = user.FindFirstValue(ClaimTypes.Role) ?? "";
                if (role == Role.Staff.ToString() || role == Role.Admin.ToString())
                {
                    viewer.Kind = "staff";
                    viewer.SeesEverything = true;
                }
                else
                {
                    viewer.Kind = "member";
                    viewer.Age = AgeFromText(user.FindFirstValue(BIRTH_CLAIM), DateTime.Today);
                }
                return viewer;
            }

            viewer.Kind = "guest";
            viewer.Age = AgeFromText(birth, DateTime.Today);
            return viewer;
        }

        // no age means only the films for all ages
        public bool CanBook(int age_rating)
        {
            if (SeesEverything || age_rating == ALL_AGES)
            {
                return true;
            }
            return Age != null && Age.Value >= age_rating;
        }

        // full years between the birth date and today: the birthday itself counts, the day before does not
        public static int AgeOn(DateTime birth, DateTime today)
        {
            int age = today.Year - birth.Year;
            if (today.Month < birth.Month || (today.Month == birth.Month && today.Day < birth.Day))
            {
                age = age - 1;
            }
            return age;
        }

        // the same words as the age rule of card 507
        public static string LockMessageFor(int age_rating)
        {
            return "This film is rated " + age_rating + ", you must be " + age_rating + " or older to book it";
        }

        // the age from the date in the address, or null if it is missing, not a date, or after today
        private static int? AgeFromText(string? birth, DateTime today)
        {
            DateTime birth_date;
            if (string.IsNullOrWhiteSpace(birth)
                || !DateTime.TryParseExact(birth, BIRTH_FORMAT, CultureInfo.InvariantCulture, DateTimeStyles.None, out birth_date)
                || birth_date > today)
            {
                return null;
            }
            return AgeOn(birth_date, today);
        }
    }
}
