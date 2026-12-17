// card 485: the 18 real demo films and their trailer links (data/real_films_with_trailers.csv and seed/demo-seed.sql)
using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using CinemaBooking.Models;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CinemaBooking.Tests
{
    [TestClass]
    public class SeedFilmsTests
    {
        // walks up from the test folder until it finds the folder that has both data and seed
        private static string RepoFile(string relative_path)
        {
            string? folder = AppContext.BaseDirectory;
            while (folder != null && !(Directory.Exists(Path.Combine(folder, "data")) && Directory.Exists(Path.Combine(folder, "seed"))))
            {
                folder = Path.GetDirectoryName(folder);
            }
            Assert.IsNotNull(folder, "could not find the repository folder");
            return Path.Combine(folder!, relative_path);
        }

        // each row is title, genre, year, duration, age rating, trailer link
        private static string[][] ReadRows()
        {
            string[] lines = File.ReadAllLines(RepoFile(Path.Combine("data", "real_films_with_trailers.csv")));
            return lines.Skip(1).Where(line => line.Trim() != "").Select(line => line.Split(',')).ToArray();
        }

        [TestMethod]
        public void RealFilmsFile_HasEighteenFilms()
        {
            Assert.AreEqual(18, ReadRows().Length);
        }

        [TestMethod]
        public void RealFilmsFile_EveryLinkPassesTheTrailerRule()
        {
            foreach (string[] row in ReadRows())
            {
                string error_message;
                Assert.AreNotEqual("", row[5], row[0] + " has no link");
                Assert.IsTrue(Film.IsValidTrailerUrl(row[5], out error_message), row[0] + ": " + error_message);
            }
        }

        [TestMethod]
        public void RealFilmsFile_AgeRatingsAndGenresAreRight()
        {
            string[][] rows = ReadRows();
            foreach (string[] row in rows)
            {
                CollectionAssert.Contains(new[] { "0", "12", "15", "18" }, row[4], row[0] + " has a wrong age rating");
            }
            var genre_counts = rows.GroupBy(row => row[1]).ToArray();
            Assert.AreEqual(9, genre_counts.Length);
            foreach (var genre in genre_counts)
            {
                Assert.AreEqual(2, genre.Count(), genre.Key + " must have 2 films");
            }
        }
        [TestMethod]
        public void SeedSql_HasEveryFilmWithItsIdTitleAndLink()
        {
            string sql = File.ReadAllText(RepoFile(Path.Combine("seed", "demo-seed.sql")));
            string[][] rows = ReadRows();
            for (int index = 0; index < rows.Length; index++)
            {
                string title = rows[index][0];
                Assert.IsTrue(sql.Contains("VALUES (" + (index + 1) + ", N'" + title + "'"), "film " + (index + 1) + " " + title + " is not in demo-seed.sql");
                Assert.IsTrue(sql.Contains(rows[index][5]), "the link of " + title + " is not in demo-seed.sql");
            }
        }

        [TestMethod]
        public void SeedSql_FilmInsertsHaveTheTrailerColumnAndNoMadeUpFilms()
        {
            string sql = File.ReadAllText(RepoFile(Path.Combine("seed", "demo-seed.sql")));
            Assert.IsTrue(sql.Contains("trailer_url"));
            Assert.IsFalse(sql.Contains("The Last Voyage"));
        }

        [TestMethod]
        public void SeedSql_ShowingsOnlyUseFilmsThatExist()
        {
            string sql = File.ReadAllText(RepoFile(Path.Combine("seed", "demo-seed.sql")));
            int film_count = ReadRows().Length;
            MatchCollection matches = Regex.Matches(sql, @"INSERT INTO showings[^;]*?VALUES \((\d+), (\d+),");
            Assert.IsTrue(matches.Count > 0, "no showings found in demo-seed.sql");
            foreach (Match match in matches)
            {
                int film_id = int.Parse(match.Groups[2].Value);
                Assert.IsTrue(film_id >= 1 && film_id <= film_count, "showing " + match.Groups[1].Value + " uses film " + film_id + " that does not exist");
            }
        }
    }
}