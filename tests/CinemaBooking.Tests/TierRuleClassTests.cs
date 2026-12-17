// tests that each tier rule class gives the numbers of docs/design/loyalty-rules.md (owner: kushal)
using CinemaBooking.Services;

namespace CinemaBooking.Tests;

[TestClass]
public class TierRuleClassTests
{
    [TestMethod]
    public void StandardTierRule_GivesNoDiscountNormalPointsAndNoPointsNeeded()
    {
        ITierRule rule = new StandardTierRule();

        Assert.AreEqual(0, rule.DiscountPercent);
        Assert.AreEqual(1m, rule.PointsMultiplier);
        Assert.AreEqual(0, rule.PointsNeeded);
    }

    [TestMethod]
    public void SilverTierRule_GivesFivePercentOffAndOnePointTwoFiveTimesThePoints()
    {
        ITierRule rule = new SilverTierRule();

        Assert.AreEqual(5, rule.DiscountPercent);
        Assert.AreEqual(1.25m, rule.PointsMultiplier);
        Assert.AreEqual(100, rule.PointsNeeded);
    }

    [TestMethod]
    public void GoldTierRule_GivesTenPercentOffAndOnePointFiveTimesThePoints()
    {
        ITierRule rule = new GoldTierRule();

        Assert.AreEqual(10, rule.DiscountPercent);
        Assert.AreEqual(1.5m, rule.PointsMultiplier);
        Assert.AreEqual(300, rule.PointsNeeded);
    }
}
