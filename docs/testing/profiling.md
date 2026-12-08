# Profiling and debugging (card 494)

Akilesh Sookhareea, 5 Dec 2026. Visual Studio, on my own PC. All three tools were used on the merge sort test from SortPerformanceTests.cs.

## CPU Usage

I profiled the test MergeSort_RandomFilms_SortedAndTimed with 100,000 films. I used the Release build (the same build as the finished program), right-clicked the 100000 row in Test Explorer and chose Profile, then CPU Usage.

![CPU Usage report](screenshots/494-cpu-usage.png)

The merge sort took 33.8% of the whole test run (1659 ms of 4910 ms). Most of its own time is in SortHelper.Merge, 11.3% by itself and 25.3% with the calls inside it. The rest of the sort time is copying the arrays (CopyRange, 8.1%) and comparing the titles (Compare, 7.8%, and 4.2% of that is the .NET string comparison), so the work is in the merging and not in the calls that start it.

Two rows from the .NET library (system.private.corelib) have 15.5% and 16.2% of their own time. I did not look into what they are, so I do not say what the cause is.

I first profiled the test without choosing a size, and that report (2467 ms) had Merge at 26.5% by itself. I did not use it, because I could not tell which size it covered. The numbers above are from the second run.

## Memory Usage

I took one snapshot of the same test with 100,000 films. This time I used the Debug build and a breakpoint on the line after the timing runs. I right-clicked the 100000 row in Test Explorer, chose Debug, and at the breakpoint clicked Take Snapshot in Diagnostic Tools (Memory Usage). I switched off Show Just My Code so the strings show.

![Memory Usage snapshot](screenshots/494-memory-usage.png)

The heap had 226,283 objects and 14,243,800 bytes (about 14.2 MB). The biggest types were String (103,768 objects, 4,489,536 bytes) and our Film (100,000 objects, 6,400,000 bytes by themselves, 64 bytes each). With the title string each film holds, the 100,000 films take 10,400,072 bytes, which is about 73% of the heap. I did not check what the other 3,768 strings are.

My first snapshot had only 1,000 films, because the breakpoint stops once for each size and I took it at the first stop. I took it again at the 100,000 stop and did not use the first one.

## Debugger

I debugged the test MergeSort_ByTitle_SortsAToZ (4 films, from card 423) in a Debug build. I put a breakpoint on line 75 of SortHelper.cs, the first line inside Merge (it makes the new array for the result), and chose Debug on the test in Test Explorer. Visual Studio stopped on that line. I added left.Length and right.Length to the Watch window and opened the Call Stack.

![Debugger stopped in Merge](screenshots/494-debugger.png)

Both left.Length and right.Length were 1, so the first time it stopped, Merge was joining two arrays of one film each, the smallest merge. The Call Stack from top to bottom was Merge (line 75), MergeSort (line 26), MergeSort (line 23) and the test itself (line 55). MergeSort shows twice because it calls itself: 4 films are cut into 2 and 2, then into 1 and 1, and the merging starts from the smallest pieces. I pressed Shift+F5 to stop and removed the breakpoint, so SortHelper.cs is not changed.

## Remote debugging

We did not use remote debugging, because each of us works on one machine.
