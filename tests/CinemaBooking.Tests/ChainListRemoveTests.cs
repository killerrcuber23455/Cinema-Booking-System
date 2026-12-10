// tests for ChainList.Remove, which no program code calls since card 476 (owner: irwin)
// card 490 found it at 73.5% coverage, so Divyesh asked to keep it and test it.
// the chain adds at the front, so after adding 1, 2 and 3 the chain is 3, 2, 1.

using CinemaBooking.DataStructures;

namespace CinemaBooking.Tests;

[TestClass]
public class ChainListRemoveTests
{
    // a chain with 3, 2, 1 in it
    private static ChainList<int> MakeChain()
    {
        ChainList<int> chain = new ChainList<int>();
        chain.Add(1);
        chain.Add(2);
        chain.Add(3);
        return chain;
    }

    // COV-01: removing the first node moves the front of the chain to the next node
    [TestMethod]
    public void Remove_FirstItem_IsGoneAndCountDrops()
    {
        ChainList<int> chain = MakeChain();

        bool is_removed = chain.Remove(value => value == 3);

        Assert.IsTrue(is_removed);
        Assert.AreEqual(2, chain.Count);
        CollectionAssert.AreEqual(new int[] { 2, 1 }, chain.ListAll());
    }

    // COV-02: removing a node in the middle joins the node before it to the node after it
    [TestMethod]
    public void Remove_ItemInTheMiddle_TheNodesAroundAreJoined()
    {
        ChainList<int> chain = MakeChain();

        bool is_removed = chain.Remove(value => value == 2);

        Assert.IsTrue(is_removed);
        Assert.AreEqual(2, chain.Count);
        CollectionAssert.AreEqual(new int[] { 3, 1 }, chain.ListAll());
    }

    // COV-03: removing the last node
    [TestMethod]
    public void Remove_LastItem_IsGone()
    {
        ChainList<int> chain = MakeChain();

        bool is_removed = chain.Remove(value => value == 1);

        Assert.IsTrue(is_removed);
        CollectionAssert.AreEqual(new int[] { 3, 2 }, chain.ListAll());

        // adding after removing the last node shows the chain is still joined up right
        chain.Add(4);
        Assert.AreEqual(3, chain.Count);
        CollectionAssert.AreEqual(new int[] { 4, 3, 2 }, chain.ListAll());
    }

    // COV-04: nothing matches, so nothing changes
    [TestMethod]
    public void Remove_NoMatch_ReturnsFalseAndKeepsEverything()
    {
        ChainList<int> chain = MakeChain();

        bool is_removed = chain.Remove(value => value == 9);

        Assert.IsFalse(is_removed);
        Assert.AreEqual(3, chain.Count);
        CollectionAssert.AreEqual(new int[] { 3, 2, 1 }, chain.ListAll());
    }

    // COV-05: an empty chain has nothing to remove
    [TestMethod]
    public void Remove_EmptyChain_ReturnsFalse()
    {
        ChainList<int> chain = new ChainList<int>();

        Assert.IsFalse(chain.Remove(value => value == 1));
        Assert.AreEqual(0, chain.Count);
    }

    // COV-06: when two items match, only the first one in the chain is removed
    [TestMethod]
    public void Remove_TwoMatches_OnlyTheFirstIsRemoved()
    {
        ChainList<int> chain = new ChainList<int>();
        chain.Add(5);
        chain.Add(7);
        chain.Add(5);

        bool is_removed = chain.Remove(value => value == 5);

        Assert.IsTrue(is_removed);
        CollectionAssert.AreEqual(new int[] { 7, 5 }, chain.ListAll());
    }
}
