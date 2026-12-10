// card 507: the age rule (age on a day, date of birth check, can this person book this film)
using System;
using CinemaBooking.Services;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CinemaBooking.Tests
{
    [TestClass]
    public class AgeRuleTests
    {
        private static readonly DateTime TODAY = new DateTime(2026, 12, 7);

        [TestMethod]
        public void AgeOn_BirthdayExactlyToday_CountsTheNewAge()
        {
            Assert.AreEqual(12, AgeRule.AgeOn(new DateTime(2010, 3, 15), new DateTime(2022, 3, 15)));
        }

        [TestMethod]
        public void AgeOn_DayBeforeBirthday_IsStillTheOldAge()
        {
            Assert.AreEqual(11, AgeRule.AgeOn(new DateTime(2010, 3, 15), new DateTime(2022, 3, 14)));
        }

        [TestMethod]
        public void AgeOn_TimeOfDayDoesNotMatter()
        {
            Assert.AreEqual(12, AgeRule.AgeOn(new DateTime(2010, 3, 15, 23, 30, 0), new DateTime(2022, 3, 15, 0, 5, 0)));
        }

        [TestMethod]
        public void AgeOn_BornOnLeapDay_CountsTheNewAgeOnTheTwentyEighthOtherYears()
        {
            DateTime born = new DateTime(2008, 2, 29);
            Assert.AreEqual(14, AgeRule.AgeOn(born, new DateTime(2023, 2, 27)));
            Assert.AreEqual(15, AgeRule.AgeOn(born, new DateTime(2023, 2, 28)));
        }
        [TestMethod]
        public void IsValidDateOfBirth_Missing_Refused()
        {
            string message;
            Assert.IsFalse(AgeRule.IsValidDateOfBirth(null, TODAY, out message));
            StringAssert.Contains(message, "required");
        }

        [TestMethod]
        public void IsValidDateOfBirth_Today_Accepted()
        {
            string message;
            Assert.IsTrue(AgeRule.IsValidDateOfBirth(TODAY, TODAY, out message), message);
        }

        [TestMethod]
        public void IsValidDateOfBirth_Tomorrow_Refused()
        {
            string message;
            Assert.IsFalse(AgeRule.IsValidDateOfBirth(TODAY.AddDays(1), TODAY, out message));
            StringAssert.Contains(message, "future");
        }

        [TestMethod]
        public void IsValidDateOfBirth_Exactly120YearsBack_Accepted()
        {
            string message;
            Assert.IsTrue(AgeRule.IsValidDateOfBirth(TODAY.AddYears(-120), TODAY, out message), message);
        }

        [TestMethod]
        public void IsValidDateOfBirth_MoreThan120YearsBack_Refused()
        {
            string message;
            Assert.IsFalse(AgeRule.IsValidDateOfBirth(TODAY.AddYears(-120).AddDays(-1), TODAY, out message));
            StringAssert.Contains(message, "120");
        }
        [TestMethod]
        public void CanBook_Rating0_IsAlwaysAllowed_EvenWithNoDateOfBirth()
        {
            string message;
            Assert.IsTrue(AgeRule.CanBook(null, 0, TODAY, out message), message);
            Assert.IsTrue(AgeRule.CanBook(TODAY, 0, TODAY, out message), message);
        }

        [TestMethod]
        public void CanBook_Rating18_At17_RefusedWithTheRatingInTheMessage()
        {
            string message;
            DateTime born = TODAY.AddYears(-18).AddDays(1);
            Assert.IsFalse(AgeRule.CanBook(born, 18, TODAY, out message));
            Assert.AreEqual("this film is rated 18, you must be 18 or older to book it", message);
        }

        [TestMethod]
        public void CanBook_Rating18_At18OnTheBirthday_Allowed()
        {
            string message;
            Assert.IsTrue(AgeRule.CanBook(TODAY.AddYears(-18), 18, TODAY, out message), message);
        }

        [TestMethod]
        public void CanBook_Rating12_DayBeforeThe12thBirthday_Refused()
        {
            string message;
            Assert.IsFalse(AgeRule.CanBook(TODAY.AddYears(-12).AddDays(1), 12, TODAY, out message));
            StringAssert.Contains(message, "rated 12");
        }

        [TestMethod]
        public void CanBook_Rating15_At15_AllowedButNotRating18()
        {
            string message;
            DateTime born = TODAY.AddYears(-15);
            Assert.IsTrue(AgeRule.CanBook(born, 15, TODAY, out message), message);
            Assert.IsTrue(AgeRule.CanBook(born, 12, TODAY, out message), message);
            Assert.IsFalse(AgeRule.CanBook(born, 18, TODAY, out message));
        }

        [TestMethod]
        public void CanBook_NoDateOfBirth_RefusedForAnyRatingAbove0()
        {
            string message;
            Assert.IsFalse(AgeRule.CanBook(null, 12, TODAY, out message));
            StringAssert.Contains(message, "date of birth");
        }

        [TestMethod]
        public void CanBook_DateOfBirthInTheFuture_Refused()
        {
            string message;
            Assert.IsFalse(AgeRule.CanBook(TODAY.AddDays(1), 12, TODAY, out message));
            StringAssert.Contains(message, "future");
        }
    }
}