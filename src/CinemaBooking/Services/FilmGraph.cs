// builds the film graph for the recommender from the films and from what members booked (owner: divyesh, card 486)
// this is the empty version: every method throws NotImplementedException, so akilesh can write the tests first.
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
            throw new NotImplementedException();
        }
    }
}
