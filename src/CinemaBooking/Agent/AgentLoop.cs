// the agent loop: asks the ai, runs the arm it wants, stops at the limits (owner: shankar)
using System;
using System.Threading;
using System.Threading.Tasks;
using CinemaBooking.Data;
using CinemaBooking.DataStructures;
using CinemaBooking.Models;

namespace CinemaBooking.Agent
{
    public class AgentLoop
    {
        public const int MAX_STEPS = 5;
        public const int API_TIMEOUT_SECONDS = 20;
        public const int TOTAL_TIMEOUT_SECONDS = 60;

        // constructor 1: the window uses this one, it fills in the normal timeouts
        public AgentLoop(IAiClient ai_client, Tools tools, MemoryQueue memory, IUserRepository user_repository)
            : this(ai_client, tools, memory, user_repository,
                TimeSpan.FromSeconds(API_TIMEOUT_SECONDS), TimeSpan.FromSeconds(TOTAL_TIMEOUT_SECONDS))
        {
        }

        // constructor 2: the tests pass short timeouts so they do not wait a whole minute
        public AgentLoop(IAiClient ai_client, Tools tools, MemoryQueue memory, IUserRepository user_repository,
            TimeSpan api_timeout, TimeSpan total_timeout)
        {
        }

        public Task<AgentResult> RunAsync(string user_text, AgentSession session, CancellationToken cancel_token)
        {
            throw new NotImplementedException();
        }
    }
}