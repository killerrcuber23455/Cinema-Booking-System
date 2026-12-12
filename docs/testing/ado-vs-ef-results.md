# ADO.NET and EF Core test runs (card 431)

The booking and database tests pick their database class in `TestDatabase.cs`. By default it is the ADO.NET `Database` class. When the environment variable `CINEMA_TEST_DATA_ACCESS` is set to `Ef` the same tests run against `EfDatabase` (EF Core). Both runs used the same test database (CinemaBookingTest) and the whole suite, run on 12 Dec 2026 on feature/akilesh with origin/dev merged.

| Run | Setting | Total | Passed | Failed | Skipped | Duration |
|---|---|---|---|---|---|---|
| 1 | ADO.NET (default) | 2233 | 2206 | 0 | 27 | 75.6 s |
| 2 | EF Core (`CINEMA_TEST_DATA_ACCESS=Ef`) | 2233 | 2206 | 0 | 27 | 69.4 s |

The 27 skipped tests are the benchmarks, which only run when `CINEMA_BENCHMARK=1` is set.

## Result

The same 2206 tests pass with both. No test gave a different answer on EF Core, so there is nothing new for the bug log.

Screenshots: `screenshots/431-ado-run.png` and `screenshots/431-ef-run.png`.

## How to repeat it

```
dotnet test tests\CinemaBooking.Tests
$env:CINEMA_TEST_DATA_ACCESS = "Ef"
dotnet test tests\CinemaBooking.Tests
Remove-Item Env:CINEMA_TEST_DATA_ACCESS
```
