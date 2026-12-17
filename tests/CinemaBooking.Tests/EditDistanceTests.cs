// tests for edit distance and the film search that copes with spelling mistakes, card 516 (owner: irwin)
// written before the code, so they fail first (red) and pass after (green)
using CinemaBooking.Algorithms;
using CinemaBooking.DataStructures;
using CinemaBooking.Models;
using CinemaBooking.Services;

namespace CinemaBooking.Tests;

[TestClass]
public class EditDistanceTests
{
    // a few films, some with names that people often type wrongly
    private static FilmService MakeService()
    {
        HashTable<int, Film> films = new HashTable<int, Film>();
        films.Add(1, new Film(1, "Interstellar", "Sci-Fi", 2014, 169, 12, "Explorers travel through a wormhole", "interstellar.jpg"));
        films.Add(2, new Film(2, "Avengers: Endgame", "Action", 2019, 181, 12, "The heroes try to undo the snap", "endgame.jpg"));
        films.Add(3, new Film(3, "Power Rangers", "Action", 2017, 124, 12, "Five teenagers become heroes", "rangers.jpg"));
        films.Add(4, new Film(4, "Jaws", "Thriller", 1975, 124, 12, "A shark attacks a beach town", "jaws.jpg"));
        films.Add(5, new Film(5, "Paws", "Family", 2020, 90, 0, "A puppy finds its way home", "paws.jpg"));
        return new FilmService(films);
    }

    // ED-01: the textbook example, kitten to sitting is 3 (k to s, e to i, add g)
    [TestMethod]
    public void EditDistance_KittenToSitting_IsThree()
    {
        Assert.AreEqual(3, SearchHelper.EditDistance("kitten", "sitting"));
    }

    // ED-02: an empty word is as far as the other word is long
    [TestMethod]
    public void EditDistance_EmptyWord_IsTheLengthOfTheOther()
    {
        Assert.AreEqual(4, SearchHelper.EditDistance("", "film"));
        Assert.AreEqual(4, SearchHelper.EditDistance("film", ""));
        Assert.AreEqual(0, SearchHelper.EditDistance("", ""));
    }

    // ED-03: the same word needs no change
    [TestMethod]
    public void EditDistance_SameWord_IsZero()
    {
        Assert.AreEqual(0, SearchHelper.EditDistance("interstellar", "interstellar"));
    }

    // ED-04: "intersteller" finds Interstellar (1 letter wrong)
    [TestMethod]
    public void SearchByTitle_Intersteller_FindsInterstellar()
    {
        Film[] found = MakeService().SearchByTitle("intersteller");

        Assert.AreEqual(1, found.Length);
        Assert.AreEqual("Interstellar", found[0].Title);
    }

    // ED-05: a word far from every title finds nothing
    [TestMethod]
    public void SearchByTitle_FarFromEveryTitle_FindsNothing()
    {
        Assert.AreEqual(0, MakeService().SearchByTitle("qwertyuiop").Length);
    }

    // ED-06: an exact match still comes first, and a close title is not mixed in (Paws is 1 change from Jaws)
    [TestMethod]
    public void SearchByTitle_ExactMatch_StillComesFirst()
    {
        Film[] found = MakeService().SearchByTitle("jaws");

        Assert.AreEqual(1, found.Length);
        Assert.AreEqual("Jaws", found[0].Title);
    }

    // ED-07: the closest title comes first: "avangers" is 1 change from the word Avengers and 2 from Rangers
    [TestMethod]
    public void SearchByTitle_Avangers_ClosestTitleFirst()
    {
        Film[] found = MakeService().SearchByTitle("avangers");

        Assert.AreEqual(2, found.Length);
        Assert.AreEqual("Avengers: Endgame", found[0].Title);
        Assert.AreEqual("Power Rangers", found[1].Title);
    }

    // ED-08: the website and the agent search through Search with a genre too, so it uses the closest titles as well
    [TestMethod]
    public void Search_TypoWithGenre_FindsTheFilmInThatGenre()
    {
        Film[] found = MakeService().Search("intersteller", "Sci-Fi");

        Assert.AreEqual(1, found.Length);
        Assert.AreEqual("Interstellar", found[0].Title);
    }
}
