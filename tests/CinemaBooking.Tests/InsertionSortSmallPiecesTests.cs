// tests for card 480: insertion sort for small pieces inside the merge sort (owner: shankar)
// written before the code. one test is red: a small array must not need a helper array.
// the other tests check that the order and the stability stay exactly as before
// the benchmark runs only when CINEMA_BENCHMARK=1 and times the 467 sort against the 480 sort in the same run
using System.Diagnostics;
using CinemaBooking.Algorithms;
using CinemaBooking.Models;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CinemaBooking.Tests
{
    [TestClass]
    public class InsertionSortSmallPiecesTests
    {
        private const int CUTOFF = 16;
        private const int BYTES_PER_REFERENCE = 8;
        private const long ARRAY_OVERHEAD_ALLOWED = 100;
        private const int BENCHMARK_RUNS = 7;

        private static readonly int[] RATINGS = { 12, 15, 18 };
        private static readonly string[] DUPLICATE_TITLES = { "alpha", "Alpha", "bravo", "BRAVO", "Charlie" };
        private static readonly string[] SORT_KEYS = { "title", "year", "rating" };
        private static readonly int[] BENCHMARK_SIZES = { 1000, 10000, 100000 };

        // helpers

        private static Film[] MakeRandomFilms(int count, int seed)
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

        // the slow and simple way to sort, only here to say what the right answer is. it is stable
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

        private static long BytesUsedBy(Action work)
        {
            work();
            long before = GC.GetAllocatedBytesForCurrentThread();
            work();
            return GC.GetAllocatedBytesForCurrentThread() - before;
        }

        // the answers stay the same around the cutoff (guards)

        [TestMethod]
        [DataRow("title")]
        [DataRow("year")]
        [DataRow("rating")]
        public void MergeSort_AroundTheCutoff_GivesTheSameOrderAsAStableReference(string sort_by)
        {
            int[] sizes = { CUTOFF - 2, CUTOFF - 1, CUTOFF, CUTOFF + 1, CUTOFF + 2,
                2 * CUTOFF - 2, 2 * CUTOFF - 1, 2 * CUTOFF, 2 * CUTOFF + 1, 2 * CUTOFF + 2,
                4 * CUTOFF - 1, 4 * CUTOFF, 4 * CUTOFF + 1 };

            for (int size_index = 0; size_index < sizes.Length; size_index++)
            {
                AssertSameOrder(MakeRandomFilms(sizes[size_index], 480 + size_index), sort_by, "random " + sizes[size_index]);
                AssertSameOrder(MakeDuplicateFilms(sizes[size_index], 580 + size_index), sort_by, "duplicates " + sizes[size_index]);
            }

            AssertSameOrder(MakeRandomFilms(5000, 480), sort_by, "large");
            AssertSameOrder(MakeDuplicateFilms(1000, 481), sort_by, "large with many duplicates");
        }

        [TestMethod]
        public void MergeSort_EqualKeys_AroundTheCutoff_KeepTheirOrder()
        {
            int[] sizes = { CUTOFF - 1, CUTOFF, CUTOFF + 1, 2 * CUTOFF, 3 * CUTOFF + 5 };

            for (int size_index = 0; size_index < sizes.Length; size_index++)
            {
                Film[] films = new Film[sizes[size_index]];

                for (int index = 0; index < films.Length; index++)
                {
                    films[index] = new Film(index + 1, "Same", "Drama", 2000, 100, 12, "a film", "");
                }

                for (int key_index = 0; key_index < SORT_KEYS.Length; key_index++)
                {
                    Film[] sorted = SortHelper.MergeSort(films, SORT_KEYS[key_index]);

                    for (int index = 0; index < sorted.Length; index++)
                    {
                        Assert.AreEqual(index + 1, sorted[index].Id, SORT_KEYS[key_index] + ", size " + films.Length);
                    }
                }
            }
        }

        [TestMethod]
        public void MergeSort_SmallArray_LeavesTheOriginalAlone()
        {
            Film[] films = MakeRandomFilms(CUTOFF - 1, 7);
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

        // no helper array for a small array (red)

        // an array under the cutoff is sorted by insertion sort in the copy, so only the copy is made.
        // the copy is 15 references. a helper array would be 15 more, so the limit sits between the two
        [TestMethod]
        public void MergeSort_UnderTheCutoff_MakesNoHelperArray()
        {
            Film[] films = MakeRandomFilms(CUTOFF - 1, 480);
            long limit = (long)(CUTOFF - 1) * BYTES_PER_REFERENCE + ARRAY_OVERHEAD_ALLOWED;

            long bytes = BytesUsedBy(() => SortHelper.MergeSort(films, "title"));

            Assert.IsTrue(bytes <= limit, "the sort asked for " + bytes + " bytes, the limit is " + limit);
        }

        // benchmark (only with CINEMA_BENCHMARK=1)

        // the merge sort of card 467, copied here so both sorts are timed in the same run on the same films
        private static Film[] PlainMergeSort(Film[] films, string sort_by)
        {
            Film[] result = new Film[films.Length];

            for (int index = 0; index < films.Length; index++)
            {
                result[index] = films[index];
            }

            if (result.Length >= 2)
            {
                Film[] helper = new Film[result.Length];
                PlainSortRange(result, helper, 0, result.Length, sort_by);
            }

            return result;
        }

        private static void PlainSortRange(Film[] items, Film[] helper, int low, int high, string sort_by)
        {
            if (high - low < 2)
            {
                return;
            }

            int middle = (low + high) / 2;
            PlainSortRange(items, helper, low, middle, sort_by);
            PlainSortRange(items, helper, middle, high, sort_by);

            for (int index = low; index < high; index++)
            {
                helper[index] = items[index];
            }

            int left = low;
            int right = middle;
            int put = low;

            while (left < middle && right < high)
            {
                if (CompareBy(helper[left], helper[right], sort_by) <= 0)
                {
                    items[put] = helper[left];
                    left++;
                }
                else
                {
                    items[put] = helper[right];
                    right++;
                }

                put++;
            }

            while (left < middle)
            {
                items[put] = helper[left];
                left++;
                put++;
            }
        }

        // the middle of BENCHMARK_RUNS timings, in milliseconds
        private static double MedianMilliseconds(Action work)
        {
            work();
            double[] timings = new double[BENCHMARK_RUNS];

            for (int run = 0; run < BENCHMARK_RUNS; run++)
            {
                long start = Stopwatch.GetTimestamp();
                work();
                timings[run] = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
            }

            Array.Sort(timings);
            return timings[BENCHMARK_RUNS / 2];
        }

        [TestMethod]
        public void Benchmark_MergeSortWithAndWithoutInsertionSort()
        {
            if (Environment.GetEnvironmentVariable("CINEMA_BENCHMARK") != "1")
            {
                Assert.Inconclusive("set CINEMA_BENCHMARK=1 to run the benchmark");
            }

            for (int size_index = 0; size_index < BENCHMARK_SIZES.Length; size_index++)
            {
                Film[] films = MakeRandomFilms(BENCHMARK_SIZES[size_index], 480);

                double plain = MedianMilliseconds(() => PlainMergeSort(films, "title"));
                double hybrid = MedianMilliseconds(() => SortHelper.MergeSort(films, "title"));

                Console.WriteLine("BENCHMARK n=" + BENCHMARK_SIZES[size_index] + " without insertion sort (card 467): " + plain.ToString("F3")
                    + " ms, with insertion sort (card 480): " + hybrid.ToString("F3") + " ms");
            }
        }
    }
}
