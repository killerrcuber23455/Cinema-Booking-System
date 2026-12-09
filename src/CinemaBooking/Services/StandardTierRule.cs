// the loyalty rule of the Standard tier (owner: kushal)
namespace CinemaBooking.Services;

public class StandardTierRule : ITierRule
{
    public int DiscountPercent => 0;
    public decimal PointsMultiplier => 0m;
    public int PointsNeeded => 0;
}
