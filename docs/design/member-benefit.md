# Pseudocode: member_benefit agent arm (card 521)

Owner: Irwin. AI agent (+10). Card 521.

A guest who is about to book should be told, honestly and with real numbers, what they would get as a member. Thus member_benefit takes a total in rupees and gives back the points a Standard member would earn on it and what Silver and Gold members would pay. Every number comes from LoyaltyService, so the agent says exactly what the booking pages would do.

Moreover, only a guest may use it: the arm table lets Role.Guest in and refuses everyone else, so a signed in member is never offered it. It also answers with the numbers only once in a conversation, and its description tells the AI to say it once, never push, and offer the sign up page.

## Pseudocode

```text
MEMBER_BENEFIT(total, session)
    // the role table has already refused anyone who is not a guest
    IF total IS NOT A NUMBER OR total <= 0 OR total > 100000
        RETURN "bad input"                      // a bad total does not use up the one time
    END IF
    IF is_benefit_told
        RETURN "already told in this conversation, do not mention it again"
    END IF
    is_benefit_told = TRUE                      // one Tools for each conversation, like LastProposal
    points = LoyaltyService.PointsEarned(total, Standard)
    silver_price = LoyaltyService.ApplyTierDiscount(total, Silver)
    gold_price = LoyaltyService.ApplyTierDiscount(total, Gold)
    RETURN "on Rs total a Standard member earns points | Silver members get 5% off and pay Rs silver_price
            | Gold members get 10% off and pay Rs gold_price | joining is free on the sign up page"
END
```

For example, on Rs 250 a Standard member earns 25 points (Rs 10 gives 1 point), Silver pays Rs 237.50 and Gold pays Rs 225.00.

## Complexity

MEMBER_BENEFIT is O(1): it reads one number, checks one flag and does a few sums. Finding the arm by its name in the arm table is O(1) on average, the same as every other arm.
