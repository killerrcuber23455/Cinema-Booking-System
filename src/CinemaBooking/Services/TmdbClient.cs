// asks the TMDB web api for the films in cinemas now, with a bearer token (owner: kushal, card 485)
using System;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace CinemaBooking.Services
{
    public class TmdbClient
    {
        // the handler is a parameter so the tests can give a fake one and never use the network
        public TmdbClient(HttpMessageHandler handler, string token, Func<TimeSpan, CancellationToken, Task>? wait = null)
        {
        }

        // the first max_films films now playing, with their details and trailer
        public Task<TmdbResult> GetNowPlayingAsync(int max_films, CancellationToken cancel)
        {
            throw new NotImplementedException();
        }
    }
}