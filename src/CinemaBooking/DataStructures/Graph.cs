// our own graph of films, a film is a vertex and a weighted edge means two films are related (owner: kushal, card 496)
// it will use our own arrays, ChainList and a min-heap, not List, Dictionary, HashSet, Queue, Stack or LinkedList from .NET.
// this is the empty version: every method throws NotImplementedException, so the tests can be written first.
// rules, so the design and the tests say the same thing (see docs/design/graph.md):
// - an edge goes both ways: AddEdge(1, 2, 5) also means 2 to 1
// - neighbours come back in the order the edges were added, BFS and DFS visit them in that order
// - an id that is not in the graph gives false, or an empty array
// - a weight of 0 or less is not valid
namespace CinemaBooking.DataStructures
{
    public class Graph
    {
        // add a film as a vertex. false if the id is already in the graph
        public bool AddVertex(int film_id)
        {
            throw new NotImplementedException();
        }

        // join two films with a weight above 0. false if a film is missing, the weight is 0 or less,
        // both ids are the same film, or the edge is already there
        public bool AddEdge(int from_id, int to_id, int weight)
        {
            throw new NotImplementedException();
        }

        // remove a film and every edge that touches it. false if the film is not in the graph
        public bool RemoveVertex(int film_id)
        {
            throw new NotImplementedException();
        }

        // remove the edge between two films. false if the edge or a film is missing
        public bool RemoveEdge(int from_id, int to_id)
        {
            throw new NotImplementedException();
        }

        // the films joined to this film, in the order the edges were added. empty if the film is not in the graph
        public int[] GetNeighbours(int film_id)
        {
            throw new NotImplementedException();
        }

        // breadth first search from a film: the film ids in the order they are visited. empty if the start is missing
        public int[] BFS(int start_id)
        {
            throw new NotImplementedException();
        }

        // depth first search from a film: the film ids in the order they are visited. empty if the start is missing
        public int[] DFS(int start_id)
        {
            throw new NotImplementedException();
        }

        // the cheapest path from one film to another (Dijkstra with our own min-heap), both ends included.
        // empty if there is no path or a film is missing
        public int[] ShortestPath(int from_id, int to_id)
        {
            throw new NotImplementedException();
        }

        // up to count films closest to this film, the nearest first, not the film itself. empty if the film is missing
        public int[] RelatedFilms(int film_id, int count)
        {
            throw new NotImplementedException();
        }
    }
}