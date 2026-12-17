// one row of the audit log as the admin's assistant page shows it (card 510) (owner: divyesh)
using System;

namespace CinemaBooking.Data
{
    public class AuditEntry
    {
        public DateTime When { get; }
        public string Action { get; }
        public string Details { get; }

        public AuditEntry(DateTime when, string action, string details)
        {
            When = when;
            Action = action;
            Details = details;
        }
    }
}
