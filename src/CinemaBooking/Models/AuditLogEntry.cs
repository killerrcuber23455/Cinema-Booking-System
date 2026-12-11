// one row of the audit log, read for the recent activity arm (owner: kushal, card 514)
using System;

namespace CinemaBooking.Models
{
    public class AuditLogEntry
    {
        public int? UserId { get; }
        public string Action { get; }
        public string Details { get; }
        public DateTime CreatedAt { get; }

        public AuditLogEntry(int? user_id, string action, string details, DateTime created_at)
        {
            UserId = user_id;
            Action = action;
            Details = details;
            CreatedAt = created_at;
        }
    }
}