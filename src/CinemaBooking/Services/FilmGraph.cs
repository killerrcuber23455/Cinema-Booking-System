// builds the film graph for the recommender from the films and from what members booked (owner: divyesh, card 486)
// rules (see docs/design/recommender.md):
// - every film is a vertex, even a film with no edges
// - two different films booked by the same member get an edge of weight 1
// - two different films with the same genre (any case) get an edge of weight 3
// - the booking edges are added first, so two films that are both booked together and in the same genre keep weight 1
// - an edge is added only once (Graph.AddEdge refuses a second one), film ids that are not in films are ignored
using System;
using CinemaBooking.DataStructures;
using CinemaBooking.Models;

namespace CinemaBooking.Services
{
    public static class FilmGraph
    {
        public const int BookedTogetherWeight = 1;
        public const int SameGenreWeight = 3;

        // films: every film in the catalogue
        // booked_by_member: one array of film ids per member, the films that member booked (repeats are fine)
        // gives an empty graph when films is null or empty, booked_by_member may be null or empty
        public static Graph Build(Film[] films, int[][] booked_by_member)
        {
            Graph graph = new Graph();
            if (films == null)
            {
                return graph;
            }

            for (int index = 0; index < films.Length; index++)
            {
                if (films[index] != null)
                {
                    graph.AddVertex(films[index].Id);
                }
            }

            AddBookingEdges(graph, booked_by_member);
            AddGenreEdges(graph, films);
            return graph;
        }

        // every pair of different films in one member's list, AddEdge ignores a missing film and the same film twice
        private static void AddBookingEdges(Graph graph, int[][] bookings)
        {
            if (bookings == null)
            {
                return;
            }

            for (int member = 0; member < bookings.Length; member++)
            {
                int[] booked = bookings[member];
                if (booked == null)
                {
                    continue;
                }
                for (int first = 0; first < booked.Length; first++)
                {
                    for (int second = first + 1; second < booked.Length; second++)
                    {
                        graph.AddEdge(booked[first], booked[second], BookedTogetherWeight);
                    }
                }
            }
        }

        // films are grouped by genre in our own HashTable first, so only films of the same genre are paired
        private static void AddGenreEdges(Graph graph, Film[] films)
        {
            HashTable<string, ChainList<int>> by_genre = new HashTable<string, ChainList<int>>();
            for (int index = 0; index < films.Length; index++)
            {
                Film film = films[index];
                if (film == null || string.IsNullOrWhiteSpace(film.Genre))
                {
                    continue;
                }

                string genre_key = film.Genre.Trim().ToLowerInvariant();
                ChainList<int>? same_genre = by_genre.Find(genre_key);
                if (same_genre == null)
                {
                    same_genre = new ChainList<int>();
                    by_genre.Add(genre_key, same_genre);
                }
                same_genre.Add(film.Id);
            }

            ChainList<int>[] groups = by_genre.ListAll();
            for (int group = 0; group < groups.Length; group++)
            {
                int[] ids = groups[group].ListAll();
                for (int first = 0; first < ids.Length; first++)
                {
                    for (int second = first + 1; second < ids.Length; second++)
                    {
                        graph.AddEdge(ids[first], ids[second], SameGenreWeight);
                    }
                }
            }
        }
    }
}
