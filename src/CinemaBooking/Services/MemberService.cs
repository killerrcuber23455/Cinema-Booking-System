//rules for registering and listing members with their membership tier (owner: shankar)
using System;
using CinemaBooking.Models;
using CinemaBooking.Data;

namespace CinemaBooking.Services
{
    public class MemberService
    {
        //database used to save and read members
        private IDatabase _database;

        //the words agreed with Divyesh for every "no match"
        private const string MEMBER_NOT_FOUND_MESSAGE = "no member found with this email";
        private const string NOT_STAFF_MEMBERS_MESSAGE = "Only staff or admin can view members";
        private const string ADMIN_ONLY_MEMBERS_MESSAGE = "Only an admin can view all members";
        public const int SEARCH_MIN_LETTERS = 2;

        //uses the database given so everyone shares the same data
        //the clock, given so a test can fix today. the real program uses the computer clock
        private readonly Func<DateTime> _now;

        public MemberService(IDatabase database)
            : this(database, () => DateTime.Now)
        {
        }

        public MemberService(IDatabase database, Func<DateTime> now)
        {
            _database = database;
            _now = now;
        }


        //from input builds a new member
        //if bad input returns false with reasons
        public bool TryBuildNewMember(string name, string email, string phone,
            out Member? new_member, out string errors)
        {
            string all_errors = "";
            string error_message;

            //id isnt created yet and check what user input
            if (!Member.IsValidName(name, out error_message)) all_errors += error_message + "\n";
            if (!Member.IsValidEmail(email, out error_message)) all_errors += error_message + "\n";
            if (!Member.IsValidPhone(phone, out error_message)) all_errors += error_message + "\n";

            if (all_errors != "")
            {
                new_member = null;
                errors = all_errors;
                return false;
            }

            //id 0 for now, database gives real one when it saves
            new_member = new Member(0, name, email, phone, Tier.Standard, 0, 0, DateTime.Now);
            errors = "";
            return true;
        }

        //card 507: the same as the call below, and the date of birth is asked and checked
        public int RegisterMember(string name, string email, string phone, DateTime? date_of_birth, out string error_message)
        {
            Member? new_member;
            string build_errors;
            string date_error;

            //check everything first, so the person sees all the wrong boxes at once
            bool is_member_ok = TryBuildNewMember(name, email, phone, out new_member, out build_errors) && new_member != null;
            bool is_date_ok = AgeRule.IsValidDateOfBirth(date_of_birth, _now(), out date_error);
            if (!is_member_ok || !is_date_ok)
            {
                error_message = build_errors + (is_date_ok ? "" : date_error + "\n");
                return -1;
            }

            //only the day is kept, the time of day means nothing for a birthday
            new_member!.DateOfBirth = date_of_birth!.Value.Date;

            //-1 means that the email is already registered in the database
            int new_id = _database.SaveMember(new_member);
            if (new_id == -1)
            {
                error_message = "a member with this email address is already registered";
                return -1;
            }

            error_message = "";
            return new_id;
        }

        //anyone can register to become a new member so no role check
        //returns the new id or -1 with a reason if refused
        public int RegisterMember(string name, string email, string phone, out string error_message)
        {
            Member? new_member;
            string build_errors;

            //check the input and build a standard member
            if (!TryBuildNewMember(name, email, phone, out new_member, out build_errors) || new_member == null)
            {
                error_message = build_errors;
                return -1;
            }

            //-1 means that the email is already registered in the database
            int new_id = _database.SaveMember(new_member);
            if (new_id == -1)
            {
                error_message = "a member with this email address is already registered";
                return -1;
            }

            error_message = "";
            return new_id;
        }

        //only an admin sees the whole list of members (card 453), staff look one member up with FindMember
        //if refused an empty array with a reason is returned
        public Member[] GetAllMembers(Role role, out string error_message)
        {
            if (role != Role.Staff && role != Role.Admin)
            {
                error_message = NOT_STAFF_MEMBERS_MESSAGE;
                return new Member[0];
            }
            if (role != Role.Admin)
            {
                error_message = ADMIN_ONLY_MEMBERS_MESSAGE;
                return new Member[0];
            }
            error_message = "";
            return _database.GetAllMembers();
        }

        //reads one member again from the database by id, so a window can show the points as they are now
        //null if there is no such member. any signed in user may read their own member, so there is no role check
        //it uses the FindMemberById that login already uses
        public Member? ReloadMember(int member_id)
        {
            return FindMemberById(member_id);
        }

        //card 453: the members whose name or email holds the text, for the list under the desk's find box
        //at most max_results, in name order. fewer than SEARCH_MIN_LETTERS letters gives none and no message
        public Member[] SearchMembers(Role role, string text, int max_results, out string error_message)
        {
            if (role != Role.Staff && role != Role.Admin)
            {
                error_message = NOT_STAFF_MEMBERS_MESSAGE;
                return new Member[0];
            }

            error_message = "";
            string wanted = (text ?? "").Trim().ToLowerInvariant();
            if (wanted.Length < SEARCH_MIN_LETTERS || max_results <= 0)
            {
                return new Member[0];
            }

            Member[] all_members = _database.GetAllMembers();
            Member[] found = new Member[all_members.Length];
            int count = 0;
            for (int index = 0; index < all_members.Length; index++)
            {
                Member member = all_members[index];
                if (member.Name.ToLowerInvariant().Contains(wanted) || member.Email.ToLowerInvariant().Contains(wanted))
                {
                    found[count] = member;
                    count++;
                }
            }

            //insertion sort by name, so the list reads in a steady order
            for (int sorted_end = 1; sorted_end < count; sorted_end++)
            {
                Member current = found[sorted_end];
                int compare_index = sorted_end - 1;
                while (compare_index >= 0 && string.Compare(found[compare_index].Name, current.Name, StringComparison.OrdinalIgnoreCase) > 0)
                {
                    found[compare_index + 1] = found[compare_index];
                    compare_index--;
                }
                found[compare_index + 1] = current;
            }

            int kept = Math.Min(count, max_results);
            Member[] result = new Member[kept];
            for (int index = 0; index < kept; index++)
            {
                result[index] = found[index];
            }
            return result;
        }

        //finding a member by email, only staff or admin can do it
        //returns the member, or null with a reason
        public Member? FindMember(Role role, string email, out string error_message)
        {
            //staff and admin may find one member at the desk, with the same refusal message GetAllMembers gives
            if (role != Role.Staff && role != Role.Admin)
            {
                error_message = NOT_STAFF_MEMBERS_MESSAGE;
                return null;
            }
            Member[] all_members = _database.GetAllMembers();

            //a null email counts as blank, a blank email never matches anything
            string wanted = (email ?? "").Trim().ToLowerInvariant();

            if (wanted == "")
            {
                error_message = MEMBER_NOT_FOUND_MESSAGE;
                return null;
            }

            //the whole email must match, ignoring upper and lower case
            for (int index = 0; index < all_members.Length; index++)
            {
                if (all_members[index].Email.Trim().ToLowerInvariant() == wanted)
                {
                    error_message = "";
                    return all_members[index];
                }
            }

            error_message = MEMBER_NOT_FOUND_MESSAGE;
            return null;
        }

        // used by login to get the member of a customer, no role check because the user is already known
        internal Member? FindMemberById(int member_id)
        {
            Member[] all_members = _database.GetAllMembers();

            for (int index = 0; index < all_members.Length; index++)
            {
                if (all_members[index].Id == member_id)
                {
                    return all_members[index];
                }
            }

            return null;
        }

        // checks name, email and phone of a new member without saving anything
        internal bool IsValidNewMember(string name, string email, string phone, out string error_message)
        {
            return TryBuildNewMember(name, email, phone, out _, out error_message);
        }

        // true if a member already has this email (trimmed, ignoring case)
        internal bool IsEmailUsed(string email)
        {
            string wanted = email.Trim().ToLowerInvariant();

            foreach (Member member in _database.GetAllMembers())
            {
                if (member.Email.Trim().ToLowerInvariant() == wanted)
                {
                    return true;
                }
            }

            return false;
        }

    }
}
