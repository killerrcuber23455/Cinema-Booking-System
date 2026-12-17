# CI pipeline (card 489)

Irwin Chinathoo (Tester 2). Card 489.

The pipeline is in .github/workflows/ci.yml, which Divyesh wrote. It runs on GitHub Actions on every push to main, dev, the feature branches and krishna, and on every pull request into main or dev. It uses a Windows machine, because the program and the tests are built for net10.0-windows.

It does the same steps every time: it gets the code, installs .NET 10, restores the packages, builds the solution in Release, runs the whole MSTest project, and keeps the test results file (test-results.trx) so it can be downloaded from the run page. If any test fails, the run goes red and the pull request shows a red cross.

A full run takes about 1 minute 20 seconds. Most of that is setting up, the restore takes about 32 seconds and the build about 12 seconds, while the tests themselves only take about 13 seconds.

## What it skips and why

GitHub's machine has no SQL Server and no CINEMA_TEST_DB setting. Every test class that opens a real database checks for CINEMA_TEST_DB first, and when it is missing the test stops as Inconclusive. Hence it is shown as skipped, not failed, and none of these classes had to be taken out of the run. The classes that skip on CI are:

- DatabaseBookingSeatsTests
- DatabaseFilmTests
- DatabaseFilmTrailerTests
- DatabaseIndexTests
- DatabaseScreenTests
- DatabaseShowingTests
- DatabaseUserTests
- UserRepositoryTests
- CancelBookingTests (it books and cancels on the real test database)

In addition to that, AvlTreeBenchmarks skips because it only runs when CINEMA_BENCHMARK is set to 1. Thus these tests still have to be run on a PC with the test database, which I do after every merge.

## Runs

| Date | Commit | Result | Tests | Time |
|---|---|---|---|---|
| 7 Dec 2026 | 7e7fe51 (dev merged into feature/irwin) | green | 1394 total, 1280 passed, 0 failed, 114 skipped | 1m 19s |
| 7 Dec 2026 | 60257ba (one test broken on purpose) | red | 1394 total, 1279 passed, 1 failed, 114 skipped | 1m 23s |
| 7 Dec 2026 | 5d02976 (test put back) | green | 0 failed | 1m 15s |

On my own PC with the test database, the same commit gave 1394 total, 1390 passed, 0 failed and only 4 skipped (the AVL benchmarks). So the 110 extra skipped tests on CI are exactly the database tests.

To see the pipeline fail, I changed HASH-04 in HashTableTests.cs (Add_ThreeFilms_CountIsThree) to expect 4 films instead of 3 and pushed it. The run went red with "Assert.AreEqual failed. Expected:<4>. Actual:<3>." and the pull request showed "All checks have failed". Then I put the 3 back and pushed again, and the run was green again.

Screenshots: ci-green.png (the green run with every step) and ci-red.png (the pull request with the red run after the green one).
