// a fake http handler that holds the request until the test lets it go, so a test can have one call running (owner: shankar)
// it counts the requests and how many were inside at the same time, and never uses the internet
using System.Net;

namespace CinemaBooking.Tests.Fakes;

public class FakeBlockingHttpHandler : HttpMessageHandler
{
    private readonly TaskCompletionSource<bool> _started = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource<bool> _release = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly object _lock = new object();
    private readonly string _body;
    private int _call_count;
    private int _running;
    private int _highest_at_once;

    public FakeBlockingHttpHandler(string body)
    {
        _body = body;
    }

    // how many times a request reached this handler
    public int CallCount
    {
        get { lock (_lock) { return _call_count; } }
    }

    // the most requests that were inside the handler at the same moment
    public int HighestAtOnce
    {
        get { lock (_lock) { return _highest_at_once; } }
    }

    // finishes when the first request has arrived
    public Task Started
    {
        get { return _started.Task; }
    }

    // lets every waiting and later request go on
    public void Release()
    {
        _release.TrySetResult(true);
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancel_token)
    {
        lock (_lock)
        {
            _call_count = _call_count + 1;
            _running = _running + 1;

            if (_running > _highest_at_once)
            {
                _highest_at_once = _running;
            }
        }

        _started.TrySetResult(true);

        try
        {
            await _release.Task.WaitAsync(cancel_token);
        }
        finally
        {
            lock (_lock)
            {
                _running = _running - 1;
            }
        }

        HttpResponseMessage response = new HttpResponseMessage(HttpStatusCode.OK);
        response.Content = new StringContent(_body);
        return response;
    }
}
