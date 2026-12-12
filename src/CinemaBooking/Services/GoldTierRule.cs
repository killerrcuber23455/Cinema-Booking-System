// the loyalty rule of the Gold tier, numbers from docs/design/loyalty-rules.md (owner: kushal)
namespace CinemaBooking.Services;

public class GoldTierRule : ITierRule
{
    public int DiscountPercent => 10;
    public decimal PointsMultiplier => 1.5m;
    public int PointsNeeded => 300;
}
