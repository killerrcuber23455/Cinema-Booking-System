// tests for FilmService.SearchByTitlePrefix: the same films as a plain linear starts-with search, and far fewer
// title comparisons than checking every film (card 477, owner: shankar)
using CinemaBooking.DataStructures;
using CinemaBooking.Models;
using CinemaBooking.Services;

namespace CinemaBooking.Tests;

[TestClass]
public class FilmServicePrefixSearchTests
{
    // the same seed gives the same random films every time
    private const int SEED = 477;

    // letters in each random title, and letters in the prefix we search for
    private const int TITLE_LENGTH = 8;
    private const int PREFIX_LENGTH = 4;

    //helpers
    private static Film MakeFilm(int id, string title)
    {
        return new Film(id, title, "Drama", 2020, 100, 12, "a test film", "");
    }

    // 13 films: titles that share a start, the same word in different cases, and a title shorter than some prefixes
    private static HashTable<int, Film> MakeTable()
    {
        HashTable<int, Film> table = new HashTable<int, Film>();
        table.Add(1, MakeFilm(1, "Alien"));
        table.Add(2, MakeFilm(2, "Aliens"));
        table.Add(3, MakeFilm(3, "Alien Resurrection"));
        table.Add(4, MakeFilm(4, "alien 3"));
        table.Add(5, MakeFilm(5, "Aladdin"));
        table.Add(6, MakeFilm(6, "Avatar"));
        table.Add(7, MakeFilm(7, "Batman"));
        table.Add(8, MakeFilm(8, "Batman Begins"));
        table.Add(9, MakeFilm(9, "BATMAN RETURNS"));
        table.Add(10, MakeFilm(10, "The Dark Knight"));
        table.Add(11, MakeFilm(11, "Up"));
        table.Add(12, MakeFilm(12, "Upgrade"));
        table.Add(13, MakeFilm(13, "Al"));
        return table;
    }

    // n films with random lowercase titles of TITLE_LENGTH letters
    private static Film[] MakeRandomFilms(int how_many)
    {
        Random random = new Random(SEED);
        Film[] films = new Film[how_many];

        for (int index = 0; index < how_many; index++)
        {
            char[] letters = new char[TITLE_LENGTH];
            for (int letter = 0; letter < TITLE_LENGTH; letter++)
            {
                letters[letter] = (char)('a' + random.Next(26));
            }
            films[index] = MakeFilm(index + 1, new string(letters));
        }
        return films;
    }

    // the simple search we compare with: look at every film and keep the ones whose title starts with the text
    private static Film[] LinearPrefixSearch(Film[] films, string text)
    {
        int match_count = 0;

        for (int index = 0; index < films.Length; index++)
        {
            if (films[index].Title.StartsWith(text, StringComparison.OrdinalIgnoreCase))
            {
                match_count++;
            }
        }

        Film[] matches = new Film[match_count];
        int next_match = 0;

        for (int index = 0; index < films.Length; index++)
        {
            if (films[index].Title.StartsWith(text, StringComparison.OrdinalIgnoreCase))
            {
                matches[next_match] = films[index];
                next_match++;
            }
        }

        return matches;
    }

    // true when both arrays hold the same films (by id), in any order
    private static bool HasSameFilms(Film[] expected, Film[] actual)
    {
        if (expected.Length != actual.Length)
        {
            return false;
        }

        for (int expected_index = 0; expected_index < expected.Length; expected_index++)
        {
            bool is_found = false;

            for (int actual_index = 0; actual_index < actual.Length; actual_index++)
            {
                if (actual[actual_index].Id == expected[expected_index].Id)
                {
                    is_found = true;
                }
            }

            if (!is_found)
            {
                return false;
            }
        }

        return true;
    }

    // the ids in the order they come, for example "1,4,3,2"
    private static string IdList(Film[] films)
    {
        string ids = "";

        for (int index = 0; index < films.Length; index++)
        {
            if (index > 0)
            {
                ids += ",";
            }

            ids += films[index].Id;
        }

        return ids;
    }

    // runs both searches on the test films and checks they found the same films
    private static void AssertSameAsLinear(string text)
    {
        HashTable<int, Film> table = MakeTable();
        FilmService service = new FilmService(table);

        Film[] expected = LinearPrefixSearch(table.ListAll(), text);
        Film[] actual = service.SearchByTitlePrefix(text);

        Assert.IsTrue(HasSameFilms(expected, actual),
            "text \"" + text + "\": linear search found " + expected.Length + " films, prefix search found " + actual.Length);
    }

    // same results as the linear prefix search
    [TestMethod]
    public void SearchByTitlePrefix_EmptyText_ReturnsEveryFilm()
    {
        AssertSameAsLinear("");
    }

    [TestMethod]
    public void SearchByTitlePrefix_NullText_ReturnsEveryFilm()
    {
        FilmService service = new FilmService(MakeTable());

        Film[] result = service.SearchByTitlePrefix(null!);

        Assert.AreEqual(13, result.Length);
    }

    // "0" sorts before every title, "Cat" falls between two titles, "Zorro" sorts after every title
    [TestMethod]
    [DataRow("0")]
    [DataRow("Cat")]
    [DataRow("Zorro")]
    public void SearchByTitlePrefix_NoMatch_ReturnsNothing(string text)
    {
        FilmService service = new FilmService(MakeTable());

        Film[] result = service.SearchByTitlePrefix(text);

        Assert.AreEqual(0, result.Length);
    }

    [TestMethod]
    [DataRow("ALIEN")]
    [DataRow("alien")]
    [DataRow("aLiEn")]
    public void SearchByTitlePrefix_DifferentCase_FindsTheSameFilms(string text)
    {
        AssertSameAsLinear(text);
    }

    [TestMethod]
    [DataRow("Al")]
    [DataRow("Ali")]
    [DataRow("Alien")]
    [DataRow("Batman")]
    [DataRow("B")]
    [DataRow("Up")]
    public void SearchByTitlePrefix_TitlesThatShareAStart_SameAsLinearSearch(string text)
    {
        AssertSameAsLinear(text);
    }

    // a word in the middle of a title is not a prefix. the films page keeps using SearchByTitle for that
    [TestMethod]
    public void SearchByTitlePrefix_WordInTheMiddle_IsNotFound()
    {
        FilmService service = new FilmService(MakeTable());

        Film[] result = service.SearchByTitlePrefix("knight");

        Assert.AreEqual(0, result.Length);
    }

    [TestMethod]
    public void SearchByTitle_WordInTheMiddle_StillFindsTheFilm()
    {
        FilmService service = new FilmService(MakeTable());

        Film[] result = service.SearchByTitle("knight");

        Assert.AreEqual(1, result.Length);
    }

    [TestMethod]
    public void SearchByTitlePrefix_Alien_ReturnsTitlesInTitleOrder()
    {
        FilmService service = new FilmService(MakeTable());

        Film[] result = service.SearchByTitlePrefix("Alien");

        // Alien, alien 3, Alien Resurrection, Aliens
        Assert.AreEqual("1,4,3,2", IdList(result));
    }

    // the sorted copy is reused and follows add and remove

    [TestMethod]
    public void SearchByTitlePrefix_AfterAddFilm_FindsTheNewFilm()
    {
        FilmService service = new FilmService(MakeTable());
        service.SearchByTitlePrefix("Alien");

        service.AddFilm(MakeFilm(20, "Alien Nation"), Role.Admin, out _);
        Film[] result = service.SearchByTitlePrefix("Alien");

        Assert.AreEqual(5, result.Length);
    }

    [TestMethod]
    public void SearchByTitlePrefix_AfterRemoveFilm_NoLongerFindsIt()
    {
        FilmService service = new FilmService(MakeTable());
        service.SearchByTitlePrefix("Alien");

        service.RemoveFilm(2, Role.Admin, out _);
        Film[] result = service.SearchByTitlePrefix("Alien");

        Assert.AreEqual(3, result.Length);
    }

    [TestMethod]
    public void SearchByTitlePrefix_TwoSearches_BuildsTheSortedCopyOnce()
    {
        FilmService service = new FilmService(MakeTable());

        service.SearchByTitlePrefix("Alien");
        service.SearchByTitlePrefix("Batman");

        Assert.AreEqual(1, service.SortedCopyBuildCount);
    }

    // the number: how many titles are compared

    // max_search_steps is log2(how_many + 1) rounded up: the most steps the binary search needs to find the first match
    // after that we check one title for each match and one more to see the prefix has stopped matching
    // the sort is not counted here: it is paid once and reused
    [TestMethod]
    [DataRow(1000, 10)]
    [DataRow(10000, 14)]
    public void SearchByTitlePrefix_ManyFilms_ComparesAboutLogNTitles(int how_many, int max_search_steps)
    {
        Film[] films = MakeRandomFilms(how_many);
        HashTable<int, Film> table = new HashTable<int, Film>();

        for (int index = 0; index < films.Length; index++)
        {
            table.Add(films[index].Id, films[index]);
        }

        FilmService service = new FilmService(table);
        string prefix = films[how_many / 2].Title.Substring(0, PREFIX_LENGTH);
        int match_count = LinearPrefixSearch(films, prefix).Length;

        service.SearchByTitlePrefix(prefix);

        int max_comparisons = max_search_steps + match_count + 1;
        Assert.IsTrue(service.LastPrefixComparisons <= max_comparisons,
            "compared " + service.LastPrefixComparisons + " of " + how_many + " titles, expected at most " + max_comparisons);
    }
}