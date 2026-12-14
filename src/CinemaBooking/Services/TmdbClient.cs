// asks the TMDB web api for the films in cinemas now, with a bearer token (owner: kushal, card 485)
using System;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace CinemaBooking.Services
{
    public class TmdbClient
    {
        private const string BASE_ADDRESS = "https://api.themoviedb.org";
        private const int DEFAULT_WAIT_SECONDS = 5;
        private const int MAX_WAIT_SECONDS = 60;
        private const int MAX_WAITS = 3;
        private const int REQUEST_TIMEOUT_SECONDS = 30;

        private readonly HttpClient _http_client;
        private readonly string _token;
        private readonly Func<TimeSpan, CancellationToken, Task> _wait;
        private int _waits_used;

        // the handler is a parameter so the tests can give a fake one and never use the network
        public TmdbClient(HttpMessageHandler handler, string token, Func<TimeSpan, CancellationToken, Task>? wait = null)
        {
            _http_client = new HttpClient(handler, false);
            _http_client.BaseAddress = new Uri(BASE_ADDRESS);
            _http_client.Timeout = TimeSpan.FromSeconds(REQUEST_TIMEOUT_SECONDS);
            _token = (token ?? "").Trim();
            _wait = wait ?? Task.Delay;
        }

        // the first max_films films now playing, with their details and trailer. any answer that is not
        // good gives a failed result with no films, so the caller changes nothing
        public async Task<TmdbResult> GetNowPlayingAsync(int max_films, CancellationToken cancel)
        {
            if (_token == "")
            {
                return Fail("no TMDB key is set, the seeded films stay");
            }

            _waits_used = 0;
            try
            {
                cancel.ThrowIfCancellationRequested();
                string? list_text = await GetTextAsync("/3/movie/now_playing?language=en-US&page=1&region=US", cancel);
                if (list_text == null)
                {
                    return Fail("TMDB did not answer the list of films");
                }

                int[]? ids = ReadIds(list_text, max_films);
                if (ids == null)
                {
                    return Fail("TMDB sent a list of films that could not be read");
                }

                TmdbMovie[] found = new TmdbMovie[ids.Length];
                int count = 0;
                for (int index = 0; index < ids.Length; index++)
                {
                    string? details = await GetTextAsync("/3/movie/" + ids[index] + "?append_to_response=videos,release_dates&language=en-US", cancel);
                    if (details == null)
                    {
                        return Fail("TMDB did not answer the details of film " + ids[index]);
                    }

                    // a film that is not usable is skipped, the others stay
                    if (TmdbMapper.TryMapDetails(details, out TmdbMovie movie))
                    {
                        found[count] = movie;
                        count++;
                    }
                }

                TmdbMovie[] result = new TmdbMovie[count];
                for (int index = 0; index < count; index++)
                {
                    result[index] = found[index];
                }
                return new TmdbResult(true, count + " films read from TMDB", result);
            }
            catch (OperationCanceledException) when (cancel.IsCancellationRequested)
            {
                return Fail("the refresh was cancelled");
            }
            catch (OperationCanceledException)
            {
                return Fail("TMDB took too long to answer");
            }
            catch (HttpRequestException)
            {
                return Fail("TMDB could not be reached");
            }
        }

        // the poster of one film we already have, found by its title and year (card 456)
        // null when TMDB has no film with the same title and year, or does not answer. nothing is changed then
        public async Task<TmdbPosterHit?> FindPosterAsync(string title, int year, CancellationToken cancel)
        {
            if (_token == "" || string.IsNullOrWhiteSpace(title))
            {
                return null;
            }

            try
            {
                string path = "/3/search/movie?language=en-US&page=1&primary_release_year=" + year
                    + "&query=" + Uri.EscapeDataString(title.Trim());
                string? text = await GetTextAsync(path, cancel);
                if (text != null && TmdbMapper.TryReadPosterHit(text, title, year, out TmdbPosterHit hit))
                {
                    return hit;
                }
                return null;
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

        private static TmdbResult Fail(string message)
        {
            return new TmdbResult(false, message, new TmdbMovie[0]);
        }

        // the text of one answer, null when it is not a good answer. a 429 waits the time TMDB asks for
        // and the same request is sent one more time, never in a loop
        private async Task<string?> GetTextAsync(string path, CancellationToken cancel)
        {
            for (int attempt = 0; attempt < 2; attempt++)
            {
                cancel.ThrowIfCancellationRequested();
                using (HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Get, path))
                {
                    request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _token);
                    using (HttpResponseMessage response = await _http_client.SendAsync(request, cancel))
                    {
                        if (response.StatusCode == HttpStatusCode.TooManyRequests)
                        {
                            if (attempt == 1 || _waits_used >= MAX_WAITS)
                            {
                                return null;
                            }

                            _waits_used++;
                            await _wait(WaitTimeFor(response), cancel);
                            continue;
                        }

                        if (!response.IsSuccessStatusCode)
                        {
                            return null;
                        }
                        return await response.Content.ReadAsStringAsync(cancel);
                    }
                }
            }
            return null;
        }

        // the Retry-After time, 5 seconds when TMDB gives none and never more than one minute
        private static TimeSpan WaitTimeFor(HttpResponseMessage response)
        {
            TimeSpan wait = TimeSpan.FromSeconds(DEFAULT_WAIT_SECONDS);
            RetryConditionHeaderValue? retry = response.Headers.RetryAfter;
            if (retry != null && retry.Delta.HasValue)
            {
                wait = retry.Delta.Value;
            }
            else if (retry != null && retry.Date.HasValue)
            {
                wait = retry.Date.Value - DateTimeOffset.UtcNow;
            }

            if (wait > TimeSpan.FromSeconds(MAX_WAIT_SECONDS))
            {
                wait = TimeSpan.FromSeconds(MAX_WAIT_SECONDS);
            }
            if (wait < TimeSpan.Zero)
            {
                wait = TimeSpan.Zero;
            }
            return wait;
        }

        // the ids of the first max_films films of the list, null when the text is not a list
        private static int[]? ReadIds(string text, int max_films)
        {
            try
            {
                using (JsonDocument document = JsonDocument.Parse(text))
                {
                    JsonElement root = document.RootElement;
                    if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty("results", out JsonElement results)
                        || results.ValueKind != JsonValueKind.Array)
                    {
                        return null;
                    }

                    int[] ids = new int[Math.Max(0, Math.Min(max_films, results.GetArrayLength()))];
                    int count = 0;
                    foreach (JsonElement item in results.EnumerateArray())
                    {
                        if (count == ids.Length)
                        {
                            break;
                        }
                        if (item.ValueKind == JsonValueKind.Object && item.TryGetProperty("id", out JsonElement id)
                            && id.ValueKind == JsonValueKind.Number && id.TryGetInt32(out int value) && value > 0)
                        {
                            ids[count] = value;
                            count++;
                        }
                    }

                    int[] found = new int[count];
                    for (int index = 0; index < count; index++)
                    {
                        found[index] = ids[index];
                    }
                    return found;
                }
            }
            catch (JsonException)
            {
                return null;
            }
        }
    }
}