// the loyalty rule of the Silver tier (owner: kushal)
namespace CinemaBooking.Services;

public class SilverTierRule : ITierRule
{
    public int DiscountPercent => 0;
    public decimal PointsMultiplier => 0m;
    public int PointsNeeded => 0;
}
