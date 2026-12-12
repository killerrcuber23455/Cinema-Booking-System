// our own graph of films, a film is a vertex and a weighted edge means two films are related (owner: kushal, card 496)
// it uses our own HashTable, ChainList and arrays, not List, Dictionary, HashSet, Queue, Stack or LinkedList from .NET.
// rules, so the design and the tests say the same thing (see docs/design/graph.md):
// - an edge goes both ways: AddEdge(1, 2, 5) also means 2 to 1
// - neighbours come back in the order the edges were added, BFS and DFS visit them in that order
// - an id that is not in the graph gives false, or an empty array
// - a weight of 0 or less is not valid
namespace CinemaBooking.DataStructures
{
    public class Graph
    {
        // one edge: the film it goes to and its weight
        private class Edge
        {
            public int To;
            public int Weight;

            public Edge(int to, int weight)
            {
                To = to;
                Weight = weight;
            }
        }

        // one film: its id and its edges in the order they were added
        private class Vertex
        {
            public int Id;
            public ChainList<Edge> Edges = new ChainList<Edge>();

            public Vertex(int id)
            {
                Id = id;
            }
        }

        // finds a film by its id in O(1) on average
        private readonly HashTable<int, Vertex> _vertices = new HashTable<int, Vertex>();

        // add a film as a vertex. false if the id is already in the graph
        public bool AddVertex(int film_id)
        {
            return _vertices.Add(film_id, new Vertex(film_id));
        }

        // join two films with a weight above 0. false if a film is missing, the weight is 0 or less,
        // both ids are the same film, or the edge is already there
        public bool AddEdge(int from_id, int to_id, int weight)
        {
            if (weight <= 0 || from_id == to_id)
            {
                return false;
            }

            Vertex? from_vertex = _vertices.Find(from_id);
            Vertex? to_vertex = _vertices.Find(to_id);
            if (from_vertex == null || to_vertex == null)
            {
                return false;
            }

            if (from_vertex.Edges.Find(e => e.To == to_id) != null)
            {
                return false;
            }

            from_vertex.Edges.Add(new Edge(to_id, weight));
            to_vertex.Edges.Add(new Edge(from_id, weight));
            return true;
        }

        // remove a film and every edge that touches it. false if the film is not in the graph
        public bool RemoveVertex(int film_id)
        {
            Vertex? vertex = _vertices.Find(film_id);
            if (vertex == null)
            {
                return false;
            }

            // the edges go both ways, so every neighbour has an edge back to this film
            Edge[] edges = vertex.Edges.ListAll();
            for (int i = 0; i < edges.Length; i++)
            {
                Vertex? other = _vertices.Find(edges[i].To);
                if (other != null)
                {
                    other.Edges.Remove(e => e.To == film_id);
                }
            }

            _vertices.Remove(film_id);
            return true;
        }

        // remove the edge between two films. false if the edge or a film is missing
        public bool RemoveEdge(int from_id, int to_id)
        {
            Vertex? from_vertex = _vertices.Find(from_id);
            Vertex? to_vertex = _vertices.Find(to_id);
            if (from_vertex == null || to_vertex == null)
            {
                return false;
            }

            if (!from_vertex.Edges.Remove(e => e.To == to_id))
            {
                return false;
            }

            to_vertex.Edges.Remove(e => e.To == from_id);
            return true;
        }

        // the films joined to this film, in the order the edges were added. empty if the film is not in the graph
        public int[] GetNeighbours(int film_id)
        {
            Vertex? vertex = _vertices.Find(film_id);
            if (vertex == null)
            {
                return new int[0];
            }

            Edge[] edges = vertex.Edges.ListAll();
            int[] ids = new int[edges.Length];
            for (int i = 0; i < edges.Length; i++)
            {
                ids[i] = edges[edges.Length - 1 - i].To; // ListAll gives the newest edge first, so read it from the end
            }
            return ids;
        }

        // breadth first search from a film: the film ids in the order they are visited. empty if the start is missing
        public int[] BFS(int start_id)
        {
            if (_vertices.Find(start_id) == null)
            {
                return new int[0];
            }

            // the array is the queue: films enter at the tail and are visited from the head
            int[] queue = new int[_vertices.Count];
            HashTable<int, bool> seen = new HashTable<int, bool>();
            int head = 0;
            int tail = 0;
            seen.Add(start_id, true);
            queue[tail++] = start_id;

            while (head < tail)
            {
                int[] neighbours = GetNeighbours(queue[head++]);
                for (int i = 0; i < neighbours.Length; i++)
                {
                    if (seen.Add(neighbours[i], true))
                    {
                        queue[tail++] = neighbours[i];
                    }
                }
            }

            return Trim(queue, tail);
        }

        // depth first search from a film: the film ids in the order they are visited. empty if the start is missing
        public int[] DFS(int start_id)
        {
            if (_vertices.Find(start_id) == null)
            {
                return new int[0];
            }

            int[] order = new int[_vertices.Count];
            int order_count = 0;
            HashTable<int, bool> seen = new HashTable<int, bool>();
            int[] stack = new int[16];
            int top = 0;
            stack[top++] = start_id;

            while (top > 0)
            {
                int current = stack[--top];
                if (!seen.Add(current, true))
                {
                    continue;
                }
                order[order_count++] = current;

                // the neighbours go on the stack from the last to the first, so the first one is taken next
                int[] neighbours = GetNeighbours(current);
                for (int i = neighbours.Length - 1; i >= 0; i--)
                {
                    if (top == stack.Length)
                    {
                        stack = Grow(stack);
                    }
                    stack[top++] = neighbours[i];
                }
            }

            return Trim(order, order_count);
        }

        // the cheapest path from one film to another (Dijkstra with our own min-heap), both ends included.
        // empty if there is no path or a film is missing
        public int[] ShortestPath(int from_id, int to_id)
        {
            if (_vertices.Find(from_id) == null || _vertices.Find(to_id) == null)
            {
                return new int[0];
            }

            HashTable<int, int> previous = new HashTable<int, int>();
            int[] settled = new int[_vertices.Count];
            int settled_count = Dijkstra(from_id, true, to_id, previous, settled);
            if (settled_count == 0 || settled[settled_count - 1] != to_id)
            {
                return new int[0];
            }

            // walk back from the end to the start, then turn the order round
            int[] backwards = new int[_vertices.Count];
            int length = 0;
            int step = to_id;
            backwards[length++] = step;
            while (step != from_id)
            {
                step = previous.Find(step);
                backwards[length++] = step;
            }

            int[] path = new int[length];
            for (int i = 0; i < length; i++)
            {
                path[i] = backwards[length - 1 - i];
            }
            return path;
        }

        // Dijkstra from one film. previous gets the film before each film on its cheapest path, and settled gets the films
        // in the order their cheapest cost became sure (the start is first). it stops early when it reaches stop_id.
        // returns how many films were settled
        private int Dijkstra(int start_id, bool has_stop, int stop_id, HashTable<int, int> previous, int[] settled, int[]? settled_costs = null)
        {
            HashTable<int, int> best = new HashTable<int, int>();
            HashTable<int, bool> done = new HashTable<int, bool>();
            MinHeap heap = new MinHeap();
            int settled_count = 0;
            best.Add(start_id, 0);
            heap.Push(0, start_id);

            while (heap.Count > 0)
            {
                heap.Pop(out int cost, out int current);
                if (!done.Add(current, true))
                {
                    // an older, dearer entry of a film that is already settled
                    continue;
                }
                if (settled_costs != null)
                {
                    settled_costs[settled_count] = cost;
                }
                settled[settled_count++] = current;
                if (has_stop && current == stop_id)
                {
                    break;
                }

                Edge[] edges = _vertices.Find(current)!.Edges.ListAll();
                for (int i = 0; i < edges.Length; i++)
                {
                    int to_id = edges[i].To;
                    int new_cost = cost + edges[i].Weight;
                    if (best.Add(to_id, new_cost))
                    {
                        previous.Add(to_id, current);
                        heap.Push(new_cost, to_id);
                    }
                    else if (new_cost < best.Find(to_id))
                    {
                        best.Remove(to_id);
                        best.Add(to_id, new_cost);
                        previous.Remove(to_id);
                        previous.Add(to_id, current);
                        heap.Push(new_cost, to_id);
                    }
                }
            }

            return settled_count;
        }

        // how many films are in the graph, so a caller can make arrays big enough for CostsFrom (card 486)
        public int VertexCount
        {
            get { return _vertices.Count; }
        }

        // every film this film can reach with its cheapest cost, in the order the costs became sure (the start first, cost 0)
        // ids and costs must hold VertexCount items. returns how many were filled, 0 if the film is missing (card 486)
        public int CostsFrom(int start_id, int[] ids, int[] costs)
        {
            if (_vertices.Find(start_id) == null)
            {
                return 0;
            }
            return Dijkstra(start_id, false, 0, new HashTable<int, int>(), ids, costs);
        }

        // up to count films closest to this film, the nearest first, not the film itself. empty if the film is missing
        public int[] RelatedFilms(int film_id, int count)
        {
            if (_vertices.Find(film_id) == null || count <= 0)
            {
                return new int[0];
            }

            HashTable<int, int> previous = new HashTable<int, int>();
            int[] settled = new int[_vertices.Count];
            int settled_count = Dijkstra(film_id, false, 0, previous, settled);

            // settled[0] is the film itself, so the answer starts at 1
            int wanted = Math.Min(count, settled_count - 1);
            int[] related = new int[wanted];
            for (int i = 0; i < wanted; i++)
            {
                related[i] = settled[i + 1];
            }
            return related;
        }

        // makes a bigger array and copies the old items into it
        private static int[] Grow(int[] old_items)
        {
            int[] new_items = new int[old_items.Length * 2];
            for (int i = 0; i < old_items.Length; i++)
            {
                new_items[i] = old_items[i];
            }
            return new_items;
        }

        // makes an array with exactly count items
        private static int[] Trim(int[] items, int count)
        {
            int[] result = new int[count];
            for (int i = 0; i < count; i++)
            {
                result[i] = items[i];
            }
            return result;
        }

        // a small min-heap on arrays: the cheapest cost is at the top, equal costs come out in the order they went in
        private class MinHeap
        {
            private int[] _costs = new int[16];
            private int[] _ids = new int[16];
            private int[] _seqs = new int[16];
            private int _size;
            private int _next_seq;

            public int Count
            {
                get { return _size; }
            }

            public void Push(int cost, int id)
            {
                if (_size == _costs.Length)
                {
                    _costs = Grow(_costs);
                    _ids = Grow(_ids);
                    _seqs = Grow(_seqs);
                }

                int child = _size++;
                _costs[child] = cost;
                _ids[child] = id;
                _seqs[child] = _next_seq++;
                while (child > 0 && IsBefore(child, (child - 1) / 2))
                {
                    Swap(child, (child - 1) / 2);
                    child = (child - 1) / 2;
                }
            }

            public void Pop(out int cost, out int id)
            {
                cost = _costs[0];
                id = _ids[0];
                _size--;
                _costs[0] = _costs[_size];
                _ids[0] = _ids[_size];
                _seqs[0] = _seqs[_size];

                int parent = 0;
                while (true)
                {
                    int smallest = parent;
                    int left = 2 * parent + 1;
                    int right = left + 1;
                    if (left < _size && IsBefore(left, smallest))
                    {
                        smallest = left;
                    }
                    if (right < _size && IsBefore(right, smallest))
                    {
                        smallest = right;
                    }
                    if (smallest == parent)
                    {
                        break;
                    }
                    Swap(parent, smallest);
                    parent = smallest;
                }
            }

            private bool IsBefore(int a, int b)
            {
                if (_costs[a] != _costs[b])
                {
                    return _costs[a] < _costs[b];
                }
                return _seqs[a] < _seqs[b];
            }

            private void Swap(int a, int b)
            {
                int cost = _costs[a];
                int id = _ids[a];
                int seq = _seqs[a];
                _costs[a] = _costs[b];
                _ids[a] = _ids[b];
                _seqs[a] = _seqs[b];
                _costs[b] = cost;
                _ids[b] = id;
                _seqs[b] = seq;
            }
        }
    }
}
