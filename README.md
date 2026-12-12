# Cinema Booking and Membership System

[![build and test](https://github.com/killerrcuber23455/Cinema-Booking-System/actions/workflows/ci.yml/badge.svg)](https://github.com/killerrcuber23455/Cinema-Booking-System/actions/workflows/ci.yml)

A cinema booking and membership system for CST2550 at Middlesex University Mauritius. It handles films, showings, seat booking for guests and members, member tiers and points, and an age rule on film ratings. It is written in C# on .NET 10 with SQL Server (ADO.NET and EF Core) and tested with MSTest.

There are two front ends. The website (`src/CinemaBooking.Web`) is the one we use now. The Windows Forms app (`src/CinemaBooking`) is kept as it is and is not extended any more.

## What you need

- Windows (the app and the tests target net10.0-windows)
- The .NET 10 SDK
- SQL Server Express (the instance `localhost\SQLEXPRESS`) or LocalDB, and the `sqlcmd` tool
- Git

## Get the code and build it

```
git clone https://github.com/killerrcuber23455/Cinema-Booking-System.git
cd Cinema-Booking-System
dotnet build CinemaBooking.slnx
```

## Setup: config file

Each front end reads its own settings file. Copy the example file next to it and put your own values in it. Never commit `appsettings.json`.

- Website: copy `src/CinemaBooking.Web/appsettings.example.json` to `src/CinemaBooking.Web/appsettings.json`
- Windows app: copy `src/CinemaBooking/appsettings.example.json` to `src/CinemaBooking/appsettings.json`

In both files, set `ConnectionStrings:CinemaDb` to your database. For SQL Server Express it looks like this:

```
Server=localhost\SQLEXPRESS;Database=CinemaBooking;Trusted_Connection=True;TrustServerCertificate=True;
```

The example files use LocalDB (`(localdb)\MSSQLLocalDB`). Change it if you use Express.

The AI agent reads its settings from the `Ai` section (`ApiKey`, `Endpoint`, `Model`) of `appsettings.json`, through `AppConfig.GetAiSettings`. The Windows app example file has this section, with fake values. If you run the agent on the website, put the same section in `src/CinemaBooking.Web/appsettings.json`. Use your own free key (the default provider is Groq) and never commit it.
## Create the database

Make an empty database, then run the script on it:

```
sqlcmd -S localhost\SQLEXPRESS -E -Q "CREATE DATABASE CinemaBooking"
sqlcmd -S localhost\SQLEXPRESS -d CinemaBooking -E -b -i database\cinema.sql
```

`database\cinema.sql` builds the tables and the starting data (screens, films and showings). It wipes what is already in the database, so run it only on a database you can lose. Never run it on a database that holds data you want to keep.

## Run the website

```
dotnet run --project src/CinemaBooking.Web --launch-profile http
```

Then open http://localhost:5226 in a browser. The pages, css and javascript are plain files in `src/CinemaBooking.Web/wwwroot`, and the api answers under `/api`. For example, http://localhost:5226/api/films gives the film list as json.

The site reads the films and showings from the database once, when it starts. If the database is down, the site still starts, with empty lists. Fix the connection string and start it again.

## Run the Windows app

```
dotnet run --project src/CinemaBooking
```

The Windows app is frozen. It uses the same services and the same database as the website.

## How to use it

The website is growing step by step. It has the film list, film details, a seat map, booking (guest and member) and ticket pages. The my bookings, account and admin pages are being added this week. These are the rules of the system (they live in the services, so the website and the Windows app follow the same ones):

- Roles: guest, customer, staff and admin. A guest can browse, book and cancel. A customer has an account with bookings and points. Staff and admin manage films, showings and screens. Only an admin can create staff accounts and change roles.
- Sign up needs a name, an email, a phone number, a password of at least 8 characters, and a date of birth.
- Booking: choose a showing, then choose free seats. Two people can never get the same seat. A showing that has already started cannot be booked. A booking gets a reference, and a cancel gives the seats and the points back.
- Age rule: every film has an age rating. A member's age comes from the date of birth on the account. A guest types a date of birth when booking, and it is checked, not stored. A film with rating 0 is open to everyone.
- Tiers: Standard pays full price, Silver gets 5% off, Gold gets 10% off. Members earn points on each booking, and the tier follows the lifetime points.
- Three wrong passwords lock the account for 15 minutes.
## Run the tests

```
dotnet test CinemaBooking.slnx --verbosity minimal
```

Most tests need no database. The tests that talk to SQL Server need a separate TEST database and the `CINEMA_TEST_DB` setting. Without it they stop as skipped, not failed, which is what happens on GitHub (see the badge above).

Make the test database and point the tests at it (PowerShell):

```
sqlcmd -S localhost\SQLEXPRESS -E -Q "CREATE DATABASE CinemaBookingTestDb"
sqlcmd -S localhost\SQLEXPRESS -d CinemaBookingTestDb -E -b -i database\cinema.sql
$env:CINEMA_TEST_DB = "Server=localhost\SQLEXPRESS;Database=CinemaBookingTestDb;Trusted_Connection=True;TrustServerCertificate=True;Connect Timeout=60;"
```

Rules for the test database:

- Run `database\cinema.sql` on the TEST database only. It wipes the data. Run it again after every change to that file.
- Run the tests in the terminal. Do not run them at the same time in Test Explorer.
- A few timing tests are skipped on purpose. At the moment the full run gives 0 failed and 19 skipped.
- If the first run gives SQL timeouts, SQL Server Express may have gone to sleep. Run this once on the test database: `ALTER DATABASE CinemaBookingTestDb SET AUTO_CLOSE OFF`

## Project layout

- `src/CinemaBooking`: models, services, the data layer, our own data structures and algorithms, the AI helper, and the Windows app
- `src/CinemaBooking.Web`: the website (api controllers and the pages in `wwwroot`)
- `tests/CinemaBooking.Tests`: the MSTest project, with fake databases in `Fakes`
- `database`: `cinema.sql`, the script that builds the tables and the starting data
- `docs`: design notes, the test plan, timing results and the red/green test screenshots

The core data structures (hash table, seat grid, showing and member tables and so on) are our own code. The services only talk to the database through the `IDatabase` interface.

## ADO.NET and EF Core

The main data layer is ADO.NET (`Database.cs`), with parameterised SQL. A second data layer with EF Core is in `src/CinemaBooking/Data/Ef` (`EfDatabase`). The `DataAccess` setting in `appsettings.json` (`Ado` or `Ef`, `Ado` by default) lets `DatabaseFactory` choose one. Both sit behind the same `IDatabase` interface, so the services do not change. `EfDatabase` reads with EF Core and saves and cancels bookings in one transaction, and 15 methods (for example the film, member, showing and screen writes) still go through ADO.NET inside it. The details and the timings are in `docs/design/ado-vs-ef.md`.

## Branches

Work happens on a feature branch. A pull request into `dev` with a normal merge brings it in. Every push and pull request is built and tested by GitHub Actions (`.github/workflows/ci.yml`).
