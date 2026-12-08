// card 497: tests for the film graph of card 496 (owner: akilesh, class by kushal)
// red first: Graph.cs is empty and every method throws NotImplementedException, so all of these fail until Kushal writes it.
// the rules come from docs/design/graph.md. the test ids are the GRAPH rows of docs/testing/graph-tests.md.
// a graph is drawn with film ids, 1-2-3 is a path from film 1 to film 3 through film 2. every edge has weight 1 unless said.
using System.Diagnostics;
using CinemaBooking.DataStructures;

namespace CinemaBooking.Tests;

[TestClass]
public class GraphTests
{
    // a graph with these films and no edges
    private static Graph MakeGraph(params int[] film_ids)
    {
        Graph graph = new Graph();
        for (int index = 0; index < film_ids.Length; index++)
        {
            Assert.IsTrue(graph.AddVertex(film_ids[index]), "setup: AddVertex " + film_ids[index]);
        }
        return graph;
    }

    // joins two films, the test stops here if the setup edge is refused
    private static void Join(Graph graph, int from_id, int to_id, int weight = 1)
    {
        Assert.IsTrue(graph.AddEdge(from_id, to_id, weight), "setup: AddEdge " + from_id + "-" + to_id);
    }

    // ---------- empty graph and one vertex ----------

    // GRAPH-01, 02, 03
    [TestMethod]
    public void EmptyGraph_BfsDfsAndShortestPath_GiveEmptyArrays()
    {
        Graph graph = new Graph();

        Assert.AreEqual(0, graph.BFS(1).Length);
        Assert.AreEqual(0, graph.DFS(1).Length);
        Assert.AreEqual(0, graph.ShortestPath(1, 2).Length);
    }

    // GRAPH-04
    [TestMethod]
    public void OneVertex_BfsAndDfs_GiveThatFilm()
    {
        Graph graph = MakeGraph(1);

        CollectionAssert.AreEqual(new int[] { 1 }, graph.BFS(1));
        CollectionAssert.AreEqual(new int[] { 1 }, graph.DFS(1));
    }

    // GRAPH-05: a path from a film to itself is that one film
    [TestMethod]
    public void OneVertex_PathToItself_IsThatFilm()
    {
        Graph graph = MakeGraph(1);

        CollectionAssert.AreEqual(new int[] { 1 }, graph.ShortestPath(1, 1));
    }

    // GRAPH-06
    [TestMethod]
    public void TwoVerticesWithNoEdge_ShortestPath_IsEmpty()
    {
        Graph graph = MakeGraph(1, 2);

        Assert.AreEqual(0, graph.ShortestPath(1, 2).Length);
    }

    // GRAPH-07
    [TestMethod]
    public void TwoVerticesWithNoEdge_Bfs_DoesNotReachTheOther()
    {
        Graph graph = MakeGraph(1, 2);

        CollectionAssert.AreEqual(new int[] { 1 }, graph.BFS(1));
    }

    // ---------- adding ----------

    // GRAPH-08, 09
    [TestMethod]
    public void AddVertex_NewFilmTrue_SameFilmAgainFalse()
    {
        Graph graph = new Graph();

        Assert.IsTrue(graph.AddVertex(1));
        Assert.IsFalse(graph.AddVertex(1));
        CollectionAssert.AreEqual(new int[] { 1 }, graph.BFS(1));
    }

    // GRAPH-13: one AddEdge gives an edge both ways
    [TestMethod]
    public void AddEdge_Once_BothFilmsSeeEachOther()
    {
        Graph graph = MakeGraph(1, 2);

        Join(graph, 1, 2);

        CollectionAssert.AreEqual(new int[] { 2 }, graph.GetNeighbours(1));
        CollectionAssert.AreEqual(new int[] { 1 }, graph.GetNeighbours(2));
    }

    // neighbours come back in the order the edges were added (answer from Kushal)
    [TestMethod]
    public void GetNeighbours_ComeInTheOrderTheEdgesWereAdded()
    {
        Graph graph = MakeGraph(1, 2, 3, 4);

        Join(graph, 1, 3);
        Join(graph, 1, 2);
        Join(graph, 1, 4);

        CollectionAssert.AreEqual(new int[] { 3, 2, 4 }, graph.GetNeighbours(1));
    }

    // GRAPH-21
    [TestMethod]
    public void AddEdge_SameEdgeTwiceOrReversed_IsRefusedAndKeptOnce()
    {
        Graph graph = MakeGraph(1, 2);
        Join(graph, 1, 2);

        Assert.IsFalse(graph.AddEdge(1, 2, 1));
        Assert.IsFalse(graph.AddEdge(2, 1, 1));
        CollectionAssert.AreEqual(new int[] { 2 }, graph.GetNeighbours(1));
    }

    // GRAPH-22
    [TestMethod]
    public void AddEdge_ToAFilmThatIsNotThere_IsRefusedAndDoesNotAddIt()
    {
        Graph graph = MakeGraph(1);

        Assert.IsFalse(graph.AddEdge(1, 99, 1));
        Assert.AreEqual(0, graph.BFS(99).Length);
        Assert.AreEqual(0, graph.GetNeighbours(1).Length);
    }

    // GRAPH-24
    [TestMethod]
    [DataRow(0)]
    [DataRow(-5)]
    public void AddEdge_WeightOfZeroOrLess_IsRefused(int weight)
    {
        Graph graph = MakeGraph(1, 2);

        Assert.IsFalse(graph.AddEdge(1, 2, weight));
        Assert.AreEqual(0, graph.GetNeighbours(1).Length);
    }

    // GRAPH-25
    [TestMethod]
    public void AddEdge_FilmToItself_IsRefused()
    {
        Graph graph = MakeGraph(1);

        Assert.IsFalse(graph.AddEdge(1, 1, 1));
        Assert.AreEqual(0, graph.GetNeighbours(1).Length);
    }

    // ---------- BFS and DFS ----------

    // GRAPH-10
    [TestMethod]
    public void Bfs_PathOfThree_VisitsInOrder()
    {
        Graph graph = MakeGraph(1, 2, 3);
        Join(graph, 1, 2);
        Join(graph, 2, 3);

        CollectionAssert.AreEqual(new int[] { 1, 2, 3 }, graph.BFS(1));
    }

    // GRAPH-11
    [TestMethod]
    public void Dfs_PathOfThree_VisitsInOrder()
    {
        Graph graph = MakeGraph(1, 2, 3);
        Join(graph, 1, 2);
        Join(graph, 2, 3);

        CollectionAssert.AreEqual(new int[] { 1, 2, 3 }, graph.DFS(1));
    }

    // GRAPH-14: edges 1-2, 1-3, 2-4 added in this order. BFS goes level by level, DFS goes deep first
    [TestMethod]
    public void BfsAndDfs_SameGraph_GiveDifferentOrders()
    {
        Graph graph = MakeGraph(1, 2, 3, 4);
        Join(graph, 1, 2);
        Join(graph, 1, 3);
        Join(graph, 2, 4);

        CollectionAssert.AreEqual(new int[] { 1, 2, 3, 4 }, graph.BFS(1));
        CollectionAssert.AreEqual(new int[] { 1, 2, 4, 3 }, graph.DFS(1));
    }

    // GRAPH-15: a cycle is not walked twice
    [TestMethod]
    public void BfsAndDfs_Cycle_VisitEveryFilmOnce()
    {
        Graph graph = MakeGraph(1, 2, 3);
        Join(graph, 1, 2);
        Join(graph, 2, 3);
        Join(graph, 3, 1);

        CollectionAssert.AreEqual(new int[] { 1, 2, 3 }, graph.BFS(1));
        CollectionAssert.AreEqual(new int[] { 1, 2, 3 }, graph.DFS(1));
    }

    // ---------- shortest path ----------

    // GRAPH-12
    [TestMethod]
    public void ShortestPath_PathOfThree_GivesAllThreeFilms()
    {
        Graph graph = MakeGraph(1, 2, 3);
        Join(graph, 1, 2);
        Join(graph, 2, 3);

        CollectionAssert.AreEqual(new int[] { 1, 2, 3 }, graph.ShortestPath(1, 3));
    }

    // GRAPH-16: two paths of the same cost, either one is right
    [TestMethod]
    public void ShortestPath_TwoPathsOfTheSameCost_GivesOneOfThem()
    {
        Graph graph = MakeGraph(1, 2, 3, 4);
        Join(graph, 1, 2);
        Join(graph, 2, 4);
        Join(graph, 1, 3);
        Join(graph, 3, 4);

        int[] path = graph.ShortestPath(1, 4);

        Assert.AreEqual(3, path.Length);
        Assert.AreEqual(1, path[0]);
        Assert.AreEqual(4, path[2]);
        Assert.IsTrue(path[1] == 2 || path[1] == 3, "middle film was " + path[1]);
    }

    // GRAPH-17: more films but a lower total wins
    [TestMethod]
    public void ShortestPath_LongerRouteWithLowerTotal_Wins()
    {
        Graph graph = MakeGraph(1, 2, 3, 4);
        Join(graph, 1, 4, 10);
        Join(graph, 1, 2);
        Join(graph, 2, 3);
        Join(graph, 3, 4);

        CollectionAssert.AreEqual(new int[] { 1, 2, 3, 4 }, graph.ShortestPath(1, 4));
    }

    // ---------- removing ----------

    // GRAPH-18
    [TestMethod]
    public void RemoveVertex_MiddleFilm_RemovesItsEdgesAndTheRoute()
    {
        Graph graph = MakeGraph(1, 2, 3);
        Join(graph, 1, 2);
        Join(graph, 2, 3);

        Assert.IsTrue(graph.RemoveVertex(2));

        Assert.AreEqual(0, graph.GetNeighbours(1).Length);
        Assert.AreEqual(0, graph.GetNeighbours(3).Length);
        Assert.AreEqual(0, graph.GetNeighbours(2).Length);
        Assert.AreEqual(0, graph.ShortestPath(1, 3).Length);
    }

    // GRAPH-19
    [TestMethod]
    public void RemoveEdge_OneEdge_BothFilmsStay()
    {
        Graph graph = MakeGraph(1, 2, 3);
        Join(graph, 1, 2);
        Join(graph, 2, 3);

        Assert.IsTrue(graph.RemoveEdge(1, 2));

        Assert.AreEqual(0, graph.GetNeighbours(1).Length);
        CollectionAssert.AreEqual(new int[] { 3 }, graph.GetNeighbours(2));
        CollectionAssert.AreEqual(new int[] { 1 }, graph.BFS(1));
    }

    // GRAPH-20
    [TestMethod]
    public void RemoveEdge_EdgeThatIsNotThere_ReturnsFalse()
    {
        Graph graph = MakeGraph(1, 2);

        Assert.IsFalse(graph.RemoveEdge(1, 2));
    }

    // a film that is gone can be added again, with no old edges
    [TestMethod]
    public void RemoveVertex_ThenAddAgain_StartsWithNoEdges()
    {
        Graph graph = MakeGraph(1, 2);
        Join(graph, 1, 2);
        graph.RemoveVertex(2);

        Assert.IsTrue(graph.AddVertex(2));
        Assert.AreEqual(0, graph.GetNeighbours(2).Length);
        Assert.AreEqual(0, graph.GetNeighbours(1).Length);
    }

    // ---------- films that are not in the graph ----------

    // GRAPH-23
    [TestMethod]
    public void FilmThatIsNotThere_EveryMethod_GivesEmptyOrFalseAndNoCrash()
    {
        Graph graph = MakeGraph(1);

        Assert.AreEqual(0, graph.GetNeighbours(99).Length);
        Assert.AreEqual(0, graph.BFS(99).Length);
        Assert.AreEqual(0, graph.DFS(99).Length);
        Assert.AreEqual(0, graph.ShortestPath(1, 99).Length);
        Assert.AreEqual(0, graph.ShortestPath(99, 1).Length);
        Assert.AreEqual(0, graph.RelatedFilms(99, 3).Length);
        Assert.IsFalse(graph.RemoveVertex(99));
        Assert.IsFalse(graph.RemoveEdge(1, 99));
    }

    // ---------- related films ----------

    // GRAPH-26: edges 1-2, 1-3, 2-4, 3-5. the nearest two are 2 and 3 (either order), then 4 or 5, never film 1
    [TestMethod]
    public void RelatedFilms_NearestFirstAndNeverTheFilmItself()
    {
        Graph graph = MakeGraph(1, 2, 3, 4, 5);
        Join(graph, 1, 2);
        Join(graph, 1, 3);
        Join(graph, 2, 4);
        Join(graph, 3, 5);

        int[] related = graph.RelatedFilms(1, 3);

        Assert.AreEqual(3, related.Length);
        Assert.IsTrue((related[0] == 2 && related[1] == 3) || (related[0] == 3 && related[1] == 2),
            "first two were " + related[0] + " and " + related[1]);
        Assert.IsTrue(related[2] == 4 || related[2] == 5, "third was " + related[2]);
        CollectionAssert.DoesNotContain(related, 1);
    }

    // the weight counts, not the number of steps: film 3 is two steps away but closer than film 2
    [TestMethod]
    public void RelatedFilms_UsesTheWeights_NotTheNumberOfSteps()
    {
        Graph graph = MakeGraph(1, 2, 3, 4);
        Join(graph, 1, 2, 10);
        Join(graph, 1, 3, 1);
        Join(graph, 3, 4, 1);

        CollectionAssert.AreEqual(new int[] { 3, 4, 2 }, graph.RelatedFilms(1, 3));
    }

    // GRAPH-27
    [TestMethod]
    public void RelatedFilms_AskingForMoreThanThereAre_GivesOnlyThose()
    {
        Graph graph = MakeGraph(1, 2);
        Join(graph, 1, 2);

        CollectionAssert.AreEqual(new int[] { 2 }, graph.RelatedFilms(1, 10));
    }

    // GRAPH-28
    [TestMethod]
    [DataRow(0)]
    [DataRow(-1)]
    public void RelatedFilms_CountOfZeroOrLess_IsEmpty(int count)
    {
        Graph graph = MakeGraph(1, 2);
        Join(graph, 1, 2);

        Assert.AreEqual(0, graph.RelatedFilms(1, count).Length);
    }

    // a film nothing is joined to has no related films
    [TestMethod]
    public void RelatedFilms_FilmWithNoEdges_IsEmpty()
    {
        Graph graph = MakeGraph(1, 2);

        Assert.AreEqual(0, graph.RelatedFilms(1, 5).Length);
    }

    // ---------- size ----------

    // GRAPH-29: a chain of 1000 films
    [TestMethod]
    public void BigChain_BfsAndShortestPath_AreCorrectAndUnderOneSecond()
    {
        Graph graph = new Graph();
        for (int film_id = 1; film_id <= 1000; film_id++)
        {
            graph.AddVertex(film_id);
        }
        for (int film_id = 1; film_id < 1000; film_id++)
        {
            Join(graph, film_id, film_id + 1);
        }

        Stopwatch timer = Stopwatch.StartNew();
        int[] visited = graph.BFS(1);
        int[] path = graph.ShortestPath(1, 1000);
        timer.Stop();

        Assert.AreEqual(1000, visited.Length);
        Assert.AreEqual(1000, path.Length);
        Assert.AreEqual(1, path[0]);
        Assert.AreEqual(1000, path[999]);
        Assert.IsTrue(timer.ElapsedMilliseconds < 1000, timer.ElapsedMilliseconds + " ms");
    }
}
