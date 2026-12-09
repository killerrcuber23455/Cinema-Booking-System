// the loyalty rule of the Gold tier (owner: kushal)
namespace CinemaBooking.Services;

public class GoldTierRule : ITierRule
{
    public int DiscountPercent => 0;
    public decimal PointsMultiplier => 0m;
    public int PointsNeeded => 0;
}
