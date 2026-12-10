// card 483: the avl tree must give the same answers as our hash table for the same work (owner: akilesh)
// the hash table is the one we trust, so the same keys go into both and every answer is compared.
// the same checks will be run on the open addressing table when card 481 is on dev.
using CinemaBooking.DataStructures;

namespace CinemaBooking.Tests;

[TestClass]
public class AvlEquivalenceTests
{
    private const int OPERATIONS = 5000;

    // small key range on purpose, so keys are added twice and removed often
    private const int KEY_RANGE = 500;

    [TestMethod]
    [DataRow(1)]
    [DataRow(2)]
    [DataRow(3)]
    public void RandomWork_AvlTreeAndHashTable_GiveTheSameAnswers(int seed)
    {
        AvlTree<int, int> tree = new AvlTree<int, int>();
        HashTable<int, int> table = new HashTable<int, int>();
        Random random = new Random(seed);

        for (int step = 0; step < OPERATIONS; step++)
        {
            int key = random.Next(KEY_RANGE);
            int kind = random.Next(3);

            if (kind == 0)
            {
                Assert.AreEqual(table.Add(key, key * 10), tree.Add(key, key * 10), "step " + step + ": Add " + key);
            }
            else if (kind == 1)
            {
                Assert.AreEqual(table.Remove(key), tree.Remove(key), "step " + step + ": Remove " + key);
            }
            else
            {
                Assert.AreEqual(table.Find(key), tree.Find(key), "step " + step + ": Find " + key);
            }

            Assert.AreEqual(table.Count, tree.Count, "step " + step + ": Count");
        }

        Assert.IsTrue(tree.IsBalanced());
    }

    [TestMethod]
    public void ListInOrder_AfterRandomAdds_IsTheHashTableValuesSorted()
    {
        AvlTree<int, int> tree = new AvlTree<int, int>();
        HashTable<int, int> table = new HashTable<int, int>();
        Random random = new Random(4);

        for (int number = 0; number < 1000; number++)
        {
            int key = random.Next(100000);
            tree.Add(key, key);
            table.Add(key, key);
        }

        // the values are the keys, so sorting the hash table values gives the key order
        int[] expected = table.ListAll();
        Array.Sort(expected);

        int[] actual = tree.ListInOrder();

        Assert.AreEqual(expected.Length, actual.Length);
        for (int index = 0; index < expected.Length; index++)
        {
            Assert.AreEqual(expected[index], actual[index], "place " + index);
        }
    }

    [TestMethod]
    public void Add_DuplicateKey_BothRefuseAndKeepTheFirstValue()
    {
        AvlTree<int, string> tree = new AvlTree<int, string>();
        HashTable<int, string> table = new HashTable<int, string>();

        Assert.AreEqual(table.Add(7, "first"), tree.Add(7, "first"));
        Assert.AreEqual(table.Add(7, "second"), tree.Add(7, "second"));

        Assert.AreEqual(table.Find(7), tree.Find(7));
        Assert.AreEqual("first", tree.Find(7));
        Assert.AreEqual(table.Count, tree.Count);
    }

    [TestMethod]
    public void Find_KeyThatWasNeverAdded_BothReturnTheDefault()
    {
        AvlTree<int, string> tree = new AvlTree<int, string>();
        HashTable<int, string> table = new HashTable<int, string>();
        tree.Add(1, "one");
        table.Add(1, "one");

        Assert.AreEqual(table.Find(99), tree.Find(99));
        Assert.IsNull(tree.Find(99));
    }

    [TestMethod]
    public void Remove_KeyThatIsNotThere_BothReturnFalse()
    {
        AvlTree<int, string> tree = new AvlTree<int, string>();
        HashTable<int, string> table = new HashTable<int, string>();

        Assert.AreEqual(table.Remove(5), tree.Remove(5));
        Assert.IsFalse(tree.Remove(5));
    }

    [TestMethod]
    public void Remove_EveryKey_BothEndEmpty()
    {
        AvlTree<int, int> tree = new AvlTree<int, int>();
        HashTable<int, int> table = new HashTable<int, int>();

        for (int key = 0; key < 1000; key++)
        {
            tree.Add(key, key);
            table.Add(key, key);
        }
        for (int key = 0; key < 1000; key++)
        {
            Assert.AreEqual(table.Remove(key), tree.Remove(key), "Remove " + key);
        }

        Assert.AreEqual(0, table.Count);
        Assert.AreEqual(0, tree.Count);
        Assert.IsEmpty(tree.ListInOrder());
        Assert.AreEqual(0, tree.Height);
    }

    [TestMethod]
    public void Add_KeysInRisingOrder_TreeStaysBalanced()
    {
        // rising keys are the worst case for a plain search tree, it would become a list
        AvlTree<int, int> tree = new AvlTree<int, int>();

        for (int key = 0; key < 1000; key++)
        {
            tree.Add(key, key);
        }

        Assert.IsTrue(tree.IsBalanced());
        // 1000 keys fit in a balanced tree of height 10, the avl rule allows a little more
        Assert.IsLessThanOrEqualTo(14, tree.Height);
    }
}
