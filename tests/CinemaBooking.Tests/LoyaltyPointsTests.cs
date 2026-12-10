// tests for using points as a discount: 100 points = Rs 50, multiples of 100, balance and total limits (owner: shankar)
// every example number comes from docs/design/loyalty-rules.md, not from the code under test
using CinemaBooking.Models;
using CinemaBooking.Services;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Timers;

namespace CinemaBooking.Tests
{
    [TestClass]
    public class LoyaltyPointsTests
    {
        [DataTestMethod]
        [DataRow(0, 0)]
        [DataRow(100, 50)]
        [DataRow(200, 100)]
        [DataRow(500, 250)]
        public void PointsDiscount_WholeBlocksOf100_GiveRs50Each(int points, int expected_rupees)
        {
            Assert.AreEqual((decimal)expected_rupees, LoyaltyService.PointsDiscount(points));
        }

        [TestMethod]
        public void PointsDiscount_NegativePoints_GiveNoDiscount()
        {
            Assert.AreEqual(0m, LoyaltyService.PointsDiscount(-100));
        }

        [TestMethod]
        public void ApplyPointsDiscount_100PointsOnRs200_LeavesRs150()
        {
            Assert.AreEqual(150m, LoyaltyService.ApplyPointsDiscount(200m, 100));
        }

        [TestMethod]
        public void ApplyPointsDiscount_TakenAfterTheTierDiscount_SilverRs200PaysRs140()
        {
            // silver Rs 200 pays Rs 190 first, then 100 points take Rs 50 off
            decimal after_tier = LoyaltyService.ApplyTierDiscount(200m, Tier.Silver);

            Assert.AreEqual(140m, LoyaltyService.ApplyPointsDiscount(after_tier, 100));
        }

        [TestMethod]
        public void ApplyPointsDiscount_NeverGoesBelowZero()
        {
            Assert.AreEqual(0m, LoyaltyService.ApplyPointsDiscount(40m, 100));
        }

        [TestMethod]
        public void IsPointsUseValid_ZeroPoints_IsAlwaysAllowed()
        {
            string error;

            Assert.IsTrue(LoyaltyService.IsPointsUseValid(0, 0, 0m, out error));
            Assert.AreEqual("", error);
        }

        [TestMethod]
        public void IsPointsUseValid_150Points_IsRefusedNotAMultipleOf100()
        {
            string error;

            Assert.IsFalse(LoyaltyService.IsPointsUseValid(150, 500, 400m, out error));
            Assert.AreEqual("points can only be used in multiples of 100", error);
        }

        [TestMethod]
        public void IsPointsUseValid_MoreThanTheBalance_IsRefused()
        {
            string error;

            Assert.IsFalse(LoyaltyService.IsPointsUseValid(200, 100, 400m, out error));
            Assert.AreEqual("you do not have that many points", error);
        }

        [TestMethod]
        public void IsPointsUseValid_NegativePoints_IsRefused()
        {
            string error;

            Assert.IsFalse(LoyaltyService.IsPointsUseValid(-100, 500, 400m, out error));
            Assert.AreEqual("points to use cannot be negative", error);
        }

        [TestMethod]
        public void IsPointsUseValid_100PointsOnRs40_IsRefusedDiscountIsMoreThanTheTotal()
        {
            string error;

            Assert.IsFalse(LoyaltyService.IsPointsUseValid(100, 500, 40m, out error));
            Assert.AreEqual("the points discount cannot be more than the amount to pay", error);
        }

        [TestMethod]
        public void IsPointsUseValid_TotalRs120Balance500_200PointsAllowed300Refused()
        {
            string error;

            // 200 points = Rs 100, which is not more than Rs 120
            Assert.IsTrue(LoyaltyService.IsPointsUseValid(200, 500, 120m, out error));
            // 300 points = Rs 150, which is more than Rs 120
            Assert.IsFalse(LoyaltyService.IsPointsUseValid(300, 500, 120m, out error));
        }

        [TestMethod]
        public void IsPointsUseValid_DiscountEqualToTheTotal_IsAllowed()
        {
            string error;

            // 100 points = Rs 50 and the amount to pay is Rs 50, so the booking is free
            Assert.IsTrue(LoyaltyService.IsPointsUseValid(100, 100, 50m, out error));
        }
    }
}
