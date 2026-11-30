# Complexity of sort and search

Owner: Kushal. Week 8. n is the number of films.

| Algorithm | Best time | Average time | Worst time | Extra space |
|---|---|---|---|---|
| Merge sort | O(n log n) | O(n log n) | O(n log n) | O(n) |
| Binary search | O(1) | O(log n) | O(log n) | O(1) |
| Linear contains search | O(1) | O(n) | O(n) | O(n) for the result array |
| Bubble sort (timing baseline only) | O(n squared) | O(n squared) | O(n squared) | O(1) |
| Hash table lookup (ids, emails) | O(1) | O(1) | O(n) | O(1) |

Binary search on a sorted array with equal titles returns the index of one of them, not always the first.

Bubble sort has no early stop, so it does the same number of comparisons on any input and is O(n squared) in every case. It exists only in the test project, as a timing baseline, and it only runs at 1,000 and 10,000 films. The application never uses it.

## FilmService methods

| Method | Cost | Notes |
|---|---|---|
| SearchByTitle | O(n) every call | Linear contains search over all films |
| FindById | O(1) average | Hash table lookup |
| SortFilms | O(n log n) on every call | Merge sort, nothing is cached |
| FindByExactTitle | O(n log n) the first time, then O(log n) per find | Builds a sorted copy once, then uses binary search on it |

The sorted copy used by FindByExactTitle is built again after an add, a remove or an edit, so the first exact-title find after a change costs O(n log n) again.

## Why merge sort

Merge sort takes O(n log n) time in every case, so a film list in any starting order sorts in the same time. It is stable: films with equal keys (for example two films from the same year) keep their original order, so a second sort by year does not scramble an earlier sort by title. The price is O(n) extra space for the merged arrays. Bubble sort is O(n squared) and is used only as a timing baseline. Quicksort is usually fast but can fall to O(n squared) on bad input, which merge sort never does.

## Why binary search needs a sorted array

Binary search halves the range each step, so 100,000 films take about 17 steps. It only works on an array sorted by title, so we sort a copy first with merge sort. Partial title search stays a linear search, because a partial text can match anywhere in a title, and a sorted order does not help.

## Debug and Release timings

In Irwin's timings, merge sort in Release was slower than in Debug at 1,000 and 10,000 films (at 10,000 films: 9.67 ms in Debug and 14.63 ms in Release). Release was faster only at 100,000 films (98.8 ms in Release and 119.6 ms in Debug). The cause is not proven. It could be warm-up, memory cleanup (garbage collection) or noise, so these figures should not be read as a rule that Release is slower.