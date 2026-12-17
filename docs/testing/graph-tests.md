# Graph tests (card 497)

Author: Akilesh Sookhareea (Tester 1)
Status: draft, to agree with Kushal (card 496 owns the Graph class) before any test code is written.

The tests are for `src/CinemaBooking/DataStructures/Graph.cs`, class `Graph`. The vertices are film ids. An edge joins two films of the same genre, with weight 1, and goes both ways. The tests use the names from card 496:

AddVertex(int film_id), AddEdge(int from_id, int to_id, int weight), RemoveVertex(int film_id), RemoveEdge(int from_id, int to_id), GetNeighbours(int film_id), BFS(int start_id), DFS(int start_id), ShortestPath(int from_id, int to_id), RelatedFilms(int film_id, int count).

## Questions for Kushal

1. In what order are the neighbours of a film visited by BFS and DFS? The tests below assume the order the edges were added (first edge added, first neighbour visited). If it is different, the expected orders in GRAPH-10 to GRAPH-19 change.
2. What does a method return for a film id that is not in the graph: false for AddEdge, RemoveVertex and RemoveEdge, and an empty array for GetNeighbours, BFS, DFS and ShortestPath? The tests below assume this.
3. Does AddEdge with a weight of 0 or less count as invalid? The tests below assume it returns false.

## How the tests are written

Red first (card 497): the tests are written and pushed against an empty Graph.cs whose methods throw NotImplementedException, so they fail on purpose. Kushal then writes the code until they pass (green). Screenshots of the red run and the green run go in docs/testing/screenshots. Each test builds its own small Graph and uses no database. The graphs are drawn with film ids, for example 1-2-3 means a path from film 1 to film 3 through film 2.

## Test-case table

| Test ID | Test type | Mode | Area | What is tested | Preconditions | Test data | Post-conditions | Expected result | Actual result | Pass/Fail | Executed date | Tester | Bug ID |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| GRAPH-01 | Boundary/negative | Automatic | Graph | Empty graph, BFS | New Graph with no vertices | BFS(1) | No change | Empty array, no crash | | Not run | - | Akilesh | - |
| GRAPH-02 | Boundary/negative | Automatic | Graph | Empty graph, DFS | New Graph with no vertices | DFS(1) | No change | Empty array, no crash | | Not run | - | Akilesh | - |
| GRAPH-03 | Boundary/negative | Automatic | Graph | Empty graph, shortest path | New Graph with no vertices | ShortestPath(1, 2) | No change | Empty array, no crash | | Not run | - | Akilesh | - |
| GRAPH-04 | White-box | Automatic | Graph | One vertex, BFS and DFS | Graph with vertex 1 only | BFS(1), DFS(1) | No change | Both return 1 | | Not run | - | Akilesh | - |
| GRAPH-05 | White-box | Automatic | Graph | One vertex, path to itself | Graph with vertex 1 only | ShortestPath(1, 1) | No change | Returns 1 (a path of one film) | | Not run | - | Akilesh | - |
| GRAPH-06 | White-box | Automatic | Graph | Two vertices with no edge, shortest path | Graph with vertices 1 and 2, no edge | ShortestPath(1, 2) | No change | Empty array (no path) | | Not run | - | Akilesh | - |
| GRAPH-07 | White-box | Automatic | Graph | Two vertices with no edge, BFS | Graph with vertices 1 and 2, no edge | BFS(1) | No change | Returns 1 only, film 2 is not reached | | Not run | - | Akilesh | - |
| GRAPH-08 | White-box | Automatic | Graph | Add a vertex that already exists | Graph with vertex 1 | AddVertex(1) again | Still one vertex | Returns false | | Not run | - | Akilesh | - |
| GRAPH-09 | White-box | Automatic | Graph | Add a new vertex | Empty Graph | AddVertex(1) | One vertex | Returns true | | Not run | - | Akilesh | - |
| GRAPH-10 | White-box | Automatic | Graph | Path of 3, BFS | Edges 1-2 and 2-3 | BFS(1) | No change | Returns 1, 2, 3 | | Not run | - | Akilesh | - |
| GRAPH-11 | White-box | Automatic | Graph | Path of 3, DFS | Edges 1-2 and 2-3 | DFS(1) | No change | Returns 1, 2, 3 | | Not run | - | Akilesh | - |
| GRAPH-12 | White-box | Automatic | Graph | Path of 3, shortest path | Edges 1-2 and 2-3, weight 1 each | ShortestPath(1, 3) | No change | Returns 1, 2, 3 | | Not run | - | Akilesh | - |
| GRAPH-13 | White-box | Automatic | Graph | Edges go both ways | Edge 1-2 added once | GetNeighbours(1), GetNeighbours(2) | No change | 1 has neighbour 2 and 2 has neighbour 1 | | Not run | - | Akilesh | - |
| GRAPH-14 | White-box | Automatic | Graph | BFS goes level by level, DFS goes deep first | Edges 1-2, 1-3, 2-4 added in this order | BFS(1), DFS(1) | No change | BFS returns 1, 2, 3, 4. DFS returns 1, 2, 4, 3 | | Not run | - | Akilesh | - |
| GRAPH-15 | White-box | Automatic | Graph | A cycle is not visited twice | Edges 1-2, 2-3, 3-1 | BFS(1), DFS(1) | No change | Each returns 3 films, no film twice | | Not run | - | Akilesh | - |
| GRAPH-16 | White-box | Automatic | Graph | Two paths of equal length | Edges 1-2, 2-4, 1-3, 3-4, weight 1 each | ShortestPath(1, 4) | No change | A path of 3 films that starts with 1 and ends with 4 (either 1, 2, 4 or 1, 3, 4) | | Not run | - | Akilesh | - |
| GRAPH-17 | White-box | Automatic | Graph | A longer path with a lower total weight wins | Edge 1-4 weight 10. Edges 1-2, 2-3, 3-4 weight 1 each | ShortestPath(1, 4) | No change | Returns 1, 2, 3, 4 (total 3), not 1, 4 (total 10) | | Not run | - | Akilesh | - |
| GRAPH-18 | White-box | Automatic | Graph | Remove a vertex | Edges 1-2 and 2-3 | RemoveVertex(2), then GetNeighbours(1), GetNeighbours(3), ShortestPath(1, 3) | Vertex 2 gone | RemoveVertex returns true, 1 and 3 have no neighbours, the path is an empty array | | Not run | - | Akilesh | - |
| GRAPH-19 | White-box | Automatic | Graph | Remove an edge | Edges 1-2 and 2-3 | RemoveEdge(1, 2), then GetNeighbours(1), GetNeighbours(2) | Edge gone, both vertices stay | RemoveEdge returns true, 1 has no neighbours, 2 has only 3, BFS(1) returns 1 | | Not run | - | Akilesh | - |
| GRAPH-20 | White-box | Automatic | Graph | Remove an edge that is not there | Vertices 1 and 2, no edge | RemoveEdge(1, 2) | No change | Returns false | | Not run | - | Akilesh | - |
| GRAPH-21 | White-box | Automatic | Graph | Duplicate edge | Edge 1-2 already added | AddEdge(1, 2, 1), then AddEdge(2, 1, 1) | Still one edge | Both return false, GetNeighbours(1) has 2 once | | Not run | - | Akilesh | - |
| GRAPH-22 | Boundary/negative | Automatic | Graph | Edge to a vertex that does not exist | Graph with vertex 1 only | AddEdge(1, 99, 1) | No change | Returns false, 99 is not added by itself | | Not run | - | Akilesh | - |
| GRAPH-23 | Boundary/negative | Automatic | Graph | Vertex that does not exist, every method | Graph with vertex 1 only | GetNeighbours(99), BFS(99), DFS(99), ShortestPath(1, 99), RemoveVertex(99) | No change | Empty arrays, RemoveVertex returns false, no crash | | Not run | - | Akilesh | - |
| GRAPH-24 | Boundary/negative | Automatic | Graph | Weight of 0 or less | Vertices 1 and 2 | AddEdge(1, 2, 0), AddEdge(1, 2, -5) | No edge | Both return false | | Not run | - | Akilesh | - |
| GRAPH-25 | Boundary/negative | Automatic | Graph | Edge from a vertex to itself | Vertex 1 | AddEdge(1, 1, 1) | No edge | Returns false | | Not run | - | Akilesh | - |
| GRAPH-26 | White-box | Automatic | Graph | Related films, nearest first | Edges 1-2, 1-3, 2-4, 3-5 | RelatedFilms(1, 3) | No change | Returns 3 films, the nearest first (2 and 3, then 4 or 5), never film 1 itself | | Not run | - | Akilesh | - |
| GRAPH-27 | Boundary/negative | Automatic | Graph | Related films, asking for more than exist | Edges 1-2 | RelatedFilms(1, 10) | No change | Returns only 2, no crash | | Not run | - | Akilesh | - |
| GRAPH-28 | Boundary/negative | Automatic | Graph | Related films, count of 0 or less | Edges 1-2 | RelatedFilms(1, 0), RelatedFilms(1, -1) | No change | Empty array | | Not run | - | Akilesh | - |
| GRAPH-29 | Performance | Automatic | Graph | Big graph, BFS and shortest path | 1000 vertices in a chain, weight 1 | BFS(1), ShortestPath(1, 1000) | No change | BFS returns 1000 films, the path has 1000 films, both under 1 second | | Not run | - | Akilesh | - |
| GRAPH-30 | White-box | Automatic | Graph | Graph is built from films of the same genre | Three Drama films (ids 1, 2, 3) and one Comedy film (id 4) | Build the graph the way card 486 does | No change | 1, 2 and 3 are joined to each other, 4 has no edge | | Not run | - | Akilesh | - |

GRAPH-30 depends on how card 486 builds the graph. I will check it with Divyesh and drop it if the code that builds the graph is not a separate method.
