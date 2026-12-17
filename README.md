# Cinema Booking and Membership System

[![build and test](https://github.com/killerrcuber23455/Cinema-Booking-System/actions/workflows/ci.yml/badge.svg)](https://github.com/killerrcuber23455/Cinema-Booking-System/actions/workflows/ci.yml)

Ile Cinema, a cinema booking and membership system for CST2550 at Middlesex University Mauritius. It handles films, showings, seat booking for guests and members, member tiers and points, an age rule on film ratings, a staff desk, an admin area and a chat assistant. It is written in C# on .NET 10 with SQL Server (ADO.NET and EF Core) and tested with MSTest.

There are two front ends. The website (`src/CinemaBooking.Web`) is the one to mark. The Windows Forms app (`src/CinemaBooking`) is kept as it is. It uses the same services and database, and is only needed to make the first admin when the sample data is not used (step 5).

- The report: [`docs/report/report.pdf`](docs/report/report.pdf)
- The demo video: [`docs/media/video/Cinema-Booking-Demo.mp4`](docs/media/video/Cinema-Booking-Demo.mp4)

## What you need

- Windows (the app and the tests target net10.0-windows)
- The .NET 10 SDK
- SQL Server LocalDB (`(localdb)\MSSQLLocalDB`, comes with Visual Studio) or SQL Server Express, and SSMS or the `sqlcmd` tool
- Git
- Optional: a free Groq API key for the chat assistant, and a free TMDB token for real posters. The site works without both (see step 3).

## 1. Get the code and build it

```
git clone https://github.com/killerrcuber23455/Cinema-Booking-System.git
cd Cinema-Booking-System
dotnet build CinemaBooking.slnx
```

## 2. Create the database

**With SSMS (SQL Server Management Studio).**
1. Connect to `(localdb)\MSSQLLocalDB` (or `localhost\SQLEXPRESS` if you use Express).
2. Right click Databases, then New Database, and call it `CinemaBooking`.
3. File, Open, File, and open `database\cinema.sql`. Pick `CinemaBooking` in the database list at the top and press Execute.
4. Do the same with `database\sample_data.sql` (below), again on `CinemaBooking`.

**Or with sqlcmd** (LocalDB shown, for Express use `-S localhost\SQLEXPRESS`):

```
sqlcmd -S "(localdb)\MSSQLLocalDB" -E -Q "CREATE DATABASE CinemaBooking"
sqlcmd -S "(localdb)\MSSQLLocalDB" -d CinemaBooking -E -b -i database\cinema.sql
```

`database\cinema.sql` builds all the tables and adds the two screens (8 rows of 12 seats each). The script wipes what is already in the database, so run it only on a database you can lose.

Then add the sample films and a week of showings, so there is something to book straight away:

```
sqlcmd -S "(localdb)\MSSQLLocalDB" -d CinemaBooking -E -b -i database\sample_data.sql
```

`database\sample_data.sql` adds 8 films and 42 showings: 7 days from today, at 13:00, 17:00 and 21:00 on both screens. The dates are worked out when you run it, so they are never in the past. It also adds three demo accounts (see step 5), and it refuses to run on a database that already has films, showings or accounts. To get fresh dates later, run `cinema.sql` and then `sample_data.sql` again.

## 3. The settings files and the API keys

Each front end reads its own `appsettings.json`. These files are in `.gitignore`, so no key is ever in the repo. Copy each example file next to it:

```
copy src\CinemaBooking.Web\appsettings.example.json src\CinemaBooking.Web\appsettings.json
copy src\CinemaBooking\appsettings.example.json src\CinemaBooking\appsettings.json
```

Then open the website's file, `src/CinemaBooking.Web/appsettings.json`, and make it look like this (put your own values in place of the text in capitals):

```json
{
  "ConnectionStrings": {
    "CinemaDb": "Server=(localdb)\\MSSQLLocalDB;Database=CinemaBooking;Trusted_Connection=True;"
  },
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning"
    }
  },
  "AllowedHosts": "*",
  "Tmdb": {
    "ApiKey": "YOUR_TMDB_READ_ACCESS_TOKEN"
  },
  "Ai": {
    "Endpoint": "https://api.groq.com/openai/v1/chat/completions",
    "Model": "openai/gpt-oss-120b",
    "ApiKey": "YOUR_GROQ_API_KEY"
  }
}
```

The `CinemaDb` line above is for LocalDB, the same as the example files. For SQL Server Express use `Server=localhost\\SQLEXPRESS;Database=CinemaBooking;Trusted_Connection=True;TrustServerCertificate=True;` instead. In the Windows app's file, `src/CinemaBooking/appsettings.json`, only the `CinemaDb` line must be right.

**The database (needed).** `ConnectionStrings:CinemaDb` must point at the database from step 2. If it is wrong, the site still starts but the lists are empty. Fix it and start the site again.

**The chat assistant (optional), a Groq key.**
1. Make a free account on https://console.groq.com (Groq, not Grok from xAI).
2. Go to API Keys, make a key and copy it into `Ai:ApiKey`.
3. Keep `Endpoint` and `Model` as shown above.

Without a key, the chat says the assistant is off and the rest of the site works as normal. The free plan has a limit per minute and per day (see console.groq.com). When the limit is reached the chat says "the AI is busy, please wait a minute and try again". That message comes from Groq, it is not a fault in the site.

**Real posters and films now playing (optional), a TMDB token.**
1. Make a free account on https://www.themoviedb.org.
2. Go to Settings, then API, and ask for an API key (personal use).
3. Copy the long **API Read Access Token** (it starts with `eyJ`) into `Tmdb:ApiKey`. The short "API Key" does not work here, the site sends the token as a Bearer token.

Without it, the films show the poster art drawn by the site and the "now playing" button in the admin area says the key is missing. How to load the posters is at the end of step 5.

Never commit `appsettings.json` and never paste a key in an issue or a chat.

## 4. Run the website

```
dotnet run --project src/CinemaBooking.Web --launch-profile http
```

Open http://localhost:5226 in a browser. The api answers under `/api`, for example http://localhost:5226/api/films gives the film list as json.

## 5. Sign in

If you ran `sample_data.sql` in step 2, these demo accounts are ready. They all use the password `Demo2550!`:

| Role | Email | What it can do |
| --- | --- | --- |
| Admin | `admin@ilecinema.test` | everything, including films, staff accounts and the assistant switch |
| Staff | `staff@ilecinema.test` | the desk: check bookings, showings and members |
| Member | `member@ilecinema.test` | book with Silver tier prices, 150 points to spend, my bookings and account |

These accounts exist only in your own local database. Change the passwords (Account page) if the database is ever shared.

You can also sign up for a new member account on the welcome page, or continue as a guest with no account.

Without the sample data, make the first admin with the Windows app: run `dotnet run --project src/CinemaBooking`, click the first admin button on the start window (it shows only while the database has no admin), type an email and a password of at least 8 characters, and close the app. Then sign in on the website with it. After this, only an admin can make more staff or admin accounts.

### Real posters (optional, needs the TMDB token)

The sample films come without poster pictures, so the film cards show the site's drawn artwork. To load the real posters:
1. Put your TMDB token in `Tmdb:ApiKey` in `src/CinemaBooking.Web/appsettings.json` (step 3) and start the website again.
2. Sign in as the admin, open the admin area (`/admin.html`), go to the **Films** tab and press **Refresh from TMDB**.
3. Wait for the message. It says how many films were added and how many posters were found.

The button adds the films now playing on TMDB, and it also looks up a poster for every film that has none, by title and year, up to 40 at a time. The pictures are saved in `src/CinemaBooking.Web/wwwroot/posters` on your own computer. Films you add this way have no showings until an admin adds some in the **Showings** tab, so they do not appear on the films page until then. If the message says the key is missing, the token is not set or the site was not restarted. Without the token, everything else works and only the posters stay as drawn artwork.

## 6. A walk through the website

**The welcome page (`/`)** has three ways in:
- **Sign in** with an account.
- **Sign up** for a member account: name, email, phone, a password of at least 8 characters and a date of birth.
- **Continue as a guest**: type a date of birth. It is only used to check the age ratings and is not stored.

**As a guest or a member:**
1. **Films**: the films that have showings, with search, genre filters and the age rating. Films you are too young for are greyed out.
2. **Film page**: click a film to see its details, the trailer and its showings.
3. **Seats**: pick a showing, then pick free seats on the seat map (8 rows of 12). Seats already taken cannot be picked, and two people can never get the same seat.
4. **Details**: a guest types a name, email and phone. A member is filled in already and can use points for money off. The total, the tier discount and the points are worked out on the server.
5. **Ticket**: the booking reference (`CB-XXXXXX`) and the seats. Keep the reference.
6. **My bookings** (`/bookings.html`): a member sees their bookings. A guest finds a booking with the reference and email. Both can cancel a showing that has not started, which gives the seats and the points back.
7. **Account** (`/account.html`, click the avatar): a member sees their tier and points and can change the password. Sign out is here.

**The chat assistant** (the button at the bottom right on every page except the welcome page) answers questions about films, showings, seats and the member's own bookings and points, and can suggest seats. It never books by itself: it shows a card, and the booking only happens after the person presses the button and confirms on the details page. A clear request works best, for example "Book 2 seats for Jumanji at 18:30 tonight". After 5 steps without an answer it stops and says to use the screens. Signing in or out clears the chat.

**As staff or admin** (the avatar has a ring, and the admin area is at `/admin.html`):
- **Overview** (admin): bookings by hour, the latest bookings and today's showings.
- **Check a booking**: find a booking by its reference at the desk.
- **Films** (admin): add, edit and delete films, upload films from a `.csv` file (try `data/real_films_with_trailers.csv`), and add the films now playing from TMDB.
- **Showings**: add a showing (film, screen, day, time and price) and delete one. Two showings on the same screen at the same time are refused.
- **Members**: search the members (a typed name or email, typos are allowed) and see their tier and points.
- **Tier rules**: see the Standard, Silver and Gold rules.
- **Staff accounts** (admin): make staff and admin accounts and change roles.
- **Assistant** (admin): turn the chat assistant on or off and see what it did lately. In admin mode the chat can also propose a new showing or a new price as a card, and it is only saved when the admin confirms.

**A quick test:** with the sample data from step 2, continue as a guest, open a film, pick a showing that has not started yet and book a seat. Keep the reference. Sign out, sign in as `staff@ilecinema.test` and look the reference up in "Check a booking". Then sign in as `member@ilecinema.test` and book again to see the Silver discount and the points.

## 7. The rules of the system

These live in the services, so the website and the Windows app follow the same rules.

- Roles: guest, customer (member), staff and admin. Only an admin can create staff accounts and change roles.
- A showing that has already started cannot be booked or cancelled.
- Age rule: every film has an age rating. A member's age comes from the account, a guest's from the date of birth typed at the start. A film rated 0 is open to everyone.
- Tiers: Standard pays full price, Silver gets 5% off, Gold gets 10% off. Members earn points on each booking, and the tier follows the lifetime points.
- Three wrong passwords lock the account for 15 minutes.

## 8. Run the tests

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
- A few timing tests are skipped on purpose.
- If the first run gives SQL timeouts, SQL Server Express may have gone to sleep. Run this once on the test database: `ALTER DATABASE CinemaBookingTestDb SET AUTO_CLOSE OFF`

## Project layout

- `src/CinemaBooking`: models, services, the data layer, our own data structures and algorithms, the AI assistant, and the Windows app
- `src/CinemaBooking.Web`: the website (api controllers and the pages, css and javascript in `wwwroot`)
- `tests/CinemaBooking.Tests`: the MSTest project, with fake databases in `Fakes`
- `database`: `cinema.sql`, the script that builds the tables, `sample_data.sql` with the sample films and showings, and the migrations
- `data`: sample film files for the admin upload
- `docs`: the report, the demo video, design notes, decisions, minutes, charts, the test plan, timing results and the red/green test screenshots. `docs/STRUCTURE.md` explains every folder.

The core data structures (hash table, seat grid, showing and member tables, AVL tree, graph and so on) are our own code. The services only talk to the database through the `IDatabase` interface.

## ADO.NET and EF Core

The main data layer is ADO.NET (`Database.cs`), with parameterised SQL. A second data layer with EF Core is in `src/CinemaBooking/Data/Ef` (`EfDatabase`). The `DataAccess` setting in `appsettings.json` (`Ado` or `Ef`, `Ado` by default) lets `DatabaseFactory` choose one. Both sit behind the same `IDatabase` interface, so the services do not change. `EfDatabase` reads with EF Core and saves and cancels bookings in one transaction, and 15 methods (for example the film, member, showing and screen writes) still go through ADO.NET inside it. The details and the timings are in `docs/design/ado-vs-ef.md`.

## Branches

Work happens on a feature branch. A pull request into `dev` brings it in, and `dev` is merged into `main` at the end. Every push and pull request is built and tested by GitHub Actions (`.github/workflows/ci.yml`).
