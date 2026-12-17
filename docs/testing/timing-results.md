# Timing results

Irwin Chinathoo (Tester 2). Cards 425, 472, 481, 492 and 500.

## Sort and search (card 425)

The tests are in SortPerformanceTests.cs and use Kushal's merge sort and binary search from card 424. Each test makes n films with random 8-letter titles. The seed is fixed at 42, thus every run uses the same films. Moreover, each piece of work runs once as a warm-up, then 5 more times, and I took the average of those 5. One search is too quick to measure, hence the search times are for 100 searches together. Bubble sort is not in the program, I only put it in the test file to compare with merge sort. In addition to that, the tests check that the answers are right, not the speed, so they do not fail on a slower PC.

I ran them on my laptop in Debug and in Release with these commands:

```
dotnet test --filter "FullyQualifiedName~SortPerformanceTests" --logger "console;verbosity=detailed"
dotnet test -c Release --filter "FullyQualifiedName~SortPerformanceTests" --logger "console;verbosity=detailed"
```

Average times in ms (Debug / Release):

| Operation | Big O | n = 1,000 | n = 10,000 | n = 100,000 |
|---|---|---|---|---|
| Merge sort | O(n log n) | 0.61 / 1.08 | 9.67 / 14.63 | 119.60 / 98.80 |
| Bubble sort | O(n squared) | 13.67 / 9.57 | 1701.32 / 1113.72 | not run, too slow |
| Linear search x100 | O(n) | 10.63 / 10.67 | 77.68 / 49.36 | 876.55 / 789.14 |
| Binary search x100 | O(log n) | 0.034 / 0.030 | 0.026 / 0.024 | 0.039 / 0.108 |
| Hash lookup x100 | O(1) | 0.019 / 0.018 | 0.020 / 0.015 | 0.007 / 0.012 |

The numbers match Big O. When n goes up 10 times, merge sort gets about 13 times slower and bubble sort about 120 times slower, close to the 13 and 100 that O(n log n) and O(n squared) predict. Moreover, at 10,000 films merge sort is more than 75 times faster than bubble sort, which is why the program uses merge sort. Additionally, linear search grows about 10 times each step, whereas binary search and hash lookup stay at a few hundredths of a millisecond at every size.

Nevertheless, single steps do not match exactly. Merge sort grew 15.9 times from 1,000 to 10,000 in Debug instead of 13. Not only is the Debug build not optimised, but merge sort also makes new arrays, so the garbage collector sometimes runs. In addition to that, .NET keeps speeding up new code for a while even after the warm-up. Because of this, Debug was faster than Release for merge sort at 1,000 and 10,000 films, and Release was only faster at 100,000. Thus, I look at the trend over the three sizes, not one size. Also, the binary search and hash times are so small that their ups and downs are just noise.

## Quick sort and memory (card 492)

For card 492 I added a quick sort to SortPerformanceTests.cs. Like the bubble sort, it is only a helper in the test file and not in the program. The pseudocode and the complexity note are in docs/design/quick-sort.md. It takes the middle film as the pivot and sorts one copy of the films in place. I wrote the test first and it failed on the unsorted copy, then it passed with the real quick sort. The screenshots are 492-quick-sort-red.png and 492-quick-sort-green.png.

I ran the whole SortPerformanceTests file again on 7 Dec 2026, in Debug and in Release, with other programs closed and the charger in. The seed is still 42, thus the films are the same as before, and each sort is timed the same way (1 warm-up, then the average of 5). All 20 tests passed in both builds.

```
dotnet test --filter "FullyQualifiedName~SortPerformanceTests" --logger "console;verbosity=detailed"
dotnet test -c Release --filter "FullyQualifiedName~SortPerformanceTests" --logger "console;verbosity=detailed"
```

Average times in ms (Debug / Release), all from the 7 Dec run:

| Operation | Big O | n = 1,000 | n = 10,000 | n = 100,000 |
|---|---|---|---|---|
| Merge sort | O(n log n) | 0.23 / 0.67 | 3.96 / 6.45 | 52.85 / 43.96 |
| Quick sort | O(n log n) on average | 0.13 / 0.25 | 2.63 / 1.92 | 41.60 / 37.65 |
| Bubble sort | O(n squared) | 5.16 / 3.32 | 779.17 / 458.46 | not run, too slow |

All the times on 7 Dec are about 2 to 2.5 times faster than on 26 Nov, even for merge sort, which did not change. I think the laptop was in a slower power mode on 26 Nov, but I cannot prove it. Hence I only compare numbers from the same run, and the three sorts in this table all come from one run.

For memory, each test reads GC.GetTotalMemory(true) before and after, and the true makes .NET collect the garbage before each reading. That gives the memory that is still kept after the sort. Nevertheless, the arrays that a sort throws away are gone by then, so I also read GC.GetAllocatedBytesForCurrentThread, which counts all the memory the sort asked for while it ran. The numbers were the same in Debug and Release, apart from a few KB of noise, so the table shows Debug.

Memory in bytes (Debug):

| What | n = 1,000 | n = 10,000 | n = 100,000 |
|---|---|---|---|
| The films themselves | 117,336 | 1,208,248 | 12,000,024 |
| Merge sort, kept after | 8,024 | 80,024 | 791,800 |
| Merge sort, made while running | 263,544 | 3,177,784 | 37,102,776 |
| Quick sort, kept after | 8,024 | 80,024 | 800,048 |
| Quick sort, made while running | 8,024 | 80,024 | 800,024 |
| Bubble sort, kept after | 8,024 | 80,024 | not run |
| Bubble sort, made while running | 8,024 | 80,024 | not run |

Growth: quick sort was faster than merge sort at every size, about 1.2 to 3.4 times, and both grew much less than bubble sort. From 1,000 to 10,000 films bubble sort got about 140 to 150 times slower, close to the 100 that O(n squared) predicts, whereas quick sort and merge sort grew between 8 and 21 times, around the 13 that O(n log n) predicts. Moreover, the single steps jump around for the same reasons as in the first table (warm-up and the garbage collector), so I look at the trend.

Memory: every sort keeps the same thing at the end, one array of n references, which is 8 bytes per film plus 24 bytes for the array (8,024 bytes for 1,000 films). The films are not copied, only the references to them. Additionally, merge sort asked for 33 to 46 times more memory while it ran, because it makes new left, right and result arrays at every level, and this grows like n log n. Quick sort and bubble sort only made their one copy. Thus quick sort is faster here partly because the garbage collector has much less to clear. The small difference at 100,000 (791,800 against 800,024 bytes) is noise from the garbage collector.

Nevertheless, we keep merge sort in the program. It is stable, so films with the same title keep their order, and its worst case is still O(n log n). Quick sort can drop to O(n squared) with a bad pivot, and with at most a few hundred films in the cinema the difference is under a millisecond.

## Booking path benchmarks (card 472)

These are the numbers for Kushal's cards 463, 464, 473 and 474. The tests are in OptimisationBenchmarks.cs, which Divyesh wrote and Akilesh added to the test project for card 471, and I did not change them.

I ran them on 4 Dec 2026. The changes were not in dev yet, so I made a separate folder with git worktree and checked out each commit in turn with the benchmark file copied in. Additionally, for 473 I rebuilt CinemaBookingTestDb from that commit's cinema.sql, because 473 adds indexes. Moreover, each version was run 3 times in Debug and 3 times in Release with other programs closed and the charger in. All 9 tests passed in every run. The numbers are the average of my 3 runs, in ms.

S-01 and S-02 load a member's bookings 20 times (50 and 96 bookings). S-03 finds a member by email 20 times among 200 members. S-04 saves 50 bookings and S-05 cancels them. S-06 reads the taken seats of a full showing 20 times. B-01 to B-03 use the fake database.

Debug:

| Version | Commit | S-01 | S-02 | S-03 | S-04 | S-05 | S-06 | B-01 | B-02 | B-03 |
|---|---|---|---|---|---|---|---|---|---|---|
| before | 8b6c9d1 | 133.8 | 283.0 | 6.92 | 27.2 | 23.5 | 7.86 | 1.16 | 0.10 | 1.87 |
| after 463 | c23b32a | 159.3 | 211.6 | 6.68 | 26.9 | 22.0 | 5.84 | 0.18 | 0.09 | 1.78 |
| after 464 | 9465aaa | 126.4 | 274.0 | 7.42 | 64.0 | 67.2 | 7.46 | 1.08 | 0.10 | 1.76 |
| after 473 | fd5e511 | 126.6 | 259.6 | 7.55 | 38.3 | 37.7 | 8.13 | 1.08 | 0.10 | 2.01 |
| after 474 | f95c5ee | 18.3 | 42.9 | 11.7 | 61.1 | 63.4 | 15.3 | 1.17 | 0.14 | 1.87 |

Release:

| Version | Commit | S-01 | S-02 | S-03 | S-04 | S-05 | S-06 | B-01 | B-02 | B-03 |
|---|---|---|---|---|---|---|---|---|---|---|
| before | 8b6c9d1 | 210.6 | 315.6 | 6.97 | 32.9 | 28.6 | 6.40 | 0.58 | 0.19 | 1.92 |
| after 463 | c23b32a | 192.2 | 446.2 | 9.58 | 40.1 | 39.5 | 10.1 | 0.92 | 0.22 | 1.79 |
| after 464 | 9465aaa | 120.3 | 210.8 | 7.04 | 30.6 | 32.5 | 6.50 | 1.08 | 0.18 | 1.78 |
| after 473 | fd5e511 | 237.3 | 212.4 | 6.45 | 35.3 | 35.1 | 5.00 | 1.10 | 0.25 | 1.79 |
| after 474 | f95c5ee | 21.1 | 27.6 | 9.71 | 54.1 | 49.6 | 10.5 | 1.08 | 0.19 | 2.14 |

474 is the change that clearly helps. Loading a member's bookings went from 134 ms to 18 ms for 50 bookings and from 283 ms to 43 ms for 96 bookings in Debug, and it was about 10 times faster in Release. Before 474 the code ran one extra query for the seats of every booking, so 96 bookings meant 97 queries. Now it is 2.

Nevertheless, 463, 464 and 473 made no clear difference. With only 200 members and a few hundred bookings, SQL Server is quick anyway, hence 463 and the indexes from 473 should only matter with much more data. In addition to that, 464 does a bit more work so that the points are saved in the same step as the booking, so saving and cancelling are not faster. The 64 and 67 ms for 464 in Debug come from one slow first run of 128 ms.

One thing I cannot explain: after 474, S-03 to S-06 were about 1.5 to 2 times slower than at 473, even though 474 only changed how bookings are loaded. I ran 473 and 474 a second time and got the same, thus I told Divyesh.

To check this, I did a control run on 7 Dec 2026 in the order 473, 474, 473, 474, one after the other in Debug, and rebuilt CinemaBookingTestDb from cinema.sql before each run. If the slowdown came from the order of the runs or from the laptop warming up, the second 473 run would be slow too. All 9 tests passed in every run. Each number is one run, in ms.

| Run | Version | S-01 | S-02 | S-03 | S-04 | S-05 | S-06 |
|---|---|---|---|---|---|---|---|
| 1 | 473 | 235.9 | 292.3 | 8.68 | 43.3 | 38.8 | 7.31 |
| 2 | 474 | 19.1 | 25.9 | 16.4 | 65.3 | 57.6 | 11.4 |
| 3 | 473 | 194.8 | 305.1 | 8.59 | 46.5 | 32.8 | 7.71 |
| 4 | 474 | 17.2 | 29.5 | 11.3 | 54.5 | 68.1 | 13.3 |

Both 473 runs were fast and both 474 runs were slow for S-03 to S-06 (about 1.2 to 2 times), hence the slowdown follows 474 and not the order of the runs. Nevertheless, I still do not know the cause, because 474 does not change finding a member, saving, cancelling or reading taken seats. Also, it is only a few milliseconds for 20 or 50 calls, whereas S-01 and S-02 got about 10 times faster, thus 474 is still clearly worth keeping.

Moreover, the SQL numbers jump around a lot from run to run (S-01 before in Release went from 114 to 260 ms), because most of the time is waiting for SQL Server. Hence, Release is often not faster than Debug here, and I only trust a big change like 474.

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

## Prefix search: binary search against linear search (card 477)

Shankar Gokulsing. Card 477 (AB#477), benchmark B4.

I wanted to see how much faster `FilmService.SearchByTitlePrefix` (binary search on the sorted films, then a walk forward over the matches) is than a linear prefix search that looks at every film. The search is in `SortHelper.PrefixSearch`. The timing test is `tests/CinemaBooking.Tests/PrefixSearchBenchmarks.cs`.

### How it was measured

- Each test makes n films with random 8-letter titles. The random seed is fixed (477), so every run uses the same films.
- Each search uses a 4-letter prefix taken from a title that exists, so every search finds at least one film. There are 100 different prefixes, and a timing is for the 100 searches together.
- The linear search lists every film from the hash table and checks each title with `StartsWith`, like `FilmService` did before this card. It only counts the matches.
- The binary search is `SearchByTitlePrefix`, which also copies its matches into a new array.
- Each timing runs once to warm up (not counted), then 5 more times. The table shows the average of those 5 runs.
- "Titles compared" is counted inside the search (`LastPrefixComparisons`). The sort is not counted.
- The first binary search on a new service builds the sorted copy with the merge sort. It is timed once on its own, and it is a single measurement, not an average.
- The tests only run when `CINEMA_BENCHMARK` is set to 1, so the normal suite skips them. They check that both searches find the same number of films.
- Machine: my PC. Run on 6 Dec 2026 on `feature/shankar`, on top of commit `c76963b`, once in a Debug build and once in a Release build.

Commands used (PowerShell, from the repository folder):

```
$env:CINEMA_BENCHMARK = "1"
dotnet test tests\CinemaBooking.Tests --filter "FullyQualifiedName~PrefixSearchBenchmarks" --logger "console;verbosity=detailed"
dotnet test tests\CinemaBooking.Tests -c Release --filter "FullyQualifiedName~PrefixSearchBenchmarks" --logger "console;verbosity=detailed"
Remove-Item Env:CINEMA_BENCHMARK
```

### Results (Debug / Release)

| What | n = 1,000 | n = 10,000 | n = 100,000 |
|---|---|---|---|
| Linear prefix search, 100 searches (ms) | 6.0823 / 3.5019 | 33.3656 / 14.6196 | 425.8006 / 270.9665 |
| Binary prefix search, 100 searches (ms) | 0.0314 / 0.0163 | 0.0389 / 0.0194 | 0.0504 / 0.0504 |
| Binary search is this many times faster | 194 / 215 | 858 / 754 | 8,448 / 5,376 |
| Titles compared per search, linear | 1,000 | 10,000 | 100,000 |
| Titles compared per search, binary (average) | 12.0 | 15.4 | 18.9 |
| First binary search with the sort, once (ms) | 1.7243 / 0.9950 | 4.5459 / 5.5323 | 119.9206 / 111.5390 |

### What the numbers show

Number of comparisons: the linear search looks at every film, so it compares 1,000, 10,000 and 100,000 titles in each search. The binary search compares 12.0, 15.4 and 18.9. That is about 83, 649 and 5,291 times fewer. It matches the plan: about 10, 14 and 17 steps to find the first match, then one check for each match and one more to see the prefix has stopped matching. In these tests each prefix matched about one film.

Time: the linear search grows with n (O(n)). From 1,000 to 100,000 films it is 70 times slower in Debug and 77 times slower in Release. The binary search stays between 0.0163 and 0.0504 ms for 100 searches at every size, as O(log n) predicts. At 100,000 films the binary search is about 8,448 times faster in Debug and 5,376 times faster in Release.

Cost of the sort: the sorted copy is built once, by the first search after the films change. At 100,000 films that first search took 119.9 ms in Debug and 111.5 ms in Release, about the same as the merge sort times in the card 425 table above. Using the numbers in this table, the sort has paid for itself after about 14 to 41 searches, depending on the size and the build. In the program the copy is reused until a film is added or removed, so later searches do not pay for it again.

### Limits of these numbers

- The binary search times are a few hundredths of a millisecond for 100 searches, close to what the stopwatch can measure. Their small ups and downs (for example 0.0504 ms in both builds at 100,000) are noise, not a real change.
- The first-search time is one measurement, so it includes the time .NET needs to prepare the sort code. That is why Release was slower than Debug at 10,000 films (5.5323 ms against 4.5459 ms). Compare the trend, not one number.
- The linear search here only counts matches and does not copy them, which is a little kind to the linear search. It still lists every film each time, as the old code did.
- Every prefix matched about one film. I did not time prefixes that match many films. In that case the walk forward takes one check for each match, and an empty prefix returns every film, so it costs O(n).
- The linear times here are lower than the "Linear search" row in the card 425 table. That row times `SearchByTitle`, which makes a new lower-case string for every title, and this one does not.
- One PC, one run in Debug and one in Release. Times will be different on another PC, but the growth from one size to the next should be similar.

## Open addressing against the chained hash table (card 481)

For card 481 I wrote OpenAddressingTable.cs next to Kushal's chained HashTable. It keeps every item straight in three arrays (states, keys and values), it uses linear probing, a removed item leaves a deletion marker, and it resizes before it is more than half full (load 0.5). The pseudocode is in docs/design/open-addressing.md. Akilesh's 12 equivalence tests for card 483 give the same work to both tables and compare every answer, and all 12 passed (screenshots 481-openaddressing-green.png and 481-openaddressing-test-explorer.png).

I timed both tables with Akilesh's OpenAddressingBenchmarks on 11 Dec 2026, in Debug and in Release, with other programs closed and the charger in. Each table holds 10,000 int keys added in a fixed random order (seed 483), and each line is the average of 5 runs after 1 warm-up run. All 5 benchmarks passed in both builds.

```
$env:CINEMA_BENCHMARK = "1"
dotnet test tests\CinemaBooking.Tests --filter "FullyQualifiedName~OpenAddressingBenchmarks" --logger "console;verbosity=detailed"
dotnet test tests\CinemaBooking.Tests -c Release --filter "FullyQualifiedName~OpenAddressingBenchmarks" --logger "console;verbosity=detailed"
```

Average times in ms (Debug / Release):

| ID | Work | Open addressing | Chained HashTable |
|---|---|---|---|
| O-01 | Add 10,000 keys | 1.13 / 0.81 | 6.46 / 5.06 |
| O-02 | Find 10,000 keys | 0.153 / 0.084 | 0.287 / 0.158 |
| O-03 | Find 10,000 keys that are not there | 0.121 / 0.071 | 0.159 / 0.077 |
| O-04 | Remove 5,000 keys | 0.099 / 0.340 | 0.150 / 0.352 |
| O-05 | List 10,000 values | 0.080 / 0.061 | 0.297 / 0.386 |

What the numbers show: open addressing was faster or the same in every row. Adding was about 6 times faster, because the chained table makes a ChainList and an entry object for every item, whereas the open table only writes into arrays it already has. Moreover, finding a key was about 1.9 times faster and listing was 4 to 6 times faster, because the open table reads one array in order instead of following links from node to node. Nevertheless, finding a missing key and removing were close, since at load 0.5 a search for a missing key only looks at about 2 or 3 slots, and the chained table stops at the end of a short list too. The remove times in Release were higher than in Debug for both tables, so I treat that row as noise from the garbage collector and only compare the two tables in the same build.

The cost is memory: the open table must stay at most half full, so it has more empty slots than the chained table (which allows 0.75), and its speed depends on the load staying low. In addition to that, our tables only hold tens or hundreds of films, members and showings, where these differences are a few microseconds. Thus the open table stays an experiment next to HashTable, as the card says, and this result is written up for the report. Divyesh decides if it joins the real code path.

## Poster checks one by one against Parallel.ForEach (card 500)

For card 500 I wrote PosterCheck.cs for the admin film import. It checks every poster file: the file exists, it is a real JPG or PNG (it reads the first bytes) and it is at most 5 MB. CheckAllParallel does the same work as CheckAllOneByOne, but with Parallel.ForEach, and each thread writes only its own place in the results array. The pseudocode is in docs/design/poster-check.md, and the 6 tests went red first and then green (500-poster-check-red.png and 500-poster-check-green.png).

I timed both ways with PosterCheckBenchmarks on 11 Dec 2026, in Debug and in Release, on my laptop with 16 cores. The test makes real JPG files of 200 KB each, and each line is the average of 5 runs after 1 warm-up run. Both answers were the same, and both benchmarks passed in both builds.

```
$env:CINEMA_BENCHMARK = "1"
dotnet test tests\CinemaBooking.Tests --filter "FullyQualifiedName~PosterCheckBenchmarks" --logger "console;verbosity=detailed"
dotnet test tests\CinemaBooking.Tests -c Release --filter "FullyQualifiedName~PosterCheckBenchmarks" --logger "console;verbosity=detailed"
```

Average times in ms (Debug / Release):

| Posters | One by one | Parallel.ForEach |
|---|---|---|
| 18 | 1.86 / 1.55 | 1.35 / 1.57 |
| 500 | 54.97 / 50.52 | 25.63 / 30.17 |

At 500 posters Parallel.ForEach took about half the time (2.1 times faster in Debug and 1.7 times in Release). Nevertheless, it was not 16 times faster with 16 cores, because most of the work is opening files, and the threads wait for the disk more than they use the processor. At 18 posters both ways took about 1.5 ms, which is the same within the noise.

Honest result: at our size (about 18 posters, the number the card uses for our film list) parallel does not pay off, since both ways take under 2 ms and an admin would never notice. It only starts to help with hundreds of posters, so we keep it for a big import, and the answers are the same either way.

## Insertion sort for small pieces (card 480)

What was measured: the merge sort with one helper array (card 467) against the same merge sort with insertion sort for pieces under 16 films (card 480), sorting random films by title. Both sorts ran in the same test, on the same films, in the same session, in a Release build. Each time is the median of 7 runs after one warm up run. The test is `Benchmark_MergeSortWithAndWithoutInsertionSort` and runs only when `CINEMA_BENCHMARK=1`. I ran it twice.

| Films | Run | Without insertion sort (ms) | With insertion sort (ms) |
|---|---|---|---|
| 1,000 | 1 | 0.344 | 0.338 |
| 1,000 | 2 | 0.299 | 0.279 |
| 10,000 | 1 | 3.717 | 3.712 |
| 10,000 | 2 | 3.701 | 3.125 |
| 100,000 | 1 | 45.276 | 40.436 |
| 100,000 | 2 | 42.981 | 41.036 |

Average of the two runs: at 1,000 films 0.32 ms before and 0.31 ms after (about 4 percent faster), at 10,000 films 3.71 ms before and 3.42 ms after (about 8 percent faster), at 100,000 films 44.13 ms before and 40.74 ms after (about 8 percent faster).

Result: the sort with insertion sort was a little faster in every run, by about 4 to 8 percent on average. The gain is small, and the single run at 10,000 films in run 1 shows no difference, so a few percent is within the noise of one run. At 1,000 films a sort takes less than a millisecond, so the number is the least reliable. The time still grows like n log n, because insertion sort only runs on pieces of at most 15 films.

Memory: an array under 16 films now asks for one array (the copy) and no helper array. This is checked by `MergeSort_UnderTheCutoff_MakesNoHelperArray`.

Limit: the numbers come from one computer. Timings from other days or other computers are not comparable (Irwin's note on the 2x difference).
