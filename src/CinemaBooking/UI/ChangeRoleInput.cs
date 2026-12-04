// the boxes of the "change a role" part of the Settings page, checked before the role is changed (owner: divyesh)
// the email rule lives in Member and the roles an admin can choose live in StaffInput,
// this class only trims the email, checks the role and gives one message for each wrong box
using System;
using CinemaBooking.Models;

namespace CinemaBooking.UI
{
    public class ChangeRoleInput
    {
        // the place of each box in the list that CheckBoxes gives back, in page order
        public const int BOX_EMAIL = 0;
        public const int BOX_ROLE = 1;
        public const int BOX_COUNT = 2;

        // the same words as the create account page, because the same two roles can be chosen
        private const string ROLE_MESSAGE = "role must be Staff or Admin";

        public string Email { get; }
        public Role NewRole { get; }

        private ChangeRoleInput(string email, Role new_role)
        {
            Email = email;
            NewRole = new_role;
        }

        // one message for each box, in page order, and an empty text for a box that is fine
        public static string[] CheckBoxes(string email, Role? role)
        {
            string clean_email = (email ?? "").Trim();
            string[] messages = new string[BOX_COUNT];
            string rule_message;

            messages[BOX_EMAIL] = "";
            if (!Member.IsValidEmail(clean_email, out rule_message))
            {
                messages[BOX_EMAIL] = rule_message.TrimEnd('\n');
            }

            messages[BOX_ROLE] = "";
            if (role == null || Array.IndexOf(StaffInput.ChoosableRoles, role.Value) < 0)
            {
                messages[BOX_ROLE] = ROLE_MESSAGE;
            }

            return messages;
        }

        // spaces around the email are removed, every wrong box is shown, one line each, in page order
        public static bool TryCreate(string email, Role? role, out ChangeRoleInput? input, out string error_message)
        {
            input = null;
            error_message = JoinMessages(CheckBoxes(email, role));

            if (error_message != "")
            {
                return false;
            }

            input = new ChangeRoleInput((email ?? "").Trim(), role!.Value);
            return true;
        }

        // puts the messages of the wrong boxes together, one line each
        private static string JoinMessages(string[] messages)
        {
            string all_errors = "";

            for (int box_index = 0; box_index < messages.Length; box_index++)
            {
                if (messages[box_index] != "")
                {
                    all_errors += messages[box_index] + "\n";
                }
            }

            return all_errors.TrimEnd('\n');
        }
    }
}
