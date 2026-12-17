// tests for the trailer link of a film, card 485 (owner: kushal)
using CinemaBooking.DataStructures;
using CinemaBooking.Models;
using CinemaBooking.Services;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CinemaBooking.Tests
{
    [TestClass]
    public class FilmTrailerTests
    {
        private Film MakeFilm(string trailer_url)
        {
            Film film = new Film(1, "Alpha", "Drama", 2020, 100, 12, "first", "a.jpg");
            film.TrailerUrl = trailer_url;

            return film;
        }

        [TestMethod]
        public void TrailerUrl_NewFilm_IsEmpty()
        {
            Film film = new Film(1, "Alpha", "Drama", 2020, 100, 12, "first", "a.jpg");

            Assert.AreEqual("", film.TrailerUrl);
        }

        [TestMethod]
        [DataRow("")]
        [DataRow("   ")]
        [DataRow(null)]
        public void IsValidTrailerUrl_Empty_IsAccepted(string? trailer_url)
        {
            bool is_valid = Film.IsValidTrailerUrl(trailer_url, out string error_message);

            Assert.IsTrue(is_valid);
            Assert.AreEqual("", error_message);
        }

        [TestMethod]
        [DataRow("https://www.youtube.com/watch?v=sw7RElt-SvE")]
        [DataRow("https://youtube.com/watch?v=sw7RElt-SvE")]
        [DataRow("https://m.youtube.com/watch?v=sw7RElt-SvE")]
        [DataRow("https://youtu.be/sw7RElt-SvE")]
        public void IsValidTrailerUrl_HttpsYouTubeLink_IsAccepted(string trailer_url)
        {
            bool is_valid = Film.IsValidTrailerUrl(trailer_url, out string error_message);

            Assert.IsTrue(is_valid);
            Assert.AreEqual("", error_message);
        }
        [TestMethod]
        [DataRow("http://www.youtube.com/watch?v=sw7RElt-SvE")]
        [DataRow("https://vimeo.com/123456")]
        [DataRow("not a link")]
        [DataRow("https://www.youtube.com.evil.com/watch?v=abc")]
        [DataRow("https://evil.com/watch?u=https://www.youtube.com/watch?v=abc")]
        [DataRow("javascript:alert(1)")]
        public void IsValidTrailerUrl_NotAnHttpsYouTubeLink_IsRefusedWithAMessage(string trailer_url)
        {
            bool is_valid = Film.IsValidTrailerUrl(trailer_url, out string error_message);

            Assert.IsFalse(is_valid);
            Assert.IsTrue(error_message.Contains("trailer"));
        }

        [TestMethod]
        public void IsValidTrailerUrl_LinkLongerThan200Characters_IsRefused()
        {
            string long_link = "https://www.youtube.com/watch?v=" + new string('a', 200);

            Assert.IsFalse(Film.IsValidTrailerUrl(long_link, out _));
        }

        [TestMethod]
        public void IsValidTrailerUrl_LinkOfExactly200Characters_IsAccepted()
        {
            string start = "https://www.youtube.com/watch?v=";
            string link = start + new string('a', 200 - start.Length);

            Assert.AreEqual(200, link.Length);
            Assert.IsTrue(Film.IsValidTrailerUrl(link, out _));
        }

        [TestMethod]
        public void IsValidTrailerUrl_LinkOfExactly201Characters_IsRefused()
        {
            string start = "https://www.youtube.com/watch?v=";
            string link = start + new string('a', 201 - start.Length);

            Assert.AreEqual(201, link.Length);
            Assert.IsFalse(Film.IsValidTrailerUrl(link, out _));
        }

        [TestMethod]
        public void IsValid_FilmWithABadTrailerLink_IsInvalidAndSaysWhy()
        {
            Film film = MakeFilm("http://www.youtube.com/watch?v=sw7RElt-SvE");

            Assert.IsFalse(film.IsValid(out string errors));
            Assert.IsTrue(errors.Contains("trailer"));
        }

        [TestMethod]
        public void IsValid_FilmWithAGoodOrEmptyTrailerLink_IsValid()
        {
            Assert.IsTrue(MakeFilm("https://www.youtube.com/watch?v=sw7RElt-SvE").IsValid(out _));
            Assert.IsTrue(MakeFilm("").IsValid(out _));
        }

        [TestMethod]
        public void AddFilm_BadTrailerLink_IsRefusedAndTheFilmIsNotAdded()
        {
            FilmService service = new FilmService(new HashTable<int, Film>());

            bool is_added = service.AddFilm(MakeFilm("https://vimeo.com/123456"), Role.Admin, out string error_message);

            Assert.IsFalse(is_added);
            Assert.IsTrue(error_message.Contains("trailer"));
            Assert.IsNull(service.FindById(1));
        }

        [TestMethod]
        public void AddFilm_EmptyTrailerLink_IsAccepted()
        {
            FilmService service = new FilmService(new HashTable<int, Film>());

            Assert.IsTrue(service.AddFilm(MakeFilm(""), Role.Admin, out _));
            Assert.IsNotNull(service.FindById(1));
        }

        [TestMethod]
        public void EditFilm_BadTrailerLink_IsRefusedAndTheOldFilmStays()
        {
            FilmService service = new FilmService(new HashTable<int, Film>());
            service.AddFilm(MakeFilm("https://www.youtube.com/watch?v=sw7RElt-SvE"), Role.Admin, out _);

            bool is_updated = FilmEditor.Update(service, MakeFilm("http://bad.example/video"), Role.Admin, out string error_message);

            Assert.IsFalse(is_updated);
            Assert.IsTrue(error_message.Contains("trailer"));
            Assert.AreEqual("https://www.youtube.com/watch?v=sw7RElt-SvE", service.FindById(1)!.TrailerUrl);
        }
    }
}