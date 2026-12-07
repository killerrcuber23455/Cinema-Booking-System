# Timing results: sort and search (card 425)

Author: Irwin Chinathoo (Tester 2)
Card: 425 (AB#425), week 8 algorithms
Run: 26 Nov 2026, commit `cbba8d4` on `feature/irwin` (Kushal's merge sort and binary search from card 424, commit `59dd5ee`)
Test file: `tests/CinemaBooking.Tests/SortPerformanceTests.cs` (14 tests, all pass in Debug and in Release)
Screenshot: `docs/testing/screenshots/425-sort-performance-green.png`

## How the times were measured

- Each test makes n films with random 8-letter titles. The random seed is fixed (42), so every run uses the same films.
- Each piece of work runs once to warm up (not counted), then 5 more times. The tables show the average of those 5 runs.
- One search is too quick to measure, so each search time is for **100 searches** together.
- Binary search runs on a list already sorted by merge sort. The sort is not part of the binary search time.
- Bubble sort is not in the program. It is a local helper in the test file, used only as a slow baseline to compare with merge sort.
- The timing tests use `[DoNotParallelize]`, so no other test shares the processor while they run.
- The tests check that the answers are right (sorted, all found), not that they are fast, so they do not fail on a slower PC.
- Machine: Irwin's laptop (ASUS ROG Zephyrus G16). Run once in a Debug build and once in a Release build (optimised, like the finished program). Times will be different on another PC, but the growth from one size to the next should be similar.

Commands used:

```
dotnet test --filter "FullyQualifiedName~SortPerformanceTests" --logger "console;verbosity=detailed"
dotnet test -c Release --filter "FullyQualifiedName~SortPerformanceTests" --logger "console;verbosity=detailed"
```

## Results (average milliseconds, Debug / Release)

| Operation | Big O | n = 1,000 | n = 10,000 | n = 100,000 |
|---|---|---|---|---|
| Merge sort by title | O(n log n) | 0.6101 / 1.0848 | 9.6715 / 14.6282 | 119.6030 / 98.7994 |
| Bubble sort by title (baseline) | O(n squared) | 13.6700 / 9.5679 | 1701.3211 / 1113.7156 | not run (would take about 2 to 3 minutes per sort) |
| Linear search, 100 searches (FilmService.SearchByTitle) | O(n) each | 10.6273 / 10.6699 | 77.6784 / 49.3607 | 876.5503 / 789.1384 |
| Binary search, 100 searches (SortHelper.BinarySearch) | O(log n) each | 0.0342 / 0.0299 | 0.0261 / 0.0243 | 0.0387 / 0.1079 |
| Hash table lookup by id, 100 lookups | O(1) each | 0.0188 / 0.0175 | 0.0203 / 0.0152 | 0.0074 / 0.0121 |

## What the numbers show

How many times slower each step is (Debug / Release):

| Operation | 1,000 to 10,000 | 10,000 to 100,000 | 1,000 to 100,000 | Expected |
|---|---|---|---|---|
| Merge sort | 15.9 / 13.5 | 12.4 / 6.8 | 196 / 91 | about 13 per step, about 167 from 1,000 to 100,000 |
| Bubble sort | 124 / 116 | not run | not run | about 100 per step |
| Linear search | 7.3 / 4.6 | 11.3 / 16.0 | 82 / 74 | about 10 per step, 100 from 1,000 to 100,000 |
| Binary search | flat | flat | flat | very small rise (about 10, 13 and 17 steps per search) |
| Hash lookup | flat | flat | flat | no change |

Big O check: when n grows 10 times, merge sort gets about 13 times slower on average and bubble sort gets 116 to 124 times slower, close to the 13 times that O(n log n) predicts and the 100 times that O(n squared) predicts. At 10,000 films merge sort is about 76 to 176 times faster than bubble sort, which is why the program uses merge sort.

Searching: linear search grows by roughly 10 times each step (O(n)), while binary search and hash lookup stay at a few hundredths of a millisecond for 100 searches at every size, as O(log n) and O(1) predict. Binary search needs only about 17 steps for 100,000 films.

Why single steps do not match exactly: merge sort grew 15.9 times from 1,000 to 10,000 films in Debug, more than the 13 times O(n log n) predicts. The Debug build (not optimised), the garbage collector (merge sort makes new arrays, so it sometimes stops to clean up memory) and warm-up (the processor speeding up and the caches filling) can explain the difference. The same causes make some Release steps lower than predicted (for example merge sort 6.8 times from 10,000 to 100,000), so the trend over all three sizes matters more than one step.

Warm-up and Debug against Release: the warm-up run is not counted, but .NET keeps speeding up new code for a while after it starts, so small sizes jump around in both builds. In this run Debug was faster than Release for merge sort at 1,000 and 10,000 films, and Release was faster only at 100,000. Thus, we compare the trend over the three sizes, not one size.

Limits of these numbers: the binary search and hash times are a few hundredths of a millisecond, close to what the stopwatch can measure, so their small ups and downs (for example binary search at 0.1079 ms at 100,000 in Release, or the hash lookup at 100,000 being quicker than at 1,000) are noise, not a real change. Search times are for 100 searches, so one linear search through 100,000 films takes about 8 to 9 ms and one binary search takes about 0.001 ms or less.

## Benchmark tests (card 471)

Test file: `tests/CinemaBooking.Tests/OptimisationBenchmarks.cs` (9 tests, written by Divyesh, added on 5 Dec 2026, commit 221d3d0)

These tests only measure and print. They never fail because a time is slow. They are built with the normal suite but they do not run in it. Without the variable CINEMA_BENCHMARK set to 1 all 9 show as skipped. The normal suite on 5 Dec 2026 shows 1292 tests, 1283 passed, 0 failed, 9 skipped.

The six tests with Sql in the name also need CINEMA_TEST_DB set to a TEST database, like the other database tests. They put their own data in and remove it again after each test.

Each piece of work is timed 5 times after one warm-up run and the average is printed. Where one call is too quick to measure, the test times 20 calls together.

The tests are:

| ID | What is timed | Database |
|---|---|---|
| B-01 | BookSeats, 48 guest bookings of 2 seats | fake |
| B-02 | FindMember by email, 100 members | fake |
| B-03 | FindMember by email, 1000 members | fake |
| S-01 | GetBookingsForMember, 50 bookings | SQL Server |
| S-02 | GetBookingsForMember, 96 bookings | SQL Server |
| S-03 | FindMember by email, 200 members | SQL Server |
| S-04 | SaveBooking, 50 bookings of 1 seat | SQL Server |
| S-05 | CancelBooking, 50 cancels | SQL Server |
| S-06 | GetTakenSeats, 96 seats taken | SQL Server |

How to run them (PowerShell, from the repo folder), once in Debug and once in Release:

```
$env:CINEMA_BENCHMARK = "1"
dotnet test --filter "TestCategory=Benchmark" --logger "console;verbosity=detailed"
dotnet test -c Release --filter "TestCategory=Benchmark" --logger "console;verbosity=detailed"
```

Every result is printed as a line that starts with BENCH, with the name, what is timed, Debug or Release, and the average in milliseconds. Irwin copies these lines into the results table before and after each optimisation card.

Results (milliseconds): not run yet. Irwin fills the table.

## Array, ChainList and .NET List (card 493)

Test file: `tests/CinemaBooking.Tests/ArrayListTimingTests.cs` (one test with 3 sizes, commit 87a16f3)
Run: 5 Dec 2026 on Akilesh's PC, once in Debug and once in Release, with no other programs open.

Each piece of work runs once to warm up (not counted), then 5 times, and the table shows the average. One find is too quick to measure, so every find time is for 100 finds together. Every find looks for the last item, so it has to go through all n items. The .NET List is only used inside the test, never in the program.

Commands used:

```
$env:CINEMA_BENCHMARK = "1"
dotnet test --filter "FullyQualifiedName~ArrayListTimingTests" --logger "console;verbosity=detailed"
dotnet test -c Release --filter "FullyQualifiedName~ArrayListTimingTests" --logger "console;verbosity=detailed"
```

Results (average milliseconds, Debug / Release):

| Operation | n = 1,000 | n = 10,000 | n = 100,000 |
|---|---|---|---|
| Add n items, int array | 0.0062 / 0.0118 | 0.0253 / 0.0277 | 0.6530 / 0.1340 |
| Add n items, ChainList | 0.0376 / 0.0284 | 0.2510 / 0.1581 | 8.4276 / 3.7866 |
| Add n items, .NET List | 0.0070 / 0.0128 | 0.0470 / 0.0577 | 3.4458 / 2.1535 |
| Find, 100 finds, int array | 0.4097 / 0.1213 | 5.0350 / 1.3705 | 55.0588 / 12.0842 |
| Find, 100 finds, ChainList | 1.3065 / 2.9818 | 14.8271 / 5.5054 | 162.2563 / 36.2321 |
| Find, 100 finds, .NET List | 0.5511 / 0.2370 | 6.2921 / 2.4177 | 40.2598 / 24.6073 |

What the numbers show:

Finding is O(n) in all three, and it grows about 10 times for each step in the Release column (array 1.4 to 12.1 ms, List 2.4 to 24.6 ms, ChainList 5.5 to 36.2 ms from 10,000 to 100,000 items, a bit less than 10 times for ChainList). At 100,000 items in Release the array is the fastest, the List is about 2 times slower and our ChainList is about 3 times slower. A ChainList find has to follow a link to a node somewhere else in memory and call the matching rule for each item, and the array only reads the next number in a row.

Adding to the array is the fastest, but this is not a fair comparison: the array is made before the timer starts and the add only writes the numbers into it. ChainList makes a new node for every item (3.8 ms for 100,000 items in Release) and the List has to grow its inside array now and then (2.2 ms). So the array wins at adding only because its size is known first.

Some numbers do not follow the pattern. ChainList find at 1,000 items in Release (2.9818 ms) is slower than the Debug one and only about half of the 10,000 time, although 10 times more items should take about 10 times longer. The .NET List add at 100,000 in Debug grew 73 times from 10,000. The same causes as in the sort timings above probably explain this (warm-up, and the garbage collector when 100,000 nodes or a new inside array are made), but I did not prove it. I did one run of each build on one PC, so I compare the trend over the three sizes and not one number.

For the program this means: ChainList is fine for the short chains in the hash table and for result lists, where adding at the front is quick, but searching a long ChainList is the slowest of the three, which is why films are looked up by id in the hash table and not by searching a list.
## AVL tree, hash table and sorted array (card 482)

Divyesh K Shabajee. Card 482.

I wanted to see if our own AVL tree is faster than the hash table we already use, and how both do against a plain sorted array. The tree is in AvlTree.cs and the pseudocode is in docs/design/avl-tree.md. The timing tests are in AvlTreeBenchmarks.cs.

Each structure gets the same 10,000 number keys, added in a random order. The seed is fixed at 482, so every run uses the same keys. Each piece of work runs once as a warm-up and then 5 more times, and I took the average of those 5. The sorted array is only a small helper inside the test file, it uses binary search to find and moves the other items along to add or remove. The hash table has no order, so to get its keys in order I list them and then sort them in the test. These tests only run when CINEMA_BENCHMARK is set to 1, so the normal suite skips them.

I ran them on my PC on 4 Dec, on my branch before Kushal's card 476 was merged, in Debug and in Release:

```
$env:CINEMA_BENCHMARK = "1"
dotnet test tests\CinemaBooking.Tests --filter "FullyQualifiedName~AvlTreeBenchmarks" --logger "console;verbosity=detailed"
dotnet test tests\CinemaBooking.Tests -c Release --filter "FullyQualifiedName~AvlTreeBenchmarks" --logger "console;verbosity=detailed"
```

Average times in ms (Debug / Release):

| What | AVL tree | Hash table | Sorted array |
|---|---|---|---|
| add 10,000 keys | 9.93 / 6.93 | 6.39 / 4.16 | 114.12 / 42.73 |
| find 10,000 keys | 3.65 / 1.47 | 16.38 / 1.90 | 1.78 / 1.29 |
| remove 5,000 keys | 4.61 / 4.78 | 0.70 / 1.24 | 83.69 / 43.82 |
| all 10,000 keys in order | 0.26 / 0.24 | 0.89 / 0.79 | 0.04 / 0.06 |

The hash table was the fastest to add and remove keys. The sorted array was by far the slowest there, about 10 times slower to add and 35 times slower to remove in Release, because every add or remove has to move all the items after it. The tree was in the middle.

For finding, the three were close in Release. In Debug the hash table was a lot slower (16.38 ms). That is because at the time of this run every find in the hash table made a small new object and boxed the key. Kushal fixed this in card 476, so I will run the find test again after his work is merged.

To get all the keys in order, the sorted array only has to copy itself, and the tree just walks through its nodes. The hash table has to sort first, so it was about 3 times slower than the tree.

So we keep the hash table in the program. We look things up by film id, member id and email, and for that the hash table is the fastest to add and remove and close enough to find. The tree would only be the better choice if we needed the keys in order while they keep changing, and the program does not need that right now. The tree stays in the code for the report, but nothing in the program uses it.
