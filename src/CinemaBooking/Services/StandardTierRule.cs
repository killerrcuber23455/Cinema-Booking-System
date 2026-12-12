// the loyalty rule of the Standard tier, numbers from docs/design/loyalty-rules.md (owner: kushal)
namespace CinemaBooking.Services;

public class StandardTierRule : ITierRule
{
    public int DiscountPercent => 0;
    public decimal PointsMultiplier => 1m;
    public int PointsNeeded => 0;
}
