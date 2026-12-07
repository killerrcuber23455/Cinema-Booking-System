// age rule for card 507: works out an age on a given day and says if a film can be booked (owner: kushal)
using System;

namespace CinemaBooking.Services
{
    public static class AgeRule
    {
        public static int AgeOn(DateTime date_of_birth, DateTime on_day)
        {
            return 0;
        }

        public static bool IsValidDateOfBirth(DateTime? date_of_birth, DateTime today, out string error_message)
        {
            error_message = "";
            return true;
        }

        public static bool CanBook(DateTime? date_of_birth, int age_rating, DateTime today, out string error_message)
        {
            error_message = "";
            return true;
        }
    }
}