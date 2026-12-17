# Film graph (card 496)

Owner: Kushal. Tests: Akilesh (card 497, table in docs/testing/graph-tests.md).

## What it is

A graph of films. A film is a vertex (its id). An edge joins two films that are related, and its weight says how far apart they are: a small weight means very close. The graph gives "related films" and the shortest path between two films.

## How it is stored

- Every film id has a slot in a growing array of our own (no List, Dictionary, HashSet, Queue, Stack or LinkedList from .NET).
- Each film keeps its neighbours in a growing array, new edges are added at the end, so the order of the edges is kept.
- A HashTable (our own) finds the slot of a film id in O(1) on average.
- The min-heap for Dijkstra is also our own, on an array.

## Rules (the tests follow these)

| Question | Answer |
|---|---|
| Direction of an edge | Both ways: AddEdge(1, 2, 5) also gives 2 to 1 |
| Order of neighbours | The order the edges were added. BFS and DFS visit them in that order |
| Film id not in the graph | false for AddEdge, RemoveVertex, RemoveEdge. Empty array for GetNeighbours, BFS, DFS, ShortestPath, RelatedFilms |
| Weight of 0 or less | AddEdge returns false |
| Same film twice | AddEdge returns false |
| Edge already there | AddEdge returns false |
| Vertex already there | AddVertex returns false |
| RemoveVertex | Removes the film and every edge that touches it |
| No path between two films | ShortestPath gives an empty array |
| ShortestPath from a film to itself | Gives just that film id, for example [1], because both ends are included. An unknown film still gives an empty array |

## Methods and cost (V = films, E = edges, d = neighbours of one film)

| Method | What it does | Cost |
|---|---|---|
| AddVertex(film_id) | add a film | O(1) on average |
| AddEdge(from_id, to_id, weight) | join two films | O(d) (it checks the edge is not there yet) |
| RemoveVertex(film_id) | remove a film and its edges | O(d + sum of the neighbours' d) |
| RemoveEdge(from_id, to_id) | remove one edge | O(d) |
| GetNeighbours(film_id) | the joined films | O(d) |
| BFS(start_id) | breadth first order | O(V + E) |
| DFS(start_id) | depth first order | O(V + E) |
| ShortestPath(from_id, to_id) | cheapest path, Dijkstra | O((V + E) log V) |
| RelatedFilms(film_id, count) | the closest films | O((V + E) log V) |

## How the algorithms work (plain words)

- BFS: start at the film, visit it, then all its neighbours, then their neighbours, ring by ring. A queue of our own (an array) holds the films waiting.
- DFS: start at the film, go to its first neighbour, and keep going deeper before coming back. A stack of our own (an array) holds the films waiting.
- Dijkstra: keep the cheapest known cost to every film. Always take the film with the smallest cost from the min-heap, and see if going through it makes a neighbour cheaper. Weights above 0 are needed, so a taken film never gets cheaper later.
- RelatedFilms: Dijkstra from the film, then give the first count films in the order they were taken.