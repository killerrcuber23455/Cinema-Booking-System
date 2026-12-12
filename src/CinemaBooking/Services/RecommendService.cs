// recommends films using the film graph and the age rule (owner: divyesh, card 486)
// rules (see docs/design/recommender.md):
// - gives film ids, nearest first (smallest total weight in the graph), at most count, fewer if there are not enough
// - never gives the film or films the person started from
// - never gives a film whose age rating is above max_age_rating (the age rule from card 507, 0 means all ages)
// - an unknown film id, count of 0 or less, or no data gives an empty array, never null and never an exception
// - one Dijkstra per starting film, O((V + E) log V) each, films above the age limit are walked through but not given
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
            return ForMember(new int[] { film_id }, max_age_rating, count);
        }

        // "for you" for a signed-in member: films close to the films they booked, not ones they already booked
        // a film reached from two booked films counts with its smaller distance, equal distances give the lower id first
        public int[] ForMember(int[] booked_film_ids, int max_age_rating, int count = DefaultCount)
        {
            if (booked_film_ids == null || count <= 0 || _graph == null)
            {
                return new int[0];
            }

            HashTable<int, bool> booked = new HashTable<int, bool>();
            for (int index = 0; index < booked_film_ids.Length; index++)
            {
                booked.Add(booked_film_ids[index], true);
            }

            // the candidates and their best cost, place_of keeps each film's place plus one, so 0 means not seen yet
            int[] candidate_ids = new int[_graph.VertexCount];
            int[] candidate_costs = new int[_graph.VertexCount];
            int candidate_count = 0;
            HashTable<int, int> place_of = new HashTable<int, int>();

            int[] reached_ids = new int[_graph.VertexCount];
            int[] reached_costs = new int[_graph.VertexCount];
            for (int start = 0; start < booked_film_ids.Length; start++)
            {
                int reached_count = _graph.CostsFrom(booked_film_ids[start], reached_ids, reached_costs);
                for (int index = 0; index < reached_count; index++)
                {
                    int film_id = reached_ids[index];
                    if (booked.Find(film_id) || !IsAllowed(film_id, max_age_rating))
                    {
                        continue;
                    }

                    int place = place_of.Find(film_id);
                    if (place == 0)
                    {
                        candidate_ids[candidate_count] = film_id;
                        candidate_costs[candidate_count] = reached_costs[index];
                        candidate_count++;
                        place_of.Add(film_id, candidate_count);
                    }
                    else if (reached_costs[index] < candidate_costs[place - 1])
                    {
                        candidate_costs[place - 1] = reached_costs[index];
                    }
                }
            }

            SortByCostThenId(candidate_ids, candidate_costs, candidate_count);

            int wanted = Math.Min(count, candidate_count);
            int[] result = new int[wanted];
            for (int index = 0; index < wanted; index++)
            {
                result[index] = candidate_ids[index];
            }
            return result;
        }

        // a film the person may watch: in the catalogue and rated at or below their limit (0 means all ages)
        private bool IsAllowed(int film_id, int max_age_rating)
        {
            Film? film = _films.FindById(film_id);
            return film != null && film.AgeRating <= max_age_rating;
        }

        // insertion sort on the two arrays together, the candidate list is short
        private static void SortByCostThenId(int[] ids, int[] costs, int count)
        {
            for (int index = 1; index < count; index++)
            {
                int current_id = ids[index];
                int current_cost = costs[index];
                int place = index - 1;
                while (place >= 0 && (costs[place] > current_cost || (costs[place] == current_cost && ids[place] > current_id)))
                {
                    ids[place + 1] = ids[place];
                    costs[place + 1] = costs[place];
                    place--;
                }
                ids[place + 1] = current_id;
                costs[place + 1] = current_cost;
            }
        }
    }
}
