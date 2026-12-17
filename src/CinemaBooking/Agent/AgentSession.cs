// who is using the agent, so arms get the same rights as the buttons (owner: shankar)
using System;
using CinemaBooking.Models;

namespace CinemaBooking.Agent
{
    public class AgentSession
    {
        public Role Role { get; }

        // null for a guest, who has no account
        public int? MemberId { get; }

        // the users table id for the audit log, null for a guest
        public int? UserId { get; }

        // the date of birth the guest gave on the website, null if none was given. a member's age comes from the account instead.
        // only the controller sets it, never the chat text, so the AI cannot change it
        public DateTime? DateOfBirth { get; }

        public AgentSession(Role role, int? member_id, int? user_id = null, DateTime? date_of_birth = null)
        {
            Role = role;
            MemberId = member_id;
            UserId = user_id;
            DateOfBirth = date_of_birth;
        }
    }
}
