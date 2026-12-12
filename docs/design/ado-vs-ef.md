# ADO.NET or EF Core: the same read written both ways

Owner: kushal (card 429)

The program can read its data in two ways. ADO.NET is the `Database` class: we write the SQL ourselves and read the answer column by column. EF Core is the `EfDatabase` class: we describe the tables once (in `CinemaDbContext`) and ask for the rows with C# code. This page puts the same read side by side: loading all the films (`LoadFilms`). Both give the same films, and the equivalence tests prove it field by field.

## The numbers

| | ADO.NET (`Database`) | EF Core (`EfDatabase`) |
|---|---|---|
| Lines in `LoadFilms` | 34 (30 without empty lines) | 13, plus 6 in the `ToFilm` helper |
| Where the SQL is | as text inside the C# code | no SQL text, the table and column names are written once in `CinemaDbContext` |
| Reading a column | by position, for example `reader.GetInt32(4)` | by name, for example `row.DurationMinutes` |
| Empty (null) values | one `IsDBNull` check for each of 3 columns | one `?? ""` for each of 3 columns |
| Time to load 1,000+ films | 40.8 ms | 93.2 ms |
| Extra set-up | none | the package, the row classes and the mapping, written once |

The times are the average of 5 loads after one warm-up load, on the test database on my computer. They will be a bit different on another computer, but the order should stay the same.

## Readability

The EF Core version is shorter, and a spelling mistake in a column name is caught when the program is built. In ADO.NET the SQL is only text, so a mistake is found when the SQL runs, and the column numbers must match the order of the columns in the `SELECT`. The price of EF Core is that we do not see the SQL it sends, so it is harder to know exactly what goes to the database. The ADO.NET version is longer, but everything it does is written in front of us.

## Why EF Core is slower here

We did not measure the parts, so this is what we think. EF Core builds a row object for each film and then we copy it into a `Film`, while ADO.NET builds the `Film` straight away. EF Core also does more work for each query, because it turns the C# query into SQL and checks the mapping. We use `AsNoTracking`, which already switches off the extra work of watching the rows for changes. At 41 ms and 93 ms both are fast enough for a cinema with a few hundred films. The difference would only matter with very big tables.

## What the program uses

`Database` stays the default. `DatabaseFactory` reads the `DataAccess` setting in `appsettings.json` (`Ado` or `Ef`) and gives one class or the other, and the rest of the program only knows `IDatabase`.

`EfDatabase` reads with EF Core, and it saves and cancels bookings with EF Core too: `SaveBooking` saves the booking and its seats with two `SaveChanges` calls inside one transaction, so if a seat is already taken everything is undone, and `CancelBooking` also works in one transaction. 15 methods still go through ADO.NET (the `_ado` object inside `EfDatabase`): `SaveFilm`, `UpdateFilm`, `DeleteFilm`, `SaveMember`, `UpdateMemberPoints`, `UpdateMemberDateOfBirth`, `ReferenceExists`, `GetBookingsForMember`, `FindBooking`, `SaveShowing`, `DeleteShowing`, `SaveScreen`, `GetShowingOccupancy`, `GetFilmSales` and `GetCancelledCount`.

The website's user repository (`IUserRepository`) stays on ADO.NET even when `DataAccess` is `Ef`.

## Run the booking tests on EF Core

The booking tests use ADO.NET by default. To run them on `EfDatabase`, set this in the terminal first, then run the tests:

    $env:CINEMA_TEST_DATA_ACCESS = "Ef"
    dotnet test CinemaBooking.slnx --verbosity minimal

Remove it afterwards with `Remove-Item Env:CINEMA_TEST_DATA_ACCESS` to go back to ADO.NET.

## Run the timing yourself

It needs `CINEMA_TEST_DB` set to the test database. The test adds its own 1,000 films and removes them at the end.

    $env:CINEMA_BENCHMARK = "1"
    dotnet test --filter "FullyQualifiedName~AdoVersusEfBenchmarks" --logger "console;verbosity=detailed"
