// who is using the agent, so arms get the same rights as the buttons (owner: shankar)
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

        public AgentSession(Role role, int? member_id, int? user_id = null)
        {
            Role = role;
            MemberId = member_id;
            UserId = user_id;
        }
    }
}
