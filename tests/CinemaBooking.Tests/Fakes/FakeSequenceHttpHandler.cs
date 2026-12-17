// a fake http handler that gives its answers one after the other, so a test can send 429 first and 200 next (owner: shankar)
// it counts the requests and never uses the internet
using System.Net;

namespace CinemaBooking.Tests.Fakes;

public class FakeSequenceHttpHandler : HttpMessageHandler
{
    private readonly HttpStatusCode[] _status_codes;
    private readonly string[] _bodies;
    private readonly string[] _retry_afters;

    // how many times a request reached this handler
    public int CallCount { get; private set; }

    // answer number n uses status_codes[n], bodies[n] and retry_afters[n] (empty text means no Retry-After header)
    // when there are more requests than answers, the last answer is repeated
    public FakeSequenceHttpHandler(HttpStatusCode[] status_codes, string[] bodies, string[] retry_afters)
    {
        _status_codes = status_codes;
        _bodies = bodies;
        _retry_afters = retry_afters;
    }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancel_token)
    {
        CallCount = CallCount + 1;

        int position = CallCount - 1;

        if (position >= _status_codes.Length)
        {
            position = _status_codes.Length - 1;
        }

        HttpResponseMessage response = new HttpResponseMessage(_status_codes[position]);
        response.Content = new StringContent(_bodies[position]);

        if (_retry_afters[position] != "")
        {
            response.Headers.TryAddWithoutValidation("Retry-After", _retry_afters[position]);
        }

        return Task.FromResult(response);
    }
}
