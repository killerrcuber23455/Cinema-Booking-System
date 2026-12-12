-- demo data so a booking can be saved while the program does not save films and showings itself yet (owner: divyesh)
-- run once on the CinemaBooking database, it is safe to run again
-- the films are the 18 real films of data/real_films_with_trailers.csv (with their trailer links), the showings use the same numbers as DemoShowings.cs
USE CinemaBooking;
GO

IF NOT EXISTS (SELECT 1 FROM films WHERE id = 1)
    INSERT INTO films (id, title, genre, [year], duration_minutes, age_rating, description, poster_file, trailer_url)
    VALUES (1, N'Jumanji: Welcome to the Jungle', N'Adventure', 2017, 119, 12, N'Four teenagers are pulled into a video game jungle adventure', N'jumanji_welcome_to_the_jungle.jpg', N'https://www.youtube.com/watch?v=2QKg5SZ_35I');
IF NOT EXISTS (SELECT 1 FROM films WHERE id = 2)
    INSERT INTO films (id, title, genre, [year], duration_minutes, age_rating, description, poster_file, trailer_url)
    VALUES (2, N'The Revenant', N'Adventure', 2015, 156, 15, N'A frontiersman fights to survive after a bear attack and betrayal', N'the_revenant.jpg', N'https://www.youtube.com/watch?v=LoebZZ8K5N0');
IF NOT EXISTS (SELECT 1 FROM films WHERE id = 3)
    INSERT INTO films (id, title, genre, [year], duration_minutes, age_rating, description, poster_file, trailer_url)
    VALUES (3, N'Paddington 2', N'Comedy', 2017, 103, 0, N'Paddington is sent to prison by mistake and tries to clear his name', N'paddington_2.jpg', N'https://www.youtube.com/watch?v=52x5HJ9H8DM');
IF NOT EXISTS (SELECT 1 FROM films WHERE id = 4)
    INSERT INTO films (id, title, genre, [year], duration_minutes, age_rating, description, poster_file, trailer_url)
    VALUES (4, N'The Hangover', N'Comedy', 2009, 100, 15, N'Three friends wake up after a bachelor party and cannot find the groom', N'the_hangover.jpg', N'https://www.youtube.com/watch?v=TZc39afdeXU');
IF NOT EXISTS (SELECT 1 FROM films WHERE id = 5)
    INSERT INTO films (id, title, genre, [year], duration_minutes, age_rating, description, poster_file, trailer_url)
    VALUES (5, N'Top Gun: Maverick', N'Action', 2022, 130, 12, N'A veteran pilot trains young graduates for a dangerous mission', N'top_gun_maverick.jpg', N'https://www.youtube.com/watch?v=qSqVVswa420');
IF NOT EXISTS (SELECT 1 FROM films WHERE id = 6)
    INSERT INTO films (id, title, genre, [year], duration_minutes, age_rating, description, poster_file, trailer_url)
    VALUES (6, N'John Wick', N'Action', 2014, 101, 18, N'A retired hitman hunts the men who wronged him', N'john_wick.jpg', N'https://www.youtube.com/watch?v=2AUmvWm5ZDQ');
IF NOT EXISTS (SELECT 1 FROM films WHERE id = 7)
    INSERT INTO films (id, title, genre, [year], duration_minutes, age_rating, description, poster_file, trailer_url)
    VALUES (7, N'Forrest Gump', N'Drama', 1994, 142, 12, N'A kind man lives through decades of American history', N'forrest_gump.jpg', N'https://www.youtube.com/watch?v=bLvqoHBptjg');
IF NOT EXISTS (SELECT 1 FROM films WHERE id = 8)
    INSERT INTO films (id, title, genre, [year], duration_minutes, age_rating, description, poster_file, trailer_url)
    VALUES (8, N'The Shawshank Redemption', N'Drama', 1994, 142, 15, N'Two prisoners build a lasting friendship over many years', N'the_shawshank_redemption.jpg', N'https://www.youtube.com/watch?v=PLl99DlL6b4');
IF NOT EXISTS (SELECT 1 FROM films WHERE id = 9)
    INSERT INTO films (id, title, genre, [year], duration_minutes, age_rating, description, poster_file, trailer_url)
    VALUES (9, N'Interstellar', N'Sci-Fi', 2014, 169, 12, N'Astronauts travel through a wormhole to find a new home for humanity', N'interstellar.jpg', N'https://www.youtube.com/watch?v=zSWdZVtXT7E');
IF NOT EXISTS (SELECT 1 FROM films WHERE id = 10)
    INSERT INTO films (id, title, genre, [year], duration_minutes, age_rating, description, poster_file, trailer_url)
    VALUES (10, N'Blade Runner 2049', N'Sci-Fi', 2017, 164, 15, N'A young blade runner uncovers a secret that could change society', N'blade_runner_2049.jpg', N'https://www.youtube.com/watch?v=gCcx85zbxz4');
IF NOT EXISTS (SELECT 1 FROM films WHERE id = 11)
    INSERT INTO films (id, title, genre, [year], duration_minutes, age_rating, description, poster_file, trailer_url)
    VALUES (11, N'A Quiet Place', N'Horror', 2018, 90, 15, N'A family must live in silence to hide from deadly creatures', N'a_quiet_place.jpg', N'https://www.youtube.com/watch?v=WR7cc5t7tv8');
IF NOT EXISTS (SELECT 1 FROM films WHERE id = 12)
    INSERT INTO films (id, title, genre, [year], duration_minutes, age_rating, description, poster_file, trailer_url)
    VALUES (12, N'Hereditary', N'Horror', 2018, 127, 18, N'A family is haunted by dark secrets after a death', N'hereditary.jpg', N'https://www.youtube.com/watch?v=V6wWKNij_1M');
IF NOT EXISTS (SELECT 1 FROM films WHERE id = 13)
    INSERT INTO films (id, title, genre, [year], duration_minutes, age_rating, description, poster_file, trailer_url)
    VALUES (13, N'Inside Out 2', N'Animation', 2024, 96, 0, N'Riley meets new emotions as she becomes a teenager', N'inside_out_2.jpg', N'https://www.youtube.com/watch?v=LEjhY15eCx0');
IF NOT EXISTS (SELECT 1 FROM films WHERE id = 14)
    INSERT INTO films (id, title, genre, [year], duration_minutes, age_rating, description, poster_file, trailer_url)
    VALUES (14, N'Coco', N'Animation', 2017, 105, 0, N'A boy travels to the Land of the Dead to learn a family secret', N'coco.jpg', N'https://www.youtube.com/watch?v=xlnPHQ3TLX8');
IF NOT EXISTS (SELECT 1 FROM films WHERE id = 15)
    INSERT INTO films (id, title, genre, [year], duration_minutes, age_rating, description, poster_file, trailer_url)
    VALUES (15, N'La La Land', N'Romance', 2016, 128, 12, N'A jazz pianist and an actress chase their dreams in Los Angeles', N'la_la_land.jpg', N'https://www.youtube.com/watch?v=0pdqf4P9MB8');
IF NOT EXISTS (SELECT 1 FROM films WHERE id = 16)
    INSERT INTO films (id, title, genre, [year], duration_minutes, age_rating, description, poster_file, trailer_url)
    VALUES (16, N'Pride & Prejudice', N'Romance', 2005, 129, 0, N'Elizabeth Bennet and Mr Darcy overcome pride and first impressions', N'pride_prejudice.jpg', N'https://www.youtube.com/watch?v=Ur_DIHs92NM');
IF NOT EXISTS (SELECT 1 FROM films WHERE id = 17)
    INSERT INTO films (id, title, genre, [year], duration_minutes, age_rating, description, poster_file, trailer_url)
    VALUES (17, N'Se7en', N'Thriller', 1995, 127, 18, N'Two detectives hunt a killer who uses the seven deadly sins', N'se7en.jpg', N'https://www.youtube.com/watch?v=KPOuJGkpblk');
IF NOT EXISTS (SELECT 1 FROM films WHERE id = 18)
    INSERT INTO films (id, title, genre, [year], duration_minutes, age_rating, description, poster_file, trailer_url)
    VALUES (18, N'Knives Out', N'Thriller', 2019, 130, 12, N'A detective investigates the death of a wealthy novelist', N'knives_out.jpg', N'https://www.youtube.com/watch?v=qGqiHJTsRkQ');
GO

IF NOT EXISTS (SELECT 1 FROM showings WHERE id = 1)
    INSERT INTO showings (id, film_id, screen_id, starts_at, price)
    VALUES (1, 1, 1, DATEADD(MINUTE, 840, DATEADD(DAY, 1, CAST(CAST(GETDATE() AS DATE) AS DATETIME2))), 200);
IF NOT EXISTS (SELECT 1 FROM showings WHERE id = 2)
    INSERT INTO showings (id, film_id, screen_id, starts_at, price)
    VALUES (2, 1, 2, DATEADD(MINUTE, 1110, DATEADD(DAY, 1, CAST(CAST(GETDATE() AS DATE) AS DATETIME2))), 250);
IF NOT EXISTS (SELECT 1 FROM showings WHERE id = 3)
    INSERT INTO showings (id, film_id, screen_id, starts_at, price)
    VALUES (3, 1, 1, DATEADD(MINUTE, 1200, DATEADD(DAY, 2, CAST(CAST(GETDATE() AS DATE) AS DATETIME2))), 250);
IF NOT EXISTS (SELECT 1 FROM showings WHERE id = 4)
    INSERT INTO showings (id, film_id, screen_id, starts_at, price)
    VALUES (4, 2, 1, DATEADD(MINUTE, 960, DATEADD(DAY, 1, CAST(CAST(GETDATE() AS DATE) AS DATETIME2))), 200);
IF NOT EXISTS (SELECT 1 FROM showings WHERE id = 5)
    INSERT INTO showings (id, film_id, screen_id, starts_at, price)
    VALUES (5, 3, 2, DATEADD(MINUTE, 1260, DATEADD(DAY, 1, CAST(CAST(GETDATE() AS DATE) AS DATETIME2))), 250);
IF NOT EXISTS (SELECT 1 FROM showings WHERE id = 6)
    INSERT INTO showings (id, film_id, screen_id, starts_at, price)
    VALUES (6, 4, 1, DATEADD(MINUTE, 1140, DATEADD(DAY, 1, CAST(CAST(GETDATE() AS DATE) AS DATETIME2))), 250);
IF NOT EXISTS (SELECT 1 FROM showings WHERE id = 7)
    INSERT INTO showings (id, film_id, screen_id, starts_at, price)
    VALUES (7, 5, 2, DATEADD(MINUTE, 1200, DATEADD(DAY, 1, CAST(CAST(GETDATE() AS DATE) AS DATETIME2))), 300);
GO
