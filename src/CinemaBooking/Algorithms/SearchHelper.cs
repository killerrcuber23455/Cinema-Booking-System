// edit distance for searches with spelling mistakes, card 516 (owner: irwin)
// dynamic programming with a 2D array, week 8. the pseudocode and complexity are in docs/design/complexity.md
using System;

namespace CinemaBooking.Algorithms
{
    public static class SearchHelper
    {
        // the smallest number of single letter changes (add, remove or swap one letter) that turn first into second
        // a null word counts as an empty one. capital and small letters count as different, so the caller lowers them
        public static int EditDistance(string? first, string? second)
        {
            first = first ?? "";
            second = second ?? "";

            // table[i, j] is the distance between the first i letters of first and the first j letters of second
            int[,] table = new int[first.Length + 1, second.Length + 1];

            for (int i = 0; i <= first.Length; i++)
            {
                table[i, 0] = i;
            }

            for (int j = 0; j <= second.Length; j++)
            {
                table[0, j] = j;
            }

            for (int i = 1; i <= first.Length; i++)
            {
                for (int j = 1; j <= second.Length; j++)
                {
                    int change_cost = 1;

                    if (first[i - 1] == second[j - 1])
                    {
                        change_cost = 0;
                    }

                    int remove = table[i - 1, j] + 1;
                    int add = table[i, j - 1] + 1;
                    int keep_or_swap = table[i - 1, j - 1] + change_cost;

                    table[i, j] = Math.Min(remove, Math.Min(add, keep_or_swap));
                }
            }

            return table[first.Length, second.Length];
        }
    }
}
