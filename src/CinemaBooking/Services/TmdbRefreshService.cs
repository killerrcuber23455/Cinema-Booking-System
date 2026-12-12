// adds the films TMDB sends to SQL first and then to the films in memory, and never changes the others (owner: kushal, card 485)
using CinemaBooking.Data;
using CinemaBooking.Models;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace CinemaBooking.Services
{
    public class TmdbRefreshResult
    {
        public bool Ok { get; }
        public string Message { get; }
        public int Added { get; }

        public TmdbRefreshResult(bool ok, string message, int added)
        {
            Ok = ok;
            Message = message;
            Added = added;
        }
    }

    public class TmdbRefreshService
    {
        public const int MAX_FILMS = 20;

        // the reading from TMDB and the poster download are given as functions, so the tests use fakes
        public TmdbRefreshService(Func<int, CancellationToken, Task<TmdbResult>> read_films,
            Func<string, CancellationToken, Task<byte[]?>> download_poster, IDatabase database, FilmService film_service, string posters_folder)
        {
        }

        // only staff and admin may refresh. any failure leaves every film as it was
        public Task<TmdbRefreshResult> RefreshAsync(Role role, CancellationToken cancel)
        {
            throw new NotImplementedException();
        }
    }
}