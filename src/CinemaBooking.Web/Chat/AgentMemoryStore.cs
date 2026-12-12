// keeps the chat memory of each visit on the server (card 508) (owner: divyesh)
// the browser only holds a random chat id in a cookie javascript cannot read, the messages stay here
// the memory is cleared when someone signs in or out, so the next person never sees the last conversation
using CinemaBooking.DataStructures;
using Microsoft.AspNetCore.Http;

namespace CinemaBooking.Web.Chat
{
    public class AgentMemoryStore
    {
        public const string COOKIE_NAME = "ile_chat";

        // a busy day never fills the server: past this many visits the oldest memories are dropped
        public const int MAX_VISITS = 500;

        private readonly object _lock = new object();
        private HashTable<string, MemoryQueue> _visits = new HashTable<string, MemoryQueue>();

        public int VisitCount
        {
            get
            {
                lock (_lock)
                {
                    return _visits.Count;
                }
            }
        }

        // the memory of this visit, made new when there is none yet
        public MemoryQueue MemoryFor(HttpContext context)
        {
            string? chat_id = context.Request.Cookies[COOKIE_NAME];

            lock (_lock)
            {
                if (!string.IsNullOrEmpty(chat_id))
                {
                    MemoryQueue? kept = _visits.Find(chat_id);
                    if (kept != null)
                    {
                        return kept;
                    }
                }

                if (_visits.Count >= MAX_VISITS)
                {
                    _visits = new HashTable<string, MemoryQueue>();
                }

                chat_id = Guid.NewGuid().ToString("N");
                MemoryQueue memory = new MemoryQueue();
                _visits.Add(chat_id, memory);
                context.Response.Cookies.Append(COOKIE_NAME, chat_id, new CookieOptions
                {
                    HttpOnly = true,
                    SameSite = SameSiteMode.Strict,
                    Secure = context.Request.IsHttps,
                    IsEssential = true
                });
                return memory;
            }
        }

        // forgets the memory of this visit, used on sign in and sign out
        public void Forget(HttpContext context)
        {
            string? chat_id = context.Request.Cookies[COOKIE_NAME];
            if (!string.IsNullOrEmpty(chat_id))
            {
                lock (_lock)
                {
                    _visits.Remove(chat_id);
                }
            }
            context.Response.Cookies.Delete(COOKIE_NAME);
        }
    }
}
