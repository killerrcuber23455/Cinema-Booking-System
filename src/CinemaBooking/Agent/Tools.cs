// the arms of the ai agent: each one calls our own services after the role check (owner: shankar)
using System;
using CinemaBooking.Data;
using CinemaBooking.Services;

namespace CinemaBooking.Agent
{
    public class Tools
    {
        public Tools(FilmService film_service, ShowingService showing_service, BookingService booking_service, IDatabase database, IUserRepository userRepository)
        {
        }

        // set by prepare_booking so the loop can hand the proposal to the window
        public BookingProposal? LastProposal
        {
            get { throw new NotImplementedException(); }
        }

        public string Run(string arm_name, AgentInput[] inputs, AgentSession session)
        {
            throw new NotImplementedException();
        }
    }
}
