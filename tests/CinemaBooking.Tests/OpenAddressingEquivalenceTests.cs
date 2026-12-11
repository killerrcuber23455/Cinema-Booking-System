// card 483: the open addressing table must give the same answers as our chained hash table for the same work (owner: akilesh)
// the chained HashTable is the one we trust, so the same keys go into both and every answer is compared.
// red first: OpenAddressingTable (card 481, irwin) is empty at the moment and every method throws.
using CinemaBooking.DataStructures;

namespace CinemaBooking.Tests;

[TestClass]
public class OpenAddressingEquivalenceTests
{
    private const int OPERATIONS = 5000;

    // small key range on purpose, so keys are added twice and removed often
    private const int KEY_RANGE = 500;

    [TestMethod]
    [DataRow(1)]
    [DataRow(2)]
    [DataRow(3)]
    public void RandomWork_OpenAddressingAndHashTable_GiveTheSameAnswers(int seed)
    {
        OpenAddressingTable<int, int> open_table = new OpenAddressingTable<int, int>();
        HashTable<int, int> table = new HashTable<int, int>();
        Random random = new Random(seed);

        for (int step = 0; step < OPERATIONS; step++)
        {
            int key = random.Next(KEY_RANGE);
            int kind = random.Next(3);

            if (kind == 0)
            {
                Assert.AreEqual(table.Add(key, key * 10), open_table.Add(key, key * 10), "step " + step + ": Add " + key);
            }
            else if (kind == 1)
            {
                Assert.AreEqual(table.Remove(key), open_table.Remove(key), "step " + step + ": Remove " + key);
            }
            else
            {
                Assert.AreEqual(table.Find(key), open_table.Find(key), "step " + step + ": Find " + key);
            }

            Assert.AreEqual(table.Count, open_table.Count, "step " + step + ": Count");
        }
    }

    [TestMethod]
    public void ListAll_AfterRandomAdds_HasTheSameValuesAsTheHashTable()
    {
        OpenAddressingTable<int, int> open_table = new OpenAddressingTable<int, int>();
        HashTable<int, int> table = new HashTable<int, int>();
        Random random = new Random(4);

        for (int number = 0; number < 1000; number++)
        {
            int key = random.Next(100000);
            open_table.Add(key, key);
            table.Add(key, key);
        }

        // neither table promises an order, so both lists are sorted before they are compared
        int[] expected = table.ListAll();
        int[] actual = open_table.ListAll();
        Array.Sort(expected);
        Array.Sort(actual);

        Assert.AreEqual(expected.Length, actual.Length);
        for (int index = 0; index < expected.Length; index++)
        {
            Assert.AreEqual(expected[index], actual[index], "place " + index);
        }
    }

    [TestMethod]
    public void Add_DuplicateKey_BothRefuseAndKeepTheFirstValue()
    {
        OpenAddressingTable<int, string> open_table = new OpenAddressingTable<int, string>();
        HashTable<int, string> table = new HashTable<int, string>();

        Assert.AreEqual(table.Add(7, "first"), open_table.Add(7, "first"));
        Assert.AreEqual(table.Add(7, "second"), open_table.Add(7, "second"));

        Assert.AreEqual(table.Find(7), open_table.Find(7));
        Assert.AreEqual("first", open_table.Find(7));
        Assert.AreEqual(table.Count, open_table.Count);
    }

    [TestMethod]
    public void Find_KeyThatWasNeverAdded_BothReturnTheDefault()
    {
        OpenAddressingTable<int, string> open_table = new OpenAddressingTable<int, string>();
        HashTable<int, string> table = new HashTable<int, string>();
        open_table.Add(1, "one");
        table.Add(1, "one");

        Assert.AreEqual(table.Find(99), open_table.Find(99));
        Assert.IsNull(open_table.Find(99));
    }

    [TestMethod]
    public void Remove_KeyThatIsNotThere_BothReturnFalse()
    {
        OpenAddressingTable<int, string> open_table = new OpenAddressingTable<int, string>();
        HashTable<int, string> table = new HashTable<int, string>();

        Assert.AreEqual(table.Remove(5), open_table.Remove(5));
        Assert.IsFalse(open_table.Remove(5));
    }

    [TestMethod]
    public void Remove_KeyInTheMiddleOfACollidingRun_OthersAreStillFound()
    {
        // keys that are far apart by the same step usually land in the same slot, so they form one run.
        // taking one out of the middle must not hide the ones after it (the usual mistake with linear probing)
        OpenAddressingTable<int, int> open_table = new OpenAddressingTable<int, int>();
        int[] keys = { 0, 16, 32, 48, 64, 80 };

        for (int index = 0; index < keys.Length; index++)
        {
            open_table.Add(keys[index], keys[index] + 1);
        }

        Assert.IsTrue(open_table.Remove(32));

        // the values are int, so a missing key gives the default value 0, not null (the same as HashTable)
        Assert.AreEqual(0, open_table.Find(32));
        for (int index = 0; index < keys.Length; index++)
        {
            if (keys[index] != 32)
            {
                Assert.AreEqual(keys[index] + 1, open_table.Find(keys[index]), "key " + keys[index]);
            }
        }
        Assert.AreEqual(5, open_table.Count);
    }

    [TestMethod]
    public void Add_AfterARemove_TheFreedPlaceCanBeUsedAgain()
    {
        OpenAddressingTable<int, int> open_table = new OpenAddressingTable<int, int>();
        for (int key = 0; key < 100; key += 10)
        {
            open_table.Add(key, key);
        }

        Assert.IsTrue(open_table.Remove(30));
        Assert.IsTrue(open_table.Add(30, 333));

        Assert.AreEqual(333, open_table.Find(30));
        Assert.AreEqual(10, open_table.Count);
    }

    [TestMethod]
    public void Add_ManyKeys_EveryKeyIsStillFoundAfterTheTableGrows()
    {
        OpenAddressingTable<int, int> open_table = new OpenAddressingTable<int, int>();

        for (int key = 0; key < 10000; key++)
        {
            Assert.IsTrue(open_table.Add(key, key * 2));
        }

        Assert.AreEqual(10000, open_table.Count);
        for (int key = 0; key < 10000; key++)
        {
            Assert.AreEqual(key * 2, open_table.Find(key), "key " + key);
        }
    }

    [TestMethod]
    public void Add_NegativeKeys_BothTablesFindThem()
    {
        // a negative hash code must not give a negative slot
        OpenAddressingTable<int, int> open_table = new OpenAddressingTable<int, int>();
        HashTable<int, int> table = new HashTable<int, int>();

        for (int key = -50; key < 0; key++)
        {
            Assert.AreEqual(table.Add(key, key), open_table.Add(key, key));
        }
        for (int key = -50; key < 0; key++)
        {
            Assert.AreEqual(table.Find(key), open_table.Find(key), "key " + key);
        }
    }

    [TestMethod]
    public void Remove_EveryKey_BothEndEmpty()
    {
        OpenAddressingTable<int, int> open_table = new OpenAddressingTable<int, int>();
        HashTable<int, int> table = new HashTable<int, int>();

        for (int key = 0; key < 1000; key++)
        {
            open_table.Add(key, key);
            table.Add(key, key);
        }
        for (int key = 0; key < 1000; key++)
        {
            Assert.AreEqual(table.Remove(key), open_table.Remove(key), "Remove " + key);
        }

        Assert.AreEqual(0, table.Count);
        Assert.AreEqual(0, open_table.Count);
        Assert.IsEmpty(open_table.ListAll());
    }
}
