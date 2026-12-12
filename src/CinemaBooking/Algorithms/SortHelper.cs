// week 8 sorting and searching on our own arrays (owner: kushal)
using CinemaBooking.Models;
using System;
using System.Drawing.Text;

namespace CinemaBooking.Algorithms
{
    public static class SortHelper
    {
        // pieces with fewer films than this are sorted by insertion sort (card 480)
        private const int INSERTION_SORT_LIMIT = 16;

        // merge sort: O(n log n) in every case and stable, so films with equal keys keep their order
        // one copy of the films and one helper array are made once, not a new array at every split (card 467)
        // returns a new sorted array and leaves the original alone
        // sort_by is "title", "year" or "rating"
        public static Film[] MergeSort(Film[] films, string sort_by)
        {
            Film[] result = new Film[films.Length];

            for (int index = 0; index < films.Length; index++)
            {
                result[index] = films[index];
            }

            if (result.Length >= INSERTION_SORT_LIMIT)
            {
                Film[] helper = new Film[result.Length];
                SortRange(result, helper, 0, result.Length, sort_by);
            }
            else
            {
                // a small array needs no helper array at all
                InsertionSort(result, 0, result.Length, sort_by);
            }

            return result;
        }

        // sorts items from low up to (not including) high
        private static void SortRange(Film[] items, Film[] helper, int low, int high, string sort_by)
        {
            if (high - low < INSERTION_SORT_LIMIT)
            {
                InsertionSort(items, low, high, sort_by);
                return;
            }

            int middle = (low + high) / 2;
            SortRange(items, helper, low, middle, sort_by);
            SortRange(items, helper, middle, high, sort_by);
            MergeRanges(items, helper, low, middle, high, sort_by);
        }

        // insertion sort on items from low up to (not including) high. it moves a film back only while the film before it
        // is strictly bigger, so equal films never pass each other and the sort stays stable
        private static void InsertionSort(Film[] items, int low, int high, string sort_by)
        {
            for (int index = low + 1; index < high; index++)
            {
                Film current = items[index];
                int back = index - 1;

                while (back >= low && Compare(items[back], current, sort_by) > 0)
                {
                    items[back + 1] = items[back];
                    back--;
                }

                items[back + 1] = current;
            }
        }

        // joins the sorted ranges low..middle and middle..high, using the helper array
        private static void MergeRanges(Film[] items, Film[] helper, int low, int middle, int high, string sort_by)
        {
            for (int index = low; index < high; index++)
            {
                helper[index] = items[index];
            }

            int left = low;
            int right = middle;
            int put = low;

            while (left < middle && right < high)
            {
                // we take from the left when equal, so equal films keep their order (stable)
                if (Compare(helper[left], helper[right], sort_by) <= 0)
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

            // when the left part is finished, the rest of the right part is already in place at the end
            while (left < middle)
            {
                items[put] = helper[left];
                left++;
                put++;
            }
        }

        // binary search: O(log n) on an array already sorted by title
        // returns the index of the exact title (any case), or -1 if it is not there
        public static int BinarySearch(Film[] sorted_films, string title)
        {
            int low = 0;
            int high = sorted_films.Length - 1;

            while (low <= high)
            {
                int middle = (low + high) / 2;
                int result = string.Compare(title, sorted_films[middle].Title, StringComparison.OrdinalIgnoreCase);

                if (result == 0)
                {
                    return middle;
                }

                if (result < 0)
                {
                    high = middle - 1;
                }
                else
                {
                    low = middle + 1;
                }
            }

            return -1;
        }

        // prefix search on an array already sorted by title (card 477)
        // 1. binary search for the first title that is not before the prefix: O(log n)
        // 2. walk forward while the title still starts with the prefix: one check for each match and one to stop
        // comparison_count says how many titles were compared, so the tests and benchmark B4 can show the work
        // returns the matching films in title order. an empty prefix matches every film
        public static Film[] PrefixSearch(Film[] sorted_films, string prefix, out int comparison_count)
        {
            comparison_count = 0;
            int low = 0;
            int high = sorted_films.Length;

            while (low < high)
            {
                int middle = (low + high) / 2;
                // a null prefix counts as an empty one, so every film matches (same rule as FilmService.SearchByTitlePrefix)
                if (prefix == null)
                {
                    prefix = "";
                }
                comparison_count++;

                if (ComparePrefix(sorted_films[middle].Title, prefix) < 0)
                {
                    low = middle + 1;
                }
                else
                {
                    high = middle;
                }
            }

            int end = low;
            bool is_still_matching = true;

            while (is_still_matching && end < sorted_films.Length)
            {
                comparison_count++;

                if (ComparePrefix(sorted_films[end].Title, prefix) == 0)
                {
                    end++;
                }
                else
                {
                    is_still_matching = false;
                }
            }

            return CopyRange(sorted_films, low, end);
        }

        // copies films from start up to (not including) end into a new array
        private static Film[] CopyRange(Film[] films, int start, int end)
        {
            Film[] copy = new Film[end - start];

            for (int i = start; i < end; i++)
            {
                copy[i - start] = films[i];
            }

            return copy;
        }

        // negative if film_a comes first, 0 if equal, positive if film_b comes first
        private static int Compare(Film film_a, Film film_b, string sort_by)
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

        // compares the start of a title with the prefix, any case. it is the same rule as the merge sort uses,
        // so the order of the sorted array and the order this search expects can never disagree
        // negative: the title is before the prefix, 0: the title starts with the prefix, positive: it is after
        private static int ComparePrefix(string title, string prefix)
        {
            return string.Compare(title, 0, prefix, 0, prefix.Length, StringComparison.OrdinalIgnoreCase);
        }
    }
}