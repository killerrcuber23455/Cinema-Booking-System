// tests for our avl tree, card 482 (owner: divyesh)
// written first (red), then AvlTree is filled in until they pass (green)

using CinemaBooking.DataStructures;

namespace CinemaBooking.Tests;

[TestClass]
public class AvlTreeTests
{
    // the same seed every run, so a failing run can be repeated
    private const int SEED = 482;

    // the tallest an avl tree with this many keys may be: about 1.44 times log2(n), plus a little room
    private static int MaxHeightFor(int keys)
    {
        return (int)Math.Floor(1.45 * Math.Log2(keys + 2));
    }

    // the numbers 0 to count - 1 in a random order, so the tests do not only add keys in order
    private static int[] ShuffledKeys(int count, Random random)
    {
        int[] keys = new int[count];
        for (int index = 0; index < count; index++)
        {
            keys[index] = index;
        }

        for (int index = count - 1; index > 0; index--)
        {
            int other = random.Next(index + 1);
            int kept = keys[index];
            keys[index] = keys[other];
            keys[other] = kept;
        }

        return keys;
    }

    [TestMethod]
    public void NewTree_IsEmptyAndBalanced()
    {
        AvlTree<int, string> tree = new AvlTree<int, string>();

        Assert.AreEqual(0, tree.Count);
        Assert.AreEqual(0, tree.Height);
        Assert.IsTrue(tree.IsBalanced());
        Assert.AreEqual(0, tree.ListInOrder().Length);
    }

    [TestMethod]
    public void Add_NewKey_CanBeFound()
    {
        AvlTree<int, string> tree = new AvlTree<int, string>();

        Assert.IsTrue(tree.Add(7, "seven"));

        Assert.AreEqual("seven", tree.Find(7));
        Assert.AreEqual(1, tree.Count);
    }

    [TestMethod]
    public void Add_SameKeyTwice_SecondIsRefused()
    {
        AvlTree<int, string> tree = new AvlTree<int, string>();
        tree.Add(7, "seven");

        Assert.IsFalse(tree.Add(7, "again"));

        Assert.AreEqual("seven", tree.Find(7), "the first value must be kept");
        Assert.AreEqual(1, tree.Count);
    }

    [TestMethod]
    public void Add_NullKey_IsRefused()
    {
        AvlTree<string, int> tree = new AvlTree<string, int>();

        Assert.IsFalse(tree.Add(null!, 1));
        Assert.AreEqual(0, tree.Count);
    }

    [TestMethod]
    public void Find_MissingKey_GivesTheDefault()
    {
        AvlTree<int, string> tree = new AvlTree<int, string>();
        tree.Add(1, "one");

        Assert.IsNull(tree.Find(2));
    }

    [TestMethod]
    public void Find_StringKeys_EachGetsItsOwnValue()
    {
        AvlTree<string, int> tree = new AvlTree<string, int>();
        tree.Add("bob@mail.com", 2);
        tree.Add("ann@mail.com", 1);
        tree.Add("cara@mail.com", 3);

        Assert.AreEqual(1, tree.Find("ann@mail.com"));
        Assert.AreEqual(2, tree.Find("bob@mail.com"));
        Assert.AreEqual(3, tree.Find("cara@mail.com"));
        Assert.AreEqual(0, tree.Find("nobody@mail.com"));
    }

    // the four cases of the design: each one must end with the middle key on top and height 2
    [TestMethod]
    [DataRow(3, 2, 1, DisplayName = "left-left")]
    [DataRow(1, 2, 3, DisplayName = "right-right")]
    [DataRow(3, 1, 2, DisplayName = "left-right")]
    [DataRow(1, 3, 2, DisplayName = "right-left")]
    public void Add_ThreeKeys_EachRotationCaseEndsBalanced(int first, int second, int third)
    {
        AvlTree<int, int> tree = new AvlTree<int, int>();
        tree.Add(first, first);
        tree.Add(second, second);
        tree.Add(third, third);

        Assert.AreEqual(2, tree.Height, "three keys in a line must be rotated into height 2");
        Assert.IsTrue(tree.IsBalanced());
        CollectionAssert.AreEqual(new int[] { 1, 2, 3 }, tree.ListInOrder());
    }

    [TestMethod]
    public void ListInOrder_KeysAddedInAnyOrder_ComeBackSorted()
    {
        AvlTree<int, int> tree = new AvlTree<int, int>();
        int[] keys = ShuffledKeys(500, new Random(SEED));
        for (int index = 0; index < keys.Length; index++)
        {
            tree.Add(keys[index], keys[index]);
        }

        int[] in_order = tree.ListInOrder();

        Assert.AreEqual(500, in_order.Length);
        for (int index = 0; index < in_order.Length; index++)
        {
            Assert.AreEqual(index, in_order[index]);
        }
    }

    // keys in order are the worst case for a plain binary search tree: it would become one long line
    [TestMethod]
    public void Add_ThousandKeysInOrder_StaysBalanced()
    {
        AvlTree<int, int> tree = new AvlTree<int, int>();
        for (int key = 1; key <= 1000; key++)
        {
            tree.Add(key, key);
        }

        Assert.AreEqual(1000, tree.Count);
        Assert.IsTrue(tree.IsBalanced());
        Assert.IsTrue(tree.Height <= MaxHeightFor(1000), "height " + tree.Height + " is too tall for 1000 keys");
    }

    [TestMethod]
    public void Remove_Key_IsGoneAndCountDrops()
    {
        AvlTree<int, string> tree = new AvlTree<int, string>();
        tree.Add(1, "one");
        tree.Add(2, "two");
        tree.Add(3, "three");

        Assert.IsTrue(tree.Remove(2));

        Assert.IsNull(tree.Find(2));
        Assert.AreEqual(2, tree.Count);
        Assert.AreEqual("one", tree.Find(1));
        Assert.AreEqual("three", tree.Find(3));
    }

    [TestMethod]
    public void Remove_MissingKey_ReturnsFalse()
    {
        AvlTree<int, string> tree = new AvlTree<int, string>();
        tree.Add(1, "one");

        Assert.IsFalse(tree.Remove(5));
        Assert.AreEqual(1, tree.Count);
    }

    // the node with two children is the hard case: the next key in order must take its place
    [TestMethod]
    public void Remove_NodeWithTwoChildren_KeepsTheOrder()
    {
        AvlTree<int, int> tree = new AvlTree<int, int>();
        int[] keys = { 50, 30, 70, 20, 40, 60, 80 };
        for (int index = 0; index < keys.Length; index++)
        {
            tree.Add(keys[index], keys[index]);
        }

        Assert.IsTrue(tree.Remove(50));

        CollectionAssert.AreEqual(new int[] { 20, 30, 40, 60, 70, 80 }, tree.ListInOrder());
        Assert.IsTrue(tree.IsBalanced());
    }

    [TestMethod]
    public void ManyAddsAndRemoves_StaysBalancedEveryStep()
    {
        AvlTree<int, int> tree = new AvlTree<int, int>();
        Random random = new Random(SEED);
        int[] keys = ShuffledKeys(2000, random);
        for (int index = 0; index < keys.Length; index++)
        {
            tree.Add(keys[index], keys[index]);
        }

        // remove every second key in a random order, checking the height rule after every remove
        int[] remove_order = ShuffledKeys(2000, random);
        int removed = 0;
        for (int index = 0; index < remove_order.Length; index++)
        {
            if (remove_order[index] % 2 == 0)
            {
                Assert.IsTrue(tree.Remove(remove_order[index]));
                removed++;
                Assert.IsTrue(tree.IsBalanced(), "not balanced after removing " + remove_order[index]);
            }
        }

        Assert.AreEqual(2000 - removed, tree.Count);
        Assert.IsTrue(tree.Height <= MaxHeightFor(tree.Count));
    }

    // the card asks for the same lookups as the hash table, after the same adds and removes
    [TestMethod]
    public void SameAddsAndRemoves_GiveTheSameLookupsAsTheHashTable()
    {
        AvlTree<int, string> tree = new AvlTree<int, string>();
        HashTable<int, string> table = new HashTable<int, string>();
        Random random = new Random(SEED);

        for (int step = 0; step < 5000; step++)
        {
            int key = random.Next(1000);
            if (random.Next(3) == 0)
            {
                Assert.AreEqual(table.Remove(key), tree.Remove(key), "remove " + key + " at step " + step);
            }
            else
            {
                string value = "v" + step;
                Assert.AreEqual(table.Add(key, value), tree.Add(key, value), "add " + key + " at step " + step);
            }
        }

        Assert.AreEqual(table.Count, tree.Count);
        for (int key = -5; key < 1005; key++)
        {
            Assert.AreEqual(table.Find(key), tree.Find(key), "find " + key);
        }
        Assert.IsTrue(tree.IsBalanced());
    }
}
