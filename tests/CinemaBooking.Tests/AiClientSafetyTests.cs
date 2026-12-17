// tests for the safer ai client: one call at a time, 429 with Retry-After, 401, cancel and the failure kinds (owner: shankar)
// written before the code for card 468, so they fail first (red) and pass after (green)
// they use fake http handlers and never call the real api
using System.Diagnostics;
using System.Net;
using CinemaBooking.Agent;
using CinemaBooking.Models;
using CinemaBooking.Tests.Fakes;

namespace CinemaBooking.Tests;

[TestClass]
public class AiClientSafetyTests
{
    private const string ENDPOINT = "https://example.com/fake-ai-endpoint";
    private const string MODEL = "FAKE-MODEL-NAME";
    private const string KEY = "test-secret-123";

    private const string GOOD_JSON = """{"choices":[{"message":{"role":"assistant","content":"Dune is on at 18:00"}}]}""";

    private const string BUSY_MESSAGE = "the AI is busy, please wait a minute and try again";
    private const string ALREADY_WORKING_MESSAGE = "the AI is already working on a request, please wait";
    private const string KEY_REFUSED_MESSAGE = "the AI key was refused";
    private const string TIMEOUT_MESSAGE = "the AI did not answer within 20 seconds, please try again";
    private const string STOPPED_MESSAGE = "the request was stopped";

    private static AgentMessage[] OneMessage()
    {
        return new AgentMessage[] { new AgentMessage("user", "what is on tonight?") };
    }

    private static AiClient MakeClient(HttpMessageHandler handler)
    {
        return new AiClient(ENDPOINT, MODEL, KEY, handler);
    }

    private static Task<AiReply> Ask(AiClient client)
    {
        return client.AskAsync(OneMessage(), new ArmInfo[0], CancellationToken.None);
    }

    private static FakeSequenceHttpHandler MakeSequence(HttpStatusCode[] status_codes, string[] bodies, string[] retry_afters)
    {
        return new FakeSequenceHttpHandler(status_codes, bodies, retry_afters);
    }

    [TestMethod]
    public async Task AskAsync_429WithRetryAfterZero_RetriesOnceAndGivesTheText()
    {
        FakeSequenceHttpHandler handler = MakeSequence(
            new HttpStatusCode[] { HttpStatusCode.TooManyRequests, HttpStatusCode.OK },
            new string[] { "", GOOD_JSON },
            new string[] { "0", "" });

        AiReply reply = await Ask(MakeClient(handler));

        Assert.IsTrue(reply.IsOk);
        Assert.AreEqual("Dune is on at 18:00", reply.Text);
        Assert.AreEqual(2, handler.CallCount);
    }

    [TestMethod]
    public async Task AskAsync_429Twice_RetriesOnlyOnceThenSaysBusy()
    {
        FakeSequenceHttpHandler handler = MakeSequence(
            new HttpStatusCode[] { HttpStatusCode.TooManyRequests, HttpStatusCode.TooManyRequests },
            new string[] { "", "" },
            new string[] { "0", "0" });

        AiReply reply = await Ask(MakeClient(handler));

        Assert.IsFalse(reply.IsOk);
        Assert.AreEqual(BUSY_MESSAGE, reply.ErrorMessage);
        Assert.AreEqual(AiFailureKind.Busy, reply.Kind);
        Assert.AreEqual(2, handler.CallCount);
    }

    [TestMethod]
    public async Task AskAsync_429WithoutRetryAfter_DoesNotRetry()
    {
        FakeSequenceHttpHandler handler = MakeSequence(
            new HttpStatusCode[] { HttpStatusCode.TooManyRequests, HttpStatusCode.OK },
            new string[] { "", GOOD_JSON },
            new string[] { "", "" });

        AiReply reply = await Ask(MakeClient(handler));

        Assert.AreEqual(BUSY_MESSAGE, reply.ErrorMessage);
        Assert.AreEqual(AiFailureKind.Busy, reply.Kind);
        Assert.AreEqual(1, handler.CallCount);
    }

    // a wait longer than 10 seconds would break the 20 second call limit, so there is no wait and no retry
    [TestMethod]
    public async Task AskAsync_429WithTooLongRetryAfter_DoesNotWaitOrRetry()
    {
        FakeSequenceHttpHandler handler = MakeSequence(
            new HttpStatusCode[] { HttpStatusCode.TooManyRequests, HttpStatusCode.OK },
            new string[] { "", GOOD_JSON },
            new string[] { "60", "" });
        Stopwatch watch = Stopwatch.StartNew();

        AiReply reply = await Ask(MakeClient(handler));

        Assert.AreEqual(BUSY_MESSAGE, reply.ErrorMessage);
        Assert.AreEqual(AiFailureKind.Busy, reply.Kind);
        Assert.AreEqual(1, handler.CallCount);
        Assert.IsTrue(watch.ElapsedMilliseconds < 2000, "waited " + watch.ElapsedMilliseconds + " ms");
    }

    [TestMethod]
    public async Task AskAsync_429WithRetryAfterOne_WaitsAboutOneSecondBeforeTheRetry()
    {
        FakeSequenceHttpHandler handler = MakeSequence(
            new HttpStatusCode[] { HttpStatusCode.TooManyRequests, HttpStatusCode.OK },
            new string[] { "", GOOD_JSON },
            new string[] { "1", "" });
        Stopwatch watch = Stopwatch.StartNew();

        AiReply reply = await Ask(MakeClient(handler));

        Assert.IsTrue(reply.IsOk);
        Assert.AreEqual(2, handler.CallCount);
        Assert.IsTrue(watch.ElapsedMilliseconds >= 900, "waited only " + watch.ElapsedMilliseconds + " ms");
    }

    [TestMethod]
    public async Task AskAsync_CancelDuringTheRetryWait_StopsTheCall()
    {
        FakeSequenceHttpHandler handler = MakeSequence(
            new HttpStatusCode[] { HttpStatusCode.TooManyRequests, HttpStatusCode.OK },
            new string[] { "", GOOD_JSON },
            new string[] { "5", "" });
        CancellationTokenSource cancel_source = new CancellationTokenSource();
        cancel_source.CancelAfter(200);
        Stopwatch watch = Stopwatch.StartNew();

        AiReply reply = await MakeClient(handler).AskAsync(OneMessage(), new ArmInfo[0], cancel_source.Token);

        Assert.AreEqual(STOPPED_MESSAGE, reply.ErrorMessage);
        Assert.AreEqual(AiFailureKind.Other, reply.Kind);
        Assert.AreEqual(1, handler.CallCount);
        Assert.IsTrue(watch.ElapsedMilliseconds < 3000, "waited " + watch.ElapsedMilliseconds + " ms");
    }

    [TestMethod]
    public async Task AskAsync_401_StopsWithoutRetryAndShowsNeitherKeyNorBody()
    {
        FakeSequenceHttpHandler handler = MakeSequence(
            new HttpStatusCode[] { HttpStatusCode.Unauthorized, HttpStatusCode.OK },
            new string[] { "invalid key " + KEY, GOOD_JSON },
            new string[] { "", "" });

        AiReply reply = await Ask(MakeClient(handler));

        Assert.IsFalse(reply.IsOk);
        Assert.AreEqual(KEY_REFUSED_MESSAGE, reply.ErrorMessage);
        Assert.AreEqual(AiFailureKind.KeyRefused, reply.Kind);
        Assert.AreEqual(1, handler.CallCount);
        Assert.DoesNotContain(KEY, reply.ErrorMessage);
        Assert.DoesNotContain("invalid key", reply.ErrorMessage);
        Assert.DoesNotContain("appsettings", reply.ErrorMessage);
    }

    [TestMethod]
    public async Task AskAsync_Timeout_HasTheTimeoutKind()
    {
        FakeHttpHandler handler = new FakeHttpHandler(new TaskCanceledException(KEY));

        AiReply reply = await Ask(MakeClient(handler));

        Assert.AreEqual(TIMEOUT_MESSAGE, reply.ErrorMessage);
        Assert.AreEqual(AiFailureKind.Timeout, reply.Kind);
        Assert.DoesNotContain(KEY, reply.ErrorMessage);
    }

    [TestMethod]
    public async Task AskAsync_UserCancels_HasTheOtherKind()
    {
        FakeHttpHandler handler = new FakeHttpHandler(HttpStatusCode.OK, GOOD_JSON);
        CancellationTokenSource cancel_source = new CancellationTokenSource();
        cancel_source.Cancel();

        AiReply reply = await MakeClient(handler).AskAsync(OneMessage(), new ArmInfo[0], cancel_source.Token);

        Assert.AreEqual(STOPPED_MESSAGE, reply.ErrorMessage);
        Assert.AreEqual(AiFailureKind.Other, reply.Kind);
    }

    [TestMethod]
    public async Task AskAsync_EveryOtherFailure_HasTheOtherKindAndNeverTheKey()
    {
        FakeHttpHandler[] handlers = new FakeHttpHandler[]
        {
            new FakeHttpHandler(HttpStatusCode.InternalServerError, "oops " + KEY),
            new FakeHttpHandler(new HttpRequestException("failed for " + KEY)),
            new FakeHttpHandler(HttpStatusCode.OK, "{bad json " + KEY),
            new FakeHttpHandler(HttpStatusCode.OK, "")
        };

        for (int index = 0; index < handlers.Length; index++)
        {
            AiReply reply = await Ask(MakeClient(handlers[index]));

            Assert.IsFalse(reply.IsOk, "handler " + index);
            Assert.AreEqual(AiFailureKind.Other, reply.Kind, "handler " + index);
            Assert.DoesNotContain(KEY, reply.ErrorMessage);
        }
    }

    [TestMethod]
    public async Task AskAsync_NoKeyOrBadEndpoint_HasTheOtherKind()
    {
        FakeHttpHandler handler = new FakeHttpHandler(HttpStatusCode.OK, GOOD_JSON);

        AiReply no_key = await new AiClient(ENDPOINT, MODEL, "", handler).AskAsync(OneMessage(), new ArmInfo[0], CancellationToken.None);
        AiReply bad_endpoint = await new AiClient("not a web address", MODEL, KEY, handler).AskAsync(OneMessage(), new ArmInfo[0], CancellationToken.None);

        Assert.AreEqual(AiFailureKind.Other, no_key.Kind);
        Assert.AreEqual(AiFailureKind.Other, bad_endpoint.Kind);
        Assert.AreEqual(0, handler.CallCount);
    }

    // two calls at once do not overlap: the second is refused at once and never reaches the network
    [TestMethod]
    public async Task AskAsync_SecondCallWhileOneRuns_IsRefusedAtOnce()
    {
        FakeBlockingHttpHandler handler = new FakeBlockingHttpHandler(GOOD_JSON);
        AiClient client = MakeClient(handler);

        try
        {
            Task<AiReply> first_call = Ask(client);
            await handler.Started;

            Task<AiReply> second_call = Ask(client);
            Task finished = await Task.WhenAny(second_call, Task.Delay(2000));

            Assert.AreSame(second_call, finished, "the second call waited instead of being refused");

            AiReply second_reply = await second_call;

            Assert.AreEqual(ALREADY_WORKING_MESSAGE, second_reply.ErrorMessage);
            Assert.AreEqual(AiFailureKind.Busy, second_reply.Kind);
            Assert.AreEqual(1, handler.CallCount);

            handler.Release();
            AiReply first_reply = await first_call;
            AiReply third_reply = await Ask(client);

            Assert.IsTrue(first_reply.IsOk);
            Assert.IsTrue(third_reply.IsOk);
            Assert.AreEqual(2, handler.CallCount);
            Assert.AreEqual(1, handler.HighestAtOnce);
        }
        finally
        {
            handler.Release();
        }
    }

    // guard tests: these pass in red on purpose, they must still pass after the change
    [TestMethod]
    public async Task AskAsync_GoodReply_HasNoFailureKind()
    {
        FakeHttpHandler handler = new FakeHttpHandler(HttpStatusCode.OK, GOOD_JSON);

        AiReply reply = await Ask(MakeClient(handler));

        Assert.IsTrue(reply.IsOk);
        Assert.AreEqual(AiFailureKind.None, reply.Kind);
    }

    [TestMethod]
    public async Task AskAsync_AfterAFailedCall_TheClientWorksAgain()
    {
        FakeSequenceHttpHandler handler = MakeSequence(
            new HttpStatusCode[] { HttpStatusCode.InternalServerError, HttpStatusCode.OK },
            new string[] { "", GOOD_JSON },
            new string[] { "", "" });
        AiClient client = MakeClient(handler);

        AiReply first_reply = await Ask(client);
        AiReply second_reply = await Ask(client);

        Assert.IsFalse(first_reply.IsOk);
        Assert.IsTrue(second_reply.IsOk);
    }
}
