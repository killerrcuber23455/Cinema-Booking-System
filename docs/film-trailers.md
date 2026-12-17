# Film trailers for the seed data (card 505)

Owner: Divyesh. Used by card 485 (seed data) and card 450 (the film page plays the trailer).

The seed films are now real films: 2 per genre, with age ratings 0, 12, 15 and 18.
Age rating follows the UK BBFC rating (U and PG are stored as 0, 12A as 12).

Every link below is the official trailer from the studio's own YouTube channel.
Checked on 4 Dec 2026 from Mauritius: the video plays with sound, it is not age-restricted,
and YouTube allows it to be embedded.

| id | title | genre | year | age | trailer |
|---|---|---|---|---|---|
| 1 | Paddington 2 | Adventure | 2017 | 0 | https://www.youtube.com/watch?v=sw7RElt-SvE |
| 2 | Jumanji: Welcome to the Jungle | Adventure | 2017 | 12 | https://www.youtube.com/watch?v=2QKg5SZ_35I |
| 3 | Free Guy | Comedy | 2021 | 12 | https://www.youtube.com/watch?v=X2m-08cOAbc |
| 4 | The Grand Budapest Hotel | Comedy | 2014 | 15 | https://www.youtube.com/watch?v=1Fg5iWmQjwk |
| 5 | Top Gun: Maverick | Action | 2022 | 12 | https://www.youtube.com/watch?v=qSqVVswa420 |
| 6 | Mad Max: Fury Road | Action | 2015 | 15 | https://www.youtube.com/watch?v=hEJnMQG9ev8 |
| 7 | The Shawshank Redemption | Drama | 1994 | 15 | https://www.youtube.com/watch?v=PLl99DlL6b4 |
| 8 | Green Book | Drama | 2018 | 12 | https://www.youtube.com/watch?v=QkZxoko_HC0 |
| 9 | Interstellar | Sci-Fi | 2014 | 12 | https://www.youtube.com/watch?v=2LqzF5WauAw |
| 10 | Blade Runner 2049 | Sci-Fi | 2017 | 15 | https://www.youtube.com/watch?v=gCcx85zbxz4 |
| 11 | A Quiet Place | Horror | 2018 | 15 | https://www.youtube.com/watch?v=WR7cc5t7tv8 |
| 12 | Evil Dead Rise | Horror | 2023 | 18 | https://www.youtube.com/watch?v=PelnoDkHrR8 |
| 13 | Toy Story 4 | Animation | 2019 | 0 | https://www.youtube.com/watch?v=wmiIUN-7qhE |
| 14 | Spider-Man: Into the Spider-Verse | Animation | 2018 | 0 | https://www.youtube.com/watch?v=g4Hbz2jLxvQ |
| 15 | La La Land | Romance | 2016 | 12 | https://www.youtube.com/watch?v=0pdqf4P9MB8 |
| 16 | Pride & Prejudice | Romance | 2005 | 0 | https://www.youtube.com/watch?v=Ur_DIHs92NM |
| 17 | Gone Girl | Thriller | 2014 | 18 | https://www.youtube.com/watch?v=2-_-1nJf8Vg |
| 18 | Knives Out | Thriller | 2019 | 12 | https://www.youtube.com/watch?v=qGqiHJTsRkQ |

## Notes for card 485

- Embed form for the website player: https://www.youtube.com/embed/VIDEO_ID (the part after v= above).
- Posters: keep our own plain poster files. Do not copy the official posters into the repo.
- Duration and description are not in this list: take them from the film's official page when filling the seed.
- The old invented titles are still used in data/films_sample.csv, seed/demo-seed.sql,
  src/CinemaBooking/DemoShowings.cs, tests/CinemaBooking.Tests/FilmSearchTests.cs,
  tests/CinemaBooking.Tests/ServiceTests.cs and some docs. Change the seed and the demo data;
  keep the test films as they are unless a test reads the seed file itself.
