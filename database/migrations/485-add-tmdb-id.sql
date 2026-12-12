-- adds the tmdb_id column and its unique index to films, safe to run more than once (card 485, owner: kushal)
SET QUOTED_IDENTIFIER ON;
GO
IF COL_LENGTH('films', 'tmdb_id') IS NULL
BEGIN
    ALTER TABLE films ADD tmdb_id INT NULL;
END
GO
SET QUOTED_IDENTIFIER ON;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'ux_films_tmdb_id' AND object_id = OBJECT_ID('films'))
BEGIN
    CREATE UNIQUE INDEX ux_films_tmdb_id ON films (tmdb_id) WHERE tmdb_id IS NOT NULL;
END
GO