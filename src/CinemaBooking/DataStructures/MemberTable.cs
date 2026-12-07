// the members hash table, keyed by email (owner: kushal)
using CinemaBooking.Models;

namespace CinemaBooking.DataStructures
{
    public class MemberTable
    {
        private readonly HashTable<string, Member> _members = new HashTable<string, Member>();

        // one lock for the whole table. the members are used from the screen thread and from background tasks,
        // and our HashTable is not thread-safe: two threads writing at once can lose a member, give a wrong
        // count or break while the table grows. every public method takes this lock. HashTable itself stays
        // unlocked so code that uses it on one thread pays nothing. the table never calls the database, so the
        // lock is never held while waiting for it.
        private readonly object _lock = new object();

        public int Count
        {
            get
            {
                lock (_lock)
                {
                    return _members.Count;
                }
            }
        }

        // emails are trimmed and made lowercase, so A@x.com and a@x.com are the same member
        private static string MakeKey(string email)
        {
            return email.Trim().ToLowerInvariant();
        }

        // false if the email is null or already used
        public bool AddMember(Member member)
        {
            if (member == null || member.Email == null)
            {
                return false;
            }

            lock (_lock)
            {
                return _members.Add(MakeKey(member.Email), member);
            }
        }

        // returns the member, or null if the email is not found
        public Member? FindByEmail(string email)
        {
            if (email == null)
            {
                return null;
            }

            lock (_lock)
            {
                return _members.Find(MakeKey(email));
            }
        }

        // gives a copy of the members, so the caller can read it while other threads keep adding
        public Member[] ListAll()
        {
            lock (_lock)
            {
                return _members.ListAll();
            }
        }
    }
}