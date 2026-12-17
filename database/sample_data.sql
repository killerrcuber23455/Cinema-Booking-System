-- adds sample films and a week of showings so the site has something to book on the first run (owner: divyesh)
-- run it once, after cinema.sql, on the main database
-- it also adds three demo accounts so a marker can sign in straight away (the logins are in README.md)
-- the showings start from today, so they are never in the past whatever day this is run

IF EXISTS (SELECT 1 FROM films) OR EXISTS (SELECT 1 FROM showings) OR EXISTS (SELECT 1 FROM users)
BEGIN
    -- a second run would clash with the ids, and a database that already has data is left as it is.
    -- NOEXEC skips every batch after this one, RETURN alone would only stop this batch
    RAISERROR('films, showings or accounts already exist, sample_data.sql was not run', 16, 1);
    SET NOEXEC ON;
END
GO

INSERT INTO films (id, title, genre, [year], duration_minutes, age_rating, description, trailer_url) VALUES
(1, 'Jumanji: Welcome to the Jungle', 'Adventure', 2017, 119, 12, 'Four students are pulled into a video game jungle', 'https://www.youtube.com/watch?v=2QKg5SZ_35I'),
(2, 'Paddington 2', 'Comedy', 2017, 103, 0, 'Paddington looks for the perfect present for his aunt', 'https://www.youtube.com/watch?v=52x5HJ9H8DM'),
(3, 'Top Gun: Maverick', 'Action', 2022, 130, 12, 'A test pilot trains a new group of fighter pilots', 'https://www.youtube.com/watch?v=qSqVVswa420'),
(4, 'John Wick', 'Action', 2014, 101, 18, 'A retired hitman goes after the men who wronged him', 'https://www.youtube.com/watch?v=2AUmvWm5ZDQ'),
(5, 'Interstellar', 'Sci-Fi', 2014, 169, 12, 'Explorers travel through a wormhole to save humanity', 'https://www.youtube.com/watch?v=zSWdZVtXT7E'),
(6, 'A Quiet Place', 'Horror', 2018, 90, 15, 'A family lives in silence to hide from creatures that hunt by sound', 'https://www.youtube.com/watch?v=WR7cc5t7tv8'),
(7, 'Coco', 'Animation', 2017, 105, 0, 'A boy travels to the land of the dead to find his family', 'https://www.youtube.com/watch?v=xlnPHQ3TLX8'),
(8, 'La La Land', 'Romance', 2016, 128, 12, 'A musician and an actress fall in love in Los Angeles', 'https://www.youtube.com/watch?v=0pdqf4P9MB8');
GO

-- 7 days from today, 3 times a day on each screen. the times are 4 hours apart, longer than the longest film (169 minutes)
DECLARE @today DATETIME2 = CAST(CAST(GETDATE() AS DATE) AS DATETIME2);
DECLARE @day INT = 0;
DECLARE @slot INT;
DECLARE @screen INT;
DECLARE @showing_id INT = 1;

WHILE @day < 7
BEGIN
    SET @slot = 0;
    WHILE @slot < 3
    BEGIN
        SET @screen = 1;
        WHILE @screen <= 2
        BEGIN
            INSERT INTO showings (id, film_id, screen_id, starts_at, price) VALUES (
                @showing_id,
                -- turns through the 8 films so each one gets showings on different days and screens
                ((@day * 6 + @slot * 2 + @screen - 1) % 8) + 1,
                @screen,
                DATEADD(HOUR, 13 + @slot * 4, DATEADD(DAY, @day, @today)),
                -- evening showings cost more, like most cinemas
                CASE WHEN @slot = 2 THEN 300.00 ELSE 250.00 END);
            SET @showing_id = @showing_id + 1;
            SET @screen = @screen + 1;
        END
        SET @slot = @slot + 1;
    END
    SET @day = @day + 1;
END
GO

-- three demo accounts, all with the password Demo2550!
-- the hash and salt were made the same way as PasswordHasher (PBKDF2, SHA-256, 100000 rounds, 16 byte salt, 32 byte hash),
-- so the normal sign in checks them like any other account. the password is only for this local demo data
INSERT INTO members (name, email, phone, tier, points, lifetime_points, date_of_birth) VALUES
('Demo Member', 'member@ilecinema.test', '57000000', 'Silver', 150, 150, '2000-01-01');

DECLARE @member_id INT = SCOPE_IDENTITY();

INSERT INTO users (email, password_hash, salt, role, member_id) VALUES
('admin@ilecinema.test', 'EHZfKbW+wYOf5P7lQcj6+MRa56IidfQhZZSDGAMTD/E=', 'DsCrvlq+v6S5koPdhc48Ug==', 'Admin', NULL),
('staff@ilecinema.test', 'miqct1mbSZEvy/HRGw1oOEC06W8bHMHClnYNAjD4PzU=', 'nDtgcWAt2hS8wVigYjvx8g==', 'Staff', NULL),
('member@ilecinema.test', 'OX5OHQ/jc6P5Ws8qJH/3ylzPenxkfhtGmDRFcH3X3bk=', '3l3YBscnhW+T3lxajnpcYQ==', 'Customer', @member_id);
GO

SET NOEXEC OFF;
GO
