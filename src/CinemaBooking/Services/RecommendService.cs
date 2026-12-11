// recommends films using the film graph and the age rule (owner: divyesh, card 486)
// this is the empty version: every method throws NotImplementedException, so akilesh can write the tests first.
// rules (see docs/design/recommender.md):
// - gives film ids, nearest first (smallest total weight in the graph), at most count, fewer if there are not enough
// - never gives the film or films the person started from
// - never gives a film whose age rating is above max_age_rating (the age rule from card 507, 0 means all ages)
// - an unknown film id, count of 0 or less, or no data gives an empty array, never null and never an exception
using System;
using CinemaBooking.DataStructures;
using CinemaBooking.Models;

namespace CinemaBooking.Services
{
    public class RecommendService
    {
        public const int DefaultCount = 3;

        private readonly Graph _graph;
        private readonly FilmService _films;

        public RecommendService(Graph graph, FilmService films)
        {
            _graph = graph;
            _films = films;
        }

        // "you might also like" on a film page: films close to this one
        public int[] ForFilm(int film_id, int max_age_rating, int count = DefaultCount)
        {
            throw new NotImplementedException();
        }

        // "for you" for a signed-in member: films close to the films they booked, not ones they already booked
        // a film reached from two booked films counts with its smaller distance
        public int[] ForMember(int[] booked_film_ids, int max_age_rating, int count = DefaultCount)
        {
            throw new NotImplementedException();
        }
    }
}
