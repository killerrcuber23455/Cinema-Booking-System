// the loyalty rule of the Silver tier, numbers from docs/design/loyalty-rules.md (owner: kushal)
namespace CinemaBooking.Services;

public class SilverTierRule : ITierRule
{
    public int DiscountPercent => 5;
    public decimal PointsMultiplier => 1.25m;
    public int PointsNeeded => 100;
}
