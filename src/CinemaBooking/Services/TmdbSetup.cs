// builds the real TMDB refresh service from the api key in appsettings.json, or nothing when no key is set (owner: kushal, card 485)
using System;
using System.IO;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using CinemaBooking.Data;
using CinemaBooking.Models;

namespace CinemaBooking.Services
{
    public static class TmdbSetup
    {
        private const int PICTURE_TIMEOUT_SECONDS = 30;

        // the refresh service for the desktop app, the key comes from its appsettings.json
        // null when there is no key or no config file
        public static TmdbRefreshService? Create(AppConfig config, IDatabase database, FilmService film_service, string posters_folder, HttpMessageHandler? handler = null)
        {
            string key;
            try
            {
                key = config.GetTmdbKey();
            }
            catch (FileNotFoundException)
            {
                return null;
            }

            return Create(key, database, film_service, posters_folder, handler);
        }

        // the same, from the key itself, for the website that reads its own settings (card 485)
        // null when the key is empty. the handler is a parameter so the tests can give a fake one and never use the network
        public static TmdbRefreshService? Create(string api_key, IDatabase database, FilmService film_service, string posters_folder, HttpMessageHandler? handler = null)
        {
            string key = (api_key ?? "").Trim();
            if (key == "")
            {
                return null;
            }

            HttpMessageHandler used_handler = handler ?? new HttpClientHandler();
            TmdbClient client = new TmdbClient(used_handler, key);

            // the picture client has no token, the posters come from another host and need none
            HttpClient picture_client = new HttpClient(used_handler, false);
            picture_client.Timeout = TimeSpan.FromSeconds(PICTURE_TIMEOUT_SECONDS);

            return new TmdbRefreshService(
                (max_films, cancel) => client.GetNowPlayingAsync(max_films, cancel),
                (url, cancel) => DownloadPictureAsync(picture_client, url, cancel),
                database, film_service, posters_folder,
                (title, year, cancel) => client.FindPosterAsync(title, year, cancel));
        }

        // the bytes of one picture, or null when the download fails or takes too long
        private static async Task<byte[]?> DownloadPictureAsync(HttpClient http_client, string url, CancellationToken cancel)
        {
            try
            {
                using (HttpResponseMessage response = await http_client.GetAsync(url, cancel))
                {
                    if (!response.IsSuccessStatusCode)
                    {
                        return null;
                    }

                    return await response.Content.ReadAsByteArrayAsync(cancel);
                }
            }
            catch (HttpRequestException)
            {
                return null;
            }
            catch (OperationCanceledException) when (!cancel.IsCancellationRequested)
            {
                return null;
            }
        }
    }
}