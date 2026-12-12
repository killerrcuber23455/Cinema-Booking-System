// week 8 sorting and searching on our own arrays (owner: kushal)
using CinemaBooking.Models;
using System;

namespace CinemaBooking.Algorithms
{
    public static class SortHelper
    {
        // merge sort: O(n log n) in every case and stable, so films with equal keys keep their order
        // returns a new sorted array and leaves the original alone
        // sort_by is "title", "year" or "rating"
        public static Film[] MergeSort(Film[] films, string sort_by)
        {
            if (films.Length <= 1)
            {
                return CopyRange(films, 0, films.Length);
            }

            int middle = films.Length / 2;
            Film[] left = CopyRange(films, 0, middle);
            Film[] right = CopyRange(films, middle, films.Length);

            Film[] sorted_left = MergeSort(left, sort_by);
            Film[] sorted_right = MergeSort(right, sort_by);

            return Merge(sorted_left, sorted_right, sort_by);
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

        // joins two sorted arrays into one sorted array
        private static Film[] Merge(Film[] left, Film[] right, string sort_by)
        {
            Film[] result = new Film[left.Length + right.Length];
            int left_index = 0;
            int right_index = 0;
            int result_index = 0;

            while (left_index < left.Length && right_index < right.Length)
            {
                // we take from the left when equal, so equal films keep their order (stable)
                if (Compare(left[left_index], right[right_index], sort_by) <= 0)
                {
                    result[result_index] = left[left_index];
                    left_index++;
                }
                else
                {
                    result[result_index] = right[right_index];
                    right_index++;
                }

                result_index++;
            }

            while (left_index < left.Length)
            {
                result[result_index] = left[left_index];
                left_index++;
                result_index++;
            }

            while (right_index < right.Length)
            {
                result[result_index] = right[right_index];
                right_index++;
                result_index++;
            }

            return result;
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