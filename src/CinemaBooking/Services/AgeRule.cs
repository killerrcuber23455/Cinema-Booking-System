// age rule for card 507: works out an age on a given day and says if a film can be booked (owner: kushal)
using System;

namespace CinemaBooking.Services
{
    public static class AgeRule
    {
        private const int MAX_AGE_YEARS = 120;

        // whole years lived on that day. the birthday counts from its own day, the day before is still the old age
        // a leap day birthday counts on the 28th of February in other years. the time of day is ignored
        public static int AgeOn(DateTime date_of_birth, DateTime on_day)
        {
            DateTime born = date_of_birth.Date;
            DateTime day = on_day.Date;
            int age = day.Year - born.Year;
            if (day < born.AddYears(age))
            {
                age--;
            }
            return age;
        }

        // required, not in the future, not more than 120 years back
        public static bool IsValidDateOfBirth(DateTime? date_of_birth, DateTime today, out string error_message)
        {
            if (!date_of_birth.HasValue)
            {
                error_message = "date of birth is required";
                return false;
            }
            DateTime born = date_of_birth.Value.Date;
            if (born > today.Date)
            {
                error_message = "date of birth cannot be in the future";
                return false;
            }
            if (born < today.Date.AddYears(-MAX_AGE_YEARS))
            {
                error_message = "date of birth cannot be more than " + MAX_AGE_YEARS + " years back";
                return false;
            }
            error_message = "";
            return true;
        }
        // one rule for members and guests. rating 0 is for all ages, so nothing is asked
        // a rating above 0 needs a good date of birth and an age that is at least the rating
        public static bool CanBook(DateTime? date_of_birth, int age_rating, DateTime today, out string error_message)
        {
            if (age_rating <= 0)
            {
                error_message = "";
                return true;
            }
            if (!date_of_birth.HasValue)
            {
                error_message = "this film is rated " + age_rating + ", a date of birth is needed to book it";
                return false;
            }
            if (!IsValidDateOfBirth(date_of_birth, today, out error_message))
            {
                return false;
            }
            if (AgeOn(date_of_birth.Value, today) < age_rating)
            {
                error_message = "this film is rated " + age_rating + ", you must be " + age_rating + " or older to book it";
                return false;
            }
            error_message = "";
            return true;
        }
    }
}