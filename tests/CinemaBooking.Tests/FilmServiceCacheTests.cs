// tests that the sorted film array and the genre list are kept until the films change, card 476 F18 (owner: kushal)
using CinemaBooking.DataStructures;
using CinemaBooking.Models;
using CinemaBooking.Services;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CinemaBooking.Tests
{
    [TestClass]
    public class FilmServiceCacheTests
    {
        // three films with three genres: Drama, Comedy and Action
        private FilmService MakeService()
        {
            HashTable<int, Film> table = new HashTable<int, Film>();
            table.Add(1, new Film(1, "Alpha", "Drama", 2020, 100, 12, "first", "a.jpg"));
            table.Add(2, new Film(2, "Beta", "Comedy", 2021, 110, 15, "second", "b.jpg"));
            table.Add(3, new Film(3, "Gamma", "Action", 2022, 120, 18, "third", "c.jpg"));

            return new FilmService(table);
        }

        private bool HasGenre(string[] genres, string genre)
        {
            for (int i = 0; i < genres.Length; i++)
            {
                if (genres[i] == genre)
                {
                    return true;
                }
            }

            return false;
        }

        [TestMethod]
        public void ListGenres_CalledTwice_BuildsTheListOnce()
        {
            FilmService service = MakeService();

            service.ListGenres();
            string[] genres = service.ListGenres();

            Assert.HasCount(3, genres);
            Assert.AreEqual(1, service.GenreListBuildCount);
        }

        [TestMethod]
        public void ListGenres_AfterAddFilm_BuildsAgainAndShowsTheNewGenre()
        {
            FilmService service = MakeService();
            service.ListGenres();

            service.AddFilm(new Film(4, "Delta", "Horror", 2020, 100, 12, "fourth", "d.jpg"), Role.Admin, out _);
            string[] genres = service.ListGenres();

            Assert.IsTrue(HasGenre(genres, "Horror"));
            Assert.AreEqual(2, service.GenreListBuildCount);
        }

        [TestMethod]
        public void ListGenres_AfterRemoveFilm_BuildsAgainAndDropsTheGenre()
        {
            FilmService service = MakeService();
            service.ListGenres();

            service.RemoveFilm(2, Role.Admin, out _);
            string[] genres = service.ListGenres();

            Assert.IsFalse(HasGenre(genres, "Comedy"));
            Assert.AreEqual(2, service.GenreListBuildCount);
        }
        [TestMethod]
        public void ListGenres_AfterEditFilm_BuildsAgainAndShowsTheChangedGenre()
        {
            FilmService service = MakeService();
            service.ListGenres();

            FilmEditor.Update(service, new Film(2, "Beta", "Thriller", 2021, 110, 15, "second", "b.jpg"), Role.Admin, out _);
            string[] genres = service.ListGenres();

            // the number of films is the same, so only the clearing on edit can make this pass
            Assert.IsTrue(HasGenre(genres, "Thriller"));
            Assert.IsFalse(HasGenre(genres, "Comedy"));
            Assert.AreEqual(2, service.GenreListBuildCount);
        }

        [TestMethod]
        public void ListGenres_ChangingTheReturnedArray_DoesNotChangeTheNextAnswer()
        {
            FilmService service = MakeService();

            string[] first = service.ListGenres();
            first[0] = "Changed by the caller";
            string[] second = service.ListGenres();

            Assert.IsFalse(HasGenre(second, "Changed by the caller"));
        }

        [TestMethod]
        public void FindByExactTitle_AfterAddFilm_BuildsTheSortedCopyAgain()
        {
            FilmService service = MakeService();
            service.FindByExactTitle("Beta");

            service.AddFilm(new Film(4, "Delta", "Horror", 2020, 100, 12, "fourth", "d.jpg"), Role.Admin, out _);

            Assert.IsNotNull(service.FindByExactTitle("Delta"));
            Assert.AreEqual(2, service.SortedCopyBuildCount);
        }

        [TestMethod]
        public void FindByExactTitle_AfterRemoveFilm_BuildsTheSortedCopyAgain()
        {
            FilmService service = MakeService();
            service.FindByExactTitle("Beta");

            service.RemoveFilm(2, Role.Admin, out _);

            Assert.IsNull(service.FindByExactTitle("Beta"));
            Assert.AreEqual(2, service.SortedCopyBuildCount);
        }

        [TestMethod]
        public void FindByExactTitle_AfterEditFilm_FindsTheNewTitleOnly()
        {
            FilmService service = MakeService();
            service.FindByExactTitle("Beta");

            FilmEditor.Update(service, new Film(2, "Zeta", "Comedy", 2021, 110, 15, "second", "b.jpg"), Role.Admin, out _);

            // the number of films is the same, so only the clearing on edit can make this pass
            Assert.IsNull(service.FindByExactTitle("Beta"));
            Assert.IsNotNull(service.FindByExactTitle("Zeta"));
            Assert.AreEqual(2, service.SortedCopyBuildCount);
        }
    }
}