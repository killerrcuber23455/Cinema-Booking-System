// the arms of the ai agent: each one calls our own services after the role check (owner: shankar)
using CinemaBooking.Data;
using CinemaBooking.DataStructures;
using CinemaBooking.Models;
using CinemaBooking.Services;
using System;
using System.Security.AccessControl;

namespace CinemaBooking.Agent
{
    public class Tools
    {
        private const string SEARCH_FILMS = "search_films";
        private const string REFUSED_TEXT = "this is not allowed for your role";
        private const string ACTION_DONE = "agent_done";
        private const string ACTION_DENIED = "agent_denied";

        // a short list keeps the groq token use low
        private const int MAX_FILMS_SHOWN = 10;

        // the shape every arm has, audit_note is the short text for the log
        private delegate string ArmHandler(AgentInput[] inputs, AgentSession session, out string audit_note);

        private readonly KeywordTable<ArmHandler> _arms = new KeywordTable<ArmHandler>();
        private readonly FilmService _film_service;
        private readonly IUserRepository _user_repository;

        public Tools(FilmService film_service, ShowingService showing_service, BookingService booking_service, IDatabase database, IUserRepository user_repository)
        {
            _film_service = film_service;
            _user_repository = user_repository;

            Role[] everyone = { Role.Guest, Role.Customer, Role.Staff, Role.Admin };
            _arms.Add(SEARCH_FILMS, everyone, SearchFilms);
        }

        // set by prepare_booking so the loop can hand the proposal to the window
        public BookingProposal? LastProposal
        {
            get { throw new NotImplementedException(); }
        }

        public string Run(string arm_name, AgentInput[] inputs, AgentSession session)
        {
            KeywordEntry<ArmHandler>? arm = _arms.Find(arm_name);

            //the name came from the ai, so it is not copied into the log
            if (arm == null)
            {
                Audit(session, ACTION_DENIED, "unknown arm");
                return REFUSED_TEXT;
            }

            // same idea as a button: no right role, no service call
            if (!arm.Allows(session.Role))
            {
                Audit(session, ACTION_DENIED, arm.Name);
                return REFUSED_TEXT;
            }

            if (inputs == null)
            {
                inputs = new AgentInput[0];
            }

            string audit_note;
            string result = arm.Handler(inputs, session, out audit_note);
            Audit(session, ACTION_DONE, arm.Name + ", " + audit_note);
            return result;
        }

        public void Audit(AgentSession session, string action, string details)
        {
            _user_repository.WriteAudit(session.UserId, action, details);
        }

        private string SearchFilms(AgentInput[] inputs, AgentSession session, out string audit_note)
        {
            Film[] found = FindFilms(ReadInput(inputs, "title"), ReadInput(inputs, "genre"));
            audit_note = found.Length + " films";
            return DescribeFilms(found);
        }

        // picks the same service search the films page would use
        private Film[] FindFilms(string title, string genre)
        {
            if (genre == "")
            {
                return _film_service.SearchByTitle(title);
            }
            if (title == "")
            {
                return _film_service.SearchByGenre(genre);
            }
            return _film_service.Search(title, genre);
        }

        // the value of one input, empty text if the ai did not send it
        private static string ReadInput(AgentInput[] inputs, string name)
        {
            for (int index = 0; index < inputs.Length; index++)
            {
                if (inputs[index] != null && string.Equals(inputs[index].Name, name, StringComparison.OrdinalIgnoreCase))
                {
                    return (inputs[index].Value ?? "").Trim();
                }
            }

            return "";
        }

        // only id, title and genre go to the ai
        private static string DescribeFilms(Film[] films)
        {
            if (films.Length == 0)
            {
                return "no films found";
            }

            int shown_count = Math.Min(films.Length, MAX_FILMS_SHOWN);
            string result = "";

            for (int index =0; index < shown_count; index++)
            {
                if (index > 0)
                {
                    result += "\n";
                }
                result += films[index].Id + " | " + films[index].Title + " | " + films[index].Genre;
            }
            if (films.Length > shown_count)
            {
                result += "\nand " + (films.Length - shown_count) + " more";
            }
            return result;
        }
    }
}
