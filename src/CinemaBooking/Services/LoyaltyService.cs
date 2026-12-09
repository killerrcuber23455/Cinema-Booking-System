//loyalty number rules: points, tiers, discount, using points
using System;
using CinemaBooking.Models;

namespace CinemaBooking.Services
{
    public static class LoyaltyService
    {
        //every tier has its own rule class (Strategy pattern), the tier numbers live in those classes
        private static readonly ITierRule STANDARD_RULE = new StandardTierRule();
        private static readonly ITierRule SILVER_RULE = new SilverTierRule();
        private static readonly ITierRule GOLD_RULE = new GoldTierRule();

        //the tiers from the highest to the lowest, the first one the member has enough points for is his tier
        private static readonly Tier[] TIERS_HIGH_TO_LOW = { Tier.Gold, Tier.Silver, Tier.Standard };

        private const decimal RUPEES_PER_POINT = 10m;
        private const decimal PERCENT_BASE = 100m;

        //picks the rule of a tier, every number below asks this rule
        private static ITierRule RuleFor(Tier tier)
        {
            switch (tier)
            {
                case Tier.Gold:
                    return GOLD_RULE;
                case Tier.Silver:
                    return SILVER_RULE;
                default:
                    return STANDARD_RULE;
            }
        }

        //percent taken off the final ticket according to tier
        public static decimal TierDiscountPercent(Tier tier)
        {
            return RuleFor(tier).DiscountPercent;
        }

        //how many points the tier earns
        public static decimal PointsMultiplier(Tier tier)
        {
            return RuleFor(tier).PointsMultiplier;
        }

        //final amount left to pay
        public static decimal ApplyTierDiscount(decimal total, Tier tier)
        {
            decimal discount = total * TierDiscountPercent(tier) / PERCENT_BASE;
            return Math.Round(total - discount, 2);
        }

        //points earned on the amount actually paid, rounded down to a whole number
        public static int PointsEarned(decimal amount_paid, Tier tier)
        {
            decimal normal_points = amount_paid / RUPEES_PER_POINT;
            decimal multiplied_points = normal_points * PointsMultiplier(tier);
            return (int)Math.Floor(multiplied_points);
        }

        //the lifetime points where a tier starts (the tier rules window shows these)
        public static int PointsNeededFor(Tier tier)
        {
            return RuleFor(tier).PointsNeeded;
        }

        //how many rupees paid give one point
        public static decimal RupeesPerPoint
        {
            get { return RUPEES_PER_POINT; }
        }

        //the tier a member reaches from all points he ever earned
        public static Tier TierForLifetimePoints(int lifetime_points)
        {
            for (int i = 0; i < TIERS_HIGH_TO_LOW.Length; i++)
            {
                if (lifetime_points >= RuleFor(TIERS_HIGH_TO_LOW[i]).PointsNeeded)
                {
                    return TIERS_HIGH_TO_LOW[i];
                }
            }
            return Tier.Standard;
        }
    }
}
