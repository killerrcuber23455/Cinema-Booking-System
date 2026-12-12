// keeps the TMDB refresh service for the admin button, or nothing when no key is set (card 485) (owner: divyesh)
using CinemaBooking.Services;

namespace CinemaBooking.Web
{
    public class TmdbRefreshHolder
    {
        // null when appsettings.json has no Tmdb:ApiKey, the button then says the key is missing
        public TmdbRefreshService? Service { get; }

        public TmdbRefreshHolder(TmdbRefreshService? service)
        {
            Service = service;
        }
    }
}
