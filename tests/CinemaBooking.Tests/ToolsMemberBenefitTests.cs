// tests for the member_benefit arm: what a guest would get as a member, card 521 (owner: irwin)
// written before the code, so they fail first (red) and pass after (green). they use the fakes and never call the real api
using System.Globalization;
using CinemaBooking.Agent;
using CinemaBooking.DataStructures;
using CinemaBooking.Models;
using CinemaBooking.Services;
using CinemaBooking.Tests.Fakes;

namespace CinemaBooking.Tests;

[TestClass]
public class ToolsMemberBenefitTests
{
    private const string ARM = "member_benefit";
    private const string REFUSED = "this is not allowed for your role";
    private const string ALREADY_TOLD = "the guest was already told about membership in this conversation, do not mention it again";

    private readonly FakeDatabase _database = new FakeDatabase();
    private readonly FakeUserRepository _user_repository = new FakeUserRepository();

    // one Tools is one conversation
    private Tools MakeTools()
    {
        ShowingTable showing_table = new ShowingTable();
        return new Tools(new FilmService(new HashTable<int, Film>()), new ShowingService(showing_table),
            new BookingService(_database, showing_table), _database, _user_repository);
    }

    private static AgentInput[] Total(string total)
    {
        return new AgentInput[] { new AgentInput("total", total) };
    }

    private static AgentSession Guest()
    {
        return new AgentSession(Role.Guest, null);
    }

    private static string Money(decimal amount)
    {
        return amount.ToString("0.00", CultureInfo.InvariantCulture);
    }

    // MB-01 to 03: the numbers are the ones LoyaltyService gives for Rs 250, Rs 750 and Rs 1000
    [TestMethod]
    [DataRow(250)]
    [DataRow(750)]
    [DataRow(1000)]
    public void MemberBenefit_Total_NumbersMatchLoyaltyService(int rupees)
    {
        decimal total = rupees;

        string result = MakeTools().Run(ARM, Total(rupees.ToString(CultureInfo.InvariantCulture)), Guest());

        StringAssert.Contains(result, "Rs " + Money(total));
        StringAssert.Contains(result, LoyaltyService.PointsEarned(total, Tier.Standard) + " points");
        StringAssert.Contains(result, "Rs " + Money(LoyaltyService.ApplyTierDiscount(total, Tier.Silver)));
        StringAssert.Contains(result, "Rs " + Money(LoyaltyService.ApplyTierDiscount(total, Tier.Gold)));
        StringAssert.Contains(result, "sign up");
    }

    // MB-04: Rs 250 written out, so the rule is easy to check by hand: 25 points, Rs 237.50 Silver, Rs 225.00 Gold
    [TestMethod]
    public void MemberBenefit_250_GivesTheNumbersByHand()
    {
        string result = MakeTools().Run(ARM, Total("250"), Guest());

        StringAssert.Contains(result, "25 points");
        StringAssert.Contains(result, "5% off and pay Rs 237.50");
        StringAssert.Contains(result, "10% off and pay Rs 225.00");
    }

    // MB-05: a signed in member (and staff and admin) is never offered it
    [TestMethod]
    public void MemberBenefit_SignedIn_IsRefused()
    {
        Tools tools = MakeTools();

        Assert.AreEqual(REFUSED, tools.Run(ARM, Total("250"), new AgentSession(Role.Customer, 5, 7)));
        Assert.AreEqual(REFUSED, tools.Run(ARM, Total("250"), new AgentSession(Role.Staff, null, 1)));
        Assert.AreEqual(REFUSED, tools.Run(ARM, Total("250"), new AgentSession(Role.Admin, null, 1)));
    }

    // MB-06: it is offered at most once per conversation, the second time it gives no numbers
    [TestMethod]
    public void MemberBenefit_AskedTwice_OnlyTheFirstTimeGivesTheNumbers()
    {
        Tools tools = MakeTools();

        string first = tools.Run(ARM, Total("250"), Guest());
        string second = tools.Run(ARM, Total("750"), Guest());

        StringAssert.Contains(first, "25 points");
        Assert.AreEqual(ALREADY_TOLD, second);
    }

    // MB-07: a new conversation (a new Tools) may tell it again
    [TestMethod]
    public void MemberBenefit_NewConversation_CanTellItAgain()
    {
        MakeTools().Run(ARM, Total("250"), Guest());

        string result = MakeTools().Run(ARM, Total("250"), Guest());

        StringAssert.Contains(result, "25 points");
    }

    // MB-08: a total that is not a price is bad input, and it does not use up the one time
    [TestMethod]
    public void MemberBenefit_BadTotal_IsBadInputAndCanStillBeToldAfter()
    {
        Tools tools = MakeTools();

        string bad = tools.Run(ARM, Total("lots"), Guest());
        string good = tools.Run(ARM, Total("250"), Guest());

        StringAssert.StartsWith(bad, "bad input");
        StringAssert.Contains(good, "25 points");
    }

    // MB-09: the ai is told about the arm, with its one input and the rule to say it once
    [TestMethod]
    public void ListArms_IncludesMemberBenefitWithItsTotalInput()
    {
        ArmInfo[] arms = MakeTools().ListArms();
        ArmInfo? benefit = null;

        for (int index = 0; index < arms.Length; index++)
        {
            if (arms[index].Name == ARM)
            {
                benefit = arms[index];
            }
        }

        Assert.IsNotNull(benefit);
        StringAssert.Contains(benefit.Description, "once");
    }
}
