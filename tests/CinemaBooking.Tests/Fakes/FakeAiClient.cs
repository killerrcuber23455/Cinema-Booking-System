// our own fake ai client for the agent tests: gives back scripted replies, never calls the real api (owner: akilesh)
using System.Threading;
using System.Threading.Tasks;
using CinemaBooking.Agent;
using CinemaBooking.Models;

namespace CinemaBooking.Tests.Fakes
{
    public class FakeAiClient : IAiClient
    {
        private readonly AiReply[] _replies;
        private int _next_reply;

        // how many times the agent asked
        public int CallCount { get; private set; }

        // the chat sent on the last call
        public AgentMessage[] LastMessages { get; private set; }

        // the arm list sent on the last call
        public ArmInfo[] LastArms { get; private set; }

        // wait this long before answering (0 = answer at once), used for the timeout and cancel tests
        public int DelayMilliseconds { get; set; }

        // replies are given in order; when they run out the last one is repeated
        public FakeAiClient(params AiReply[] replies)
        {
            _replies = replies;
            _next_reply = 0;
            CallCount = 0;
            LastMessages = new AgentMessage[0];
            LastArms = new ArmInfo[0];
            DelayMilliseconds = 0;
        }

        public async Task<AiReply> AskAsync(AgentMessage[] messages, ArmInfo[] arms, CancellationToken cancel_token)
        {
            CallCount++;
            LastMessages = messages;
            LastArms = arms;

            if (cancel_token.IsCancellationRequested)
            {
                return AiReply.Fail("the request was stopped");
            }

            if (DelayMilliseconds > 0)
            {
                try
                {
                    await Task.Delay(DelayMilliseconds, cancel_token);
                }
                catch (TaskCanceledException)
                {
                    return AiReply.Fail("the request was stopped");
                }
            }

            if (_replies.Length == 0)
            {
                return AiReply.Fail("the fake client has no scripted reply");
            }

            int position = _next_reply;

            if (position >= _replies.Length)
            {
                position = _replies.Length - 1;
            }
            else
            {
                _next_reply++;
            }

            return _replies[position];
        }
    }
}
