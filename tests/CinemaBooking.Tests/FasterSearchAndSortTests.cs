// tests for card 467: a faster title and genre search, and a merge sort with one helper array (owner: shankar)
// written before the code, so the three memory tests fail first (red) and pass after (green)
// the other tests check that the answers stay exactly the same as before
using CinemaBooking.Algorithms;
using CinemaBooking.DataStructures;
using CinemaBooking.Models;
using CinemaBooking.Services;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Globalization;

namespace CinemaBooking.Tests
{
    [TestClass]
    public class FasterSearchAndSortTests
    {
        private const int FILMS_FOR_SEARCH_MEMORY = 2000;
        private const int FILMS_FOR_SORT_MEMORY = 5000;
        private const int BYTES_PER_REFERENCE = 8;
        private const int ARRAYS_ALLOWED = 4;
        private const long MAX_EXTRA_SEARCH_BYTES = 10000;

        private static readonly int[] RATINGS = { 12, 15, 18 };
        private static readonly string[] DUPLICATE_TITLES = { "alpha", "Alpha", "bravo", "BRAVO", "Charlie" };
        private static readonly string[] SORT_KEYS = { "title", "year", "rating" };

        // helpers
        public static Film[] MakeRandomFilms(int count, int seed)
        {
            Random random = new Random(seed);
            Film[] films = new Film[count];
            for (int index = 0; index < count; index++)
            {
                char[] letters = new char[8];

                for (int letter_index = 0; letter_index < letters.Length; letter_index++)
                {
                    letters[letter_index] = (char)('a' + random.Next(26));
                }

                films[index] = new Film(index + 1, new string(letters), "Drama", 1990 + random.Next(30), 100,
                    RATINGS[random.Next(RATINGS.Length)], "a film", "");
            }

            return films;
        }

        // only 5 titles (two of them equal when the case is ignored), 3 years and 3 ratings, so many keys are equal
        private static Film[] MakeDuplicateFilms(int count, int seed)
        {
            Random random = new Random(seed);
            Film[] films = new Film[count];

            for (int index = 0; index < count; index++)
            {
                films[index] = new Film(index + 1, DUPLICATE_TITLES[random.Next(DUPLICATE_TITLES.Length)], "Drama",
                    2000 + random.Next(3), 100, RATINGS[random.Next(RATINGS.Length)], "a film", "");
            }

            return films;
        }

        private static int CompareBy(Film film_a, Film film_b, string sort_by)
        {
            if (sort_by == "year")
            {
                return film_a.Year.CompareTo(film_b.Year);
            }

            if (sort_by == "rating")
            {
                return film_a.AgeRating.CompareTo(film_b.AgeRating);
            }

            return string.Compare(film_a.Title, film_b.Title, StringComparison.OrdinalIgnoreCase);
        }

        // the slow and simple way to sort, only here to say what the right answer is.
        // it moves a film back only while the one before it is strictly bigger, so it is stable
        private static Film[] ReferenceSort(Film[] films, string sort_by)
        {
            Film[] sorted = new Film[films.Length];

            for (int index = 0; index < films.Length; index++)
            {
                sorted[index] = films[index];
            }

            for (int index = 1; index < sorted.Length; index++)
            {
                Film current = sorted[index];
                int back = index - 1;

                while (back >= 0 && CompareBy(sorted[back], current, sort_by) > 0)
                {
                    sorted[back + 1] = sorted[back];
                    back--;
                }

                sorted[back + 1] = current;
            }

            return sorted;
        }

        private static void AssertSameOrder(Film[] films, string sort_by, string shape)
        {
            Film[] expected = ReferenceSort(films, sort_by);
            Film[] actual = SortHelper.MergeSort(films, sort_by);

            Assert.AreEqual(expected.Length, actual.Length, shape);

            for (int index = 0; index < expected.Length; index++)
            {
                Assert.AreEqual(expected[index].Id, actual[index].Id, sort_by + ", " + shape + ", at " + index);
            }
        }

        // the bytes one call asks .NET for. the first call is a warm up: it loads and compiles code, and that is not what we measure
        private static long BytesUsedBy(Action work)
        {
            work();
            long before = GC.GetAllocatedBytesForCurrentThread();
            work();
            return GC.GetAllocatedBytesForCurrentThread() - before;
        }

        // capital letters on purpose: ToLower makes a new string for a title that has one
        private static HashTable<int, Film> MakeCapitalFilms(int count)
        {
            HashTable<int, Film> films = new HashTable<int, Film>();

            for (int index = 1; index <= count; index++)
            {
                films.Add(index, new Film(index, "Film " + index, "Thriller", 2000, 100, 12, "a film", ""));
            }

            return films;
        }

        private static FilmService MakeService()
        {
            HashTable<int, Film> films = new HashTable<int, Film>();
            films.Add(1, new Film(1, "Jaws", "Thriller", 1975, 124, 12, "a film", ""));
            films.Add(2, new Film(2, "Heat", "Action", 1995, 170, 12, "a film", ""));
            films.Add(3, new Film(3, "Alien", "Horror", 1979, 117, 18, "a film", ""));

            return new FilmService(films);
        }

        // merge sort: the answers stay the same (guards)
        [TestMethod]
        [DataRow("title")]
        [DataRow("year")]
        [DataRow("rating")]
        public void MergeSort_GivesTheSameOrderAsAStableReference(string sort_by)
        {
            for (int count = 0; count <= 20; count++)
            {
                AssertSameOrder(MakeRandomFilms(count, 100 + count), sort_by, "small " + count);
                AssertSameOrder(MakeDuplicateFilms(count, 200 + count), sort_by, "small with duplicates " + count);
            }

            AssertSameOrder(MakeRandomFilms(2000, 467), sort_by, "large");
            AssertSameOrder(MakeDuplicateFilms(300, 468), sort_by, "many duplicates");
        }

        [TestMethod]
        public void MergeSort_EqualKeys_KeepTheirOrder()
        {
            Film[] films = new Film[10];

            for (int index = 0; index < films.Length; index++)
            {
                films[index] = new Film(index + 1, "Same", "Drama", 2000, 100, 12, "a film", "");
            }

            for (int key_index = 0; key_index < SORT_KEYS.Length; key_index++)
            {
                Film[] sorted = SortHelper.MergeSort(films, SORT_KEYS[key_index]);

                for (int index = 0; index < sorted.Length; index++)
                {
                    Assert.AreEqual(index + 1, sorted[index].Id, SORT_KEYS[key_index]);
                }
            }
        }

        [TestMethod]
        public void MergeSort_LeavesTheOriginalArrayAlone()
        {
            Film[] films = MakeRandomFilms(50, 7);
            int[] ids_before = new int[films.Length];

            for (int index = 0; index < films.Length; index++)
            {
                ids_before[index] = films[index].Id;
            }

            Film[] sorted = SortHelper.MergeSort(films, "title");

            Assert.AreNotSame(films, sorted);

            for (int index = 0; index < films.Length; index++)
            {
                Assert.AreEqual(ids_before[index], films[index].Id, "the original changed at " + index);
            }
        }

        // merge sort: one helper array (red)

        // the old sort made new arrays at every split, about n log n references. one copy and one helper array
        // are 2 arrays of n references, so 4 arrays is a generous limit
        [TestMethod]
        public void MergeSort_UsesOneHelperArray_NotANewArrayAtEverySplit()
        {
            Film[] films = MakeRandomFilms(FILMS_FOR_SORT_MEMORY, 467);
            long limit = (long)ARRAYS_ALLOWED * FILMS_FOR_SORT_MEMORY * BYTES_PER_REFERENCE;

            long bytes = BytesUsedBy(() => SortHelper.MergeSort(films, "title"));

            Assert.IsTrue(bytes <= limit, "the sort asked for " + bytes + " bytes, the limit is " + limit);
        }

        // search: the answers stay the same (guards)
        [TestMethod]
        [DataRow("jaws")]
        [DataRow("JAWS")]
        [DataRow("aWs")]
        public void SearchByTitle_IgnoresCase(string text)
        {
            Film[] results = MakeService().SearchByTitle(text);

            Assert.AreEqual(1, results.Length);
            Assert.AreEqual("Jaws", results[0].Title);
        }

        [TestMethod]
        [DataRow("")]
        [DataRow(null)]
        public void SearchByTitle_EmptyOrNullText_ReturnsEveryFilm(string? text)
        {
            Assert.AreEqual(3, MakeService().SearchByTitle(text!).Length);
        }

        [TestMethod]
        public void SearchByTitle_NoMatch_ReturnsAnEmptyArray()
        {
            Assert.AreEqual(0, MakeService().SearchByTitle("zzz").Length);
        }

        [TestMethod]
        [DataRow("thriller")]
        [DataRow("THRILL")]
        [DataRow("ller")]
        public void SearchByGenre_IgnoresCase(string text)
        {
            Film[] results = MakeService().SearchByGenre(text);

            Assert.AreEqual(1, results.Length);
            Assert.AreEqual("Jaws", results[0].Title);
        }

        // search: no new string per film (red)

        // a search lists the films once, and that costs list_bytes whatever we do. what the search adds on top
        // is the cost of the search itself. ToLower on every title adds about 40 bytes for each of the 2000 films
        [TestMethod]
        public void SearchByTitle_MakesNoNewStringForEachFilm()
        {
            HashTable<int, Film> films = MakeCapitalFilms(FILMS_FOR_SEARCH_MEMORY);
            FilmService service = new FilmService(films);

            long list_bytes = BytesUsedBy(() => films.ListAll());
            long search_bytes = BytesUsedBy(() => service.SearchByTitle("zzz"));

            long extra = search_bytes - list_bytes;
            Assert.IsTrue(extra < MAX_EXTRA_SEARCH_BYTES, "the search itself asked for " + extra + " bytes more than listing the films");
        }

        [TestMethod]
        public void SearchByGenre_MakesNoNewStringForEachFilm()
        {
            HashTable<int, Film> films = MakeCapitalFilms(FILMS_FOR_SEARCH_MEMORY);
            FilmService service = new FilmService(films);

            long list_bytes = BytesUsedBy(() => films.ListAll());
            long search_bytes = BytesUsedBy(() => service.SearchByGenre("zzz"));

            long extra = search_bytes - list_bytes;
            Assert.IsTrue(extra < MAX_EXTRA_SEARCH_BYTES, "the search itself asked for " + extra + " bytes more than listing the films");
        }
    }
}
