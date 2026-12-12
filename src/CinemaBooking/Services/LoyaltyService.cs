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

        //100 points are worth Rs 50, and points are only used in whole blocks of 100
        private const int POINTS_PER_BLOCK = 100;
        private const decimal RUPEES_PER_BLOCK = 50m;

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

        //rupees taken off for the points used, only whole blocks of 100 count
        public static decimal PointsDiscount(int points_to_use)
        {
            if (points_to_use <= 0) return 0m;
            int blocks = points_to_use / POINTS_PER_BLOCK;
            return blocks * RUPEES_PER_BLOCK;
        }

        //the amount left after the points discount, the tier discount is already taken off
        public static decimal ApplyPointsDiscount(decimal amount, int points_to_use)
        {
            decimal left = amount - PointsDiscount(points_to_use);
            if (left < 0m) left = 0m;
            return Math.Round(left, 2);
        }

        //true when the member may use this many points on this booking
        public static bool IsPointsUseValid(int points_to_use, int balance, decimal amount_after_tier,
            out string error_message)
        {
            error_message = "";
            if (points_to_use == 0) return true;

            if (points_to_use < 0)
            {
                error_message = "points to use cannot be negative";
                return false;
            }
            if (points_to_use % POINTS_PER_BLOCK != 0)
            {
                error_message = "points can only be used in multiples of " + POINTS_PER_BLOCK;
                return false;
            }
            if (points_to_use > balance)
            {
                error_message = "you do not have that many points";
                return false;
            }
            if (PointsDiscount(points_to_use) > amount_after_tier)
            {
                error_message = "the points discount cannot be more than the amount to pay";
                return false;
            }
            return true;
        }
    }
}
