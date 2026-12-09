// the rule of one loyalty tier: its discount, its points multiplier and the points it needs (owner: kushal)
// this is the Strategy pattern: every tier is its own class with the same three answers,
// so a new tier means a new class and LoyaltyService does not change
namespace CinemaBooking.Services;

public interface ITierRule
{
    // the percent taken off the ticket price, for example 5 means 5%
    int DiscountPercent { get; }

    // how many points are earned for each normal point, for example 1.25
    decimal PointsMultiplier { get; }

    // the lifetime points a member needs to be in this tier
    int PointsNeeded { get; }
}
