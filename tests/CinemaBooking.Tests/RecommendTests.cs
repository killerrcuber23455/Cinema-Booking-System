// card 486: tests for the film graph builder and the recommender, written before the code (owner: akilesh)
// rules are in docs/design/recommender.md. These tests stay red until FilmGraph.Build and RecommendService are written
// and until the real Graph (card 496) is in the branch.
//
// the small data set used by most tests (id, genre, age rating):
//   1 Action 0    2 Action 0    3 Drama 0    4 Drama 0    5 Comedy 15    6 Horror 18    7 Comedy 0
// members booked:  member A [1, 3]    member B [3, 5]
// edges:  booked together 1-3 (1), 3-5 (1)      same genre 1-2 (3), 3-4 (3), 5-7 (3)      film 6 has none
// distance from film 1:  3 is 1, 5 is 2, 2 is 3, 4 is 4 (through 3), 7 is 5 (through 3 and 5), 6 cannot be reached
// so there are no ties and the answer for film 1 is 3, 5, 2, 4, 7
using CinemaBooking.DataStructures;
using CinemaBooking.Models;
using CinemaBooking.Services;

namespace CinemaBooking.Tests;

[TestClass]
public class RecommendTests
{
    private const int ALL_RATINGS = 18;

    private static Film MakeFilm(int id, string genre, int rating)
    {
        return new Film(id, "Film " + id, genre, 2000, 100, rating, "test film", "");
    }

    private static Film[] SmallCatalogue()
    {
        return new Film[]
        {
            MakeFilm(1, "Action", 0), MakeFilm(2, "Action", 0), MakeFilm(3, "Drama", 0), MakeFilm(4, "Drama", 0),
            MakeFilm(5, "Comedy", 15), MakeFilm(6, "Horror", 18), MakeFilm(7, "Comedy", 0)
        };
    }

    private static int[][] SmallBookings()
    {
        return new int[][] { new int[] { 1, 3 }, new int[] { 3, 5 } };
    }

    private static RecommendService MakeService(Film[] films, int[][]? bookings)
    {
        HashTable<int, Film> table = new HashTable<int, Film>();
        for (int index = 0; index < films.Length; index++)
        {
            table.Add(films[index].Id, films[index]);
        }
        return new RecommendService(FilmGraph.Build(films, bookings!), new FilmService(table));
    }

    private static RecommendService SmallService()
    {
        return MakeService(SmallCatalogue(), SmallBookings());
    }

    // ---------- FilmGraph.Build ----------

    // BUILD-01: a film nobody booked and with its own genre is still a vertex
    [TestMethod]
    public void Build_FilmWithNoEdges_IsStillAVertex()
    {
        Graph graph = FilmGraph.Build(SmallCatalogue(), SmallBookings());

        CollectionAssert.AreEqual(new int[] { 6 }, graph.BFS(6));
        Assert.AreEqual(0, graph.GetNeighbours(6).Length);
    }

    // BUILD-02: same genre only gives an edge, and the case of the genre does not matter
    [TestMethod]
    public void Build_SameGenreWithDifferentCase_IsConnected()
    {
        Film[] films = { MakeFilm(1, "Action", 0), MakeFilm(2, "action", 0) };

        Graph graph = FilmGraph.Build(films, new int[0][]);

        CollectionAssert.AreEqual(new int[] { 1, 2 }, graph.ShortestPath(1, 2));
    }

    // BUILD-03: the genre edge weighs 3, so two bookings (1 + 1) are a shorter way than the genre edge
    [TestMethod]
    public void Build_GenreEdgeWeighsMoreThanTwoBookingEdges()
    {
        Film[] films = { MakeFilm(1, "Action", 0), MakeFilm(2, "Action", 0), MakeFilm(3, "Drama", 0) };
        int[][] bookings = { new int[] { 1, 3 }, new int[] { 3, 2 } };

        Graph graph = FilmGraph.Build(films, bookings);

        CollectionAssert.AreEqual(new int[] { 1, 3, 2 }, graph.ShortestPath(1, 2));
    }

    // BUILD-04: films 1 and 2 are booked together and have the same genre. The edge keeps weight 1.
    // If it had weight 3 the way through film 3 (1 + 1) would win
    [TestMethod]
    public void Build_BookedTogetherAndSameGenre_KeepsWeightOne()
    {
        Film[] films = { MakeFilm(1, "Action", 0), MakeFilm(2, "Action", 0), MakeFilm(3, "Drama", 0) };
        int[][] bookings = { new int[] { 1, 2 }, new int[] { 1, 3 }, new int[] { 3, 2 } };

        Graph graph = FilmGraph.Build(films, bookings);

        CollectionAssert.AreEqual(new int[] { 1, 2 }, graph.ShortestPath(1, 2));
    }

    // BUILD-05: a film id that is not in the catalogue is ignored
    [TestMethod]
    public void Build_UnknownBookedId_IsIgnored()
    {
        Graph graph = FilmGraph.Build(SmallCatalogue(), new int[][] { new int[] { 1, 99 } });

        Assert.AreEqual(0, graph.BFS(99).Length);
        Assert.AreEqual(0, graph.ShortestPath(1, 99).Length);
    }

    // BUILD-06: the same film twice in one member's list does not make an edge to itself or a second edge
    [TestMethod]
    public void Build_RepeatedBookedFilm_GivesOneEdge()
    {
        Film[] films = { MakeFilm(1, "Action", 0), MakeFilm(3, "Drama", 0) };

        Graph graph = FilmGraph.Build(films, new int[][] { new int[] { 1, 1, 3, 3 } });

        CollectionAssert.AreEqual(new int[] { 3 }, graph.GetNeighbours(1));
        CollectionAssert.AreEqual(new int[] { 1 }, graph.GetNeighbours(3));
    }

    // BUILD-07: no films, or null, gives an empty graph and no exception
    [TestMethod]
    public void Build_NoFilms_GivesAnEmptyGraph()
    {
        Assert.AreEqual(0, FilmGraph.Build(new Film[0], new int[0][]).BFS(1).Length);
        Assert.AreEqual(0, FilmGraph.Build(null!, null!).BFS(1).Length);
    }

    // BUILD-08: no bookings (null or empty) still gives the genre edges
    [TestMethod]
    public void Build_NoBookings_StillHasGenreEdges()
    {
        Graph from_null = FilmGraph.Build(SmallCatalogue(), null!);
        Graph from_empty = FilmGraph.Build(SmallCatalogue(), new int[0][]);

        CollectionAssert.AreEqual(new int[] { 1, 2 }, from_null.ShortestPath(1, 2));
        CollectionAssert.AreEqual(new int[] { 1, 2 }, from_empty.ShortestPath(1, 2));
    }

    // ---------- RecommendService.ForFilm ----------

    // REC-01: the card's example, known data gives the expected 3 films, nearest first
    [TestMethod]
    public void ForFilm_KnownData_GivesTheThreeNearestFilms()
    {
        int[] result = SmallService().ForFilm(1, ALL_RATINGS);

        CollectionAssert.AreEqual(new int[] { 3, 5, 2 }, result);
    }

    // REC-02: count is the most it gives
    [TestMethod]
    public void ForFilm_CountTwo_GivesTwo()
    {
        CollectionAssert.AreEqual(new int[] { 3, 5 }, SmallService().ForFilm(1, ALL_RATINGS, 2));
    }

    // REC-03: when there are fewer reachable films than count, it gives fewer and never pads.
    // film 6 cannot be reached, film 1 is the start
    [TestMethod]
    public void ForFilm_CountBiggerThanWhatIsReachable_GivesOnlyWhatIsReachable()
    {
        CollectionAssert.AreEqual(new int[] { 3, 5, 2, 4, 7 }, SmallService().ForFilm(1, ALL_RATINGS, 50));
    }

    // REC-04: never the film itself
    [TestMethod]
    public void ForFilm_NeverContainsTheStartingFilm()
    {
        int[] result = SmallService().ForFilm(3, ALL_RATINGS, 50);

        Assert.IsFalse(Array.IndexOf(result, 3) >= 0);
        Assert.AreEqual(5, result.Length);
    }

    // REC-05: a film above the age limit is left out and the next one takes its place.
    // film 5 is rated 15, so with a limit of 12 the answer is 3, 2, 4
    [TestMethod]
    public void ForFilm_FilmAboveTheAgeLimit_IsLeftOut()
    {
        CollectionAssert.AreEqual(new int[] { 3, 2, 4 }, SmallService().ForFilm(1, 12));
    }

    // REC-06: a film rated exactly the limit is allowed
    [TestMethod]
    public void ForFilm_FilmRatedExactlyTheLimit_IsAllowed()
    {
        CollectionAssert.AreEqual(new int[] { 3, 5, 2 }, SmallService().ForFilm(1, 15));
    }

    // REC-07: a limit of 0 is all ages. Only films rated 0 come back
    [TestMethod]
    public void ForFilm_LimitZero_GivesOnlyAllAgesFilms()
    {
        CollectionAssert.AreEqual(new int[] { 3, 2, 4, 7 }, SmallService().ForFilm(1, 0, 10));
    }

    // REC-08: a film with no edges has nothing near it
    [TestMethod]
    public void ForFilm_FilmWithNoEdges_GivesAnEmptyArray()
    {
        int[] result = SmallService().ForFilm(6, ALL_RATINGS);

        Assert.IsNotNull(result);
        Assert.AreEqual(0, result.Length);
    }

    // REC-09: an unknown film, a count of 0 or less, never null and never an exception
    [TestMethod]
    [DataRow(99, 3)]
    [DataRow(1, 0)]
    [DataRow(1, -1)]
    [DataRow(-5, 3)]
    public void ForFilm_UnknownFilmOrBadCount_GivesAnEmptyArray(int film_id, int count)
    {
        int[] result = SmallService().ForFilm(film_id, ALL_RATINGS, count);

        Assert.IsNotNull(result);
        Assert.AreEqual(0, result.Length);
    }

    // REC-10: no data at all
    [TestMethod]
    public void ForFilm_EmptyCatalogue_GivesAnEmptyArray()
    {
        int[] result = MakeService(new Film[0], null).ForFilm(1, ALL_RATINGS);

        Assert.IsNotNull(result);
        Assert.AreEqual(0, result.Length);
    }

    // REC-11: the default count is 3
    [TestMethod]
    public void ForFilm_NoCountGiven_UsesThree()
    {
        Assert.AreEqual(3, RecommendService.DefaultCount);
        Assert.AreEqual(3, SmallService().ForFilm(1, ALL_RATINGS).Length);
    }

    // REC-12: two films at the same distance, the lower film id comes first.
    // films 10, 20 and 30 all have their own genre. Film 10 is booked with 30 and with 20, both weight 1
    [TestMethod]
    public void ForFilm_TwoFilmsAtTheSameDistance_LowerIdFirst()
    {
        Film[] films = { MakeFilm(10, "Action", 0), MakeFilm(20, "Drama", 0), MakeFilm(30, "Comedy", 0) };
        int[][] bookings = { new int[] { 10, 30 }, new int[] { 10, 20 } };

        CollectionAssert.AreEqual(new int[] { 20, 30 }, MakeService(films, bookings).ForFilm(10, ALL_RATINGS, 2));
    }

    // ---------- RecommendService.ForMember ----------

    // REC-20: one booked film gives the same answer as ForFilm for that film
    [TestMethod]
    public void ForMember_OneBookedFilm_SameAsForFilm()
    {
        RecommendService service = SmallService();

        CollectionAssert.AreEqual(service.ForFilm(1, ALL_RATINGS), service.ForMember(new int[] { 1 }, ALL_RATINGS));
    }

    // REC-21: films already booked are never given. Booked 1 and 4: from 1 the distances are 3 (1), 5 (2), 2 (3), 7 (5)
    [TestMethod]
    public void ForMember_NeverGivesAnAlreadyBookedFilm()
    {
        int[] result = SmallService().ForMember(new int[] { 1, 4 }, ALL_RATINGS, 10);

        CollectionAssert.AreEqual(new int[] { 3, 5, 2, 7 }, result);
    }

    // REC-22: a film reached from two booked films counts with the smaller distance.
    // booked 1 and 7: film 5 is 2 from film 1 and 3 from film 7, so it counts 2 and comes before film 2 (3)
    [TestMethod]
    public void ForMember_FilmReachedTwice_CountsWithTheSmallerDistance()
    {
        int[] result = SmallService().ForMember(new int[] { 1, 7 }, ALL_RATINGS, 4);

        CollectionAssert.AreEqual(new int[] { 3, 5, 2, 4 }, result);
    }

    // REC-23: the age limit applies here as well
    [TestMethod]
    public void ForMember_FilmAboveTheAgeLimit_IsLeftOut()
    {
        int[] result = SmallService().ForMember(new int[] { 1 }, 12);

        CollectionAssert.AreEqual(new int[] { 3, 2, 4 }, result);
    }

    // REC-24: the same film booked twice makes no difference
    [TestMethod]
    public void ForMember_RepeatedBookedFilm_SameAsOnce()
    {
        RecommendService service = SmallService();

        CollectionAssert.AreEqual(service.ForMember(new int[] { 1 }, ALL_RATINGS),
            service.ForMember(new int[] { 1, 1, 1 }, ALL_RATINGS));
    }

    // REC-25: no bookings, null, a count of 0 or less, or only a film that does not exist: empty array
    [TestMethod]
    public void ForMember_NothingToStartFrom_GivesAnEmptyArray()
    {
        RecommendService service = SmallService();

        Assert.AreEqual(0, service.ForMember(new int[0], ALL_RATINGS).Length);
        Assert.AreEqual(0, service.ForMember(null!, ALL_RATINGS).Length);
        Assert.AreEqual(0, service.ForMember(new int[] { 1 }, ALL_RATINGS, 0).Length);
        Assert.AreEqual(0, service.ForMember(new int[] { 1 }, ALL_RATINGS, -3).Length);
        Assert.AreEqual(0, service.ForMember(new int[] { 99 }, ALL_RATINGS).Length);
    }

    // REC-26: a member who booked every film that can be reached gets nothing, not an error
    [TestMethod]
    public void ForMember_BookedEverythingReachable_GivesAnEmptyArray()
    {
        int[] result = SmallService().ForMember(new int[] { 1, 2, 3, 4, 5, 7 }, ALL_RATINGS, 10);

        Assert.IsNotNull(result);
        Assert.AreEqual(0, result.Length);
    }
}
