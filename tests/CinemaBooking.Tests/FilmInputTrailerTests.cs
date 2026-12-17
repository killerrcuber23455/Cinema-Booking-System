// card 485: the Trailer link box on the admin film form (checks in FilmInput)
using CinemaBooking.Models;
using CinemaBooking.UI;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CinemaBooking.Tests
{
    [TestClass]
    public class FilmInputTrailerTests
    {
        private const string GOOD_LINK = "https://www.youtube.com/watch?v=dQw4w9WgXcQ";

        private static string[] Boxes(string trailer)
        {
            return FilmInput.CheckBoxes("1", "Test Film", "Drama", "2024", "100", "12",
                "A film about a test.", "x.jpg", trailer);
        }

        [TestMethod]
        public void CheckBoxes_EmptyTrailer_NoMessage()
        {
            Assert.AreEqual("", Boxes("")[FilmInput.BOX_TRAILER]);
        }

        [TestMethod]
        public void CheckBoxes_GoodTrailer_NoMessage()
        {
            Assert.AreEqual("", Boxes(GOOD_LINK)[FilmInput.BOX_TRAILER]);
        }

        [TestMethod]
        public void CheckBoxes_BadTrailer_MessageUnderTheTrailerBox()
        {
            string[] messages = Boxes("http://www.youtube.com/watch?v=abc");
            StringAssert.StartsWith(messages[FilmInput.BOX_TRAILER], "trailer link must be an https YouTube link");
            Assert.AreEqual("", messages[FilmInput.BOX_TITLE]);
        }

        [TestMethod]
        public void TryRead_GoodTrailer_FilmHasTheLink()
        {
            Film? film;
            string error_message;
            bool ok = FilmInput.TryRead("1", "Test Film", "Drama", "2024", "100", "12",
                "A film about a test.", "x.jpg", "  " + GOOD_LINK + "  ", out film, out error_message);
            Assert.IsTrue(ok, error_message);
            Assert.AreEqual(GOOD_LINK, film!.TrailerUrl);
        }

        [TestMethod]
        public void TryRead_BadTrailer_Refused()
        {
            Film? film;
            string error_message;
            bool ok = FilmInput.TryRead("1", "Test Film", "Drama", "2024", "100", "12",
                "A film about a test.", "x.jpg", "https://example.com/video", out film, out error_message);
            Assert.IsFalse(ok);
            Assert.IsNull(film);
            StringAssert.Contains(error_message, "trailer link must be an https YouTube link");
        }

        [TestMethod]
        public void TryRead_EmptyTrailer_FilmHasNoLink()
        {
            Film? film;
            string error_message;
            bool ok = FilmInput.TryRead("1", "Test Film", "Drama", "2024", "100", "12",
                "A film about a test.", "x.jpg", "", out film, out error_message);
            Assert.IsTrue(ok, error_message);
            Assert.AreEqual("", film!.TrailerUrl);
        }
    }
}