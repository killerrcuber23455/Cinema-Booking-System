// tests for the memory used by the hash table find, card 476 F15 (owner: kushal)
using System;
using CinemaBooking.DataStructures;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CinemaBooking.Tests
{
    [TestClass]
    public class HashTableAllocationTests
    {
        public TestContext TestContext { get; set; } = null!;

        private const int FINDS = 10000;

        // counts the bytes allocated by FINDS finds of one key, after a warm up
        private long BytesUsedByFinds(HashTable<int, string> table, int key)
        {
            for (int i = 0; i < 100; i++)
            {
                table.Find(key);
            }

            long before = GC.GetAllocatedBytesForCurrentThread();

            for (int i = 0; i < FINDS; i++)
            {
                table.Find(key);
            }

            long after = GC.GetAllocatedBytesForCurrentThread();
            long bytes = after - before;

            TestContext.WriteLine("bytes per find: " + ((double)bytes / FINDS));
            return bytes;
        }

        [TestMethod]
        public void Find_ExistingKey_AllocatesNothing()
        {
            HashTable<int, string> table = new HashTable<int, string>();
            table.Add(1, "a");
            table.Add(2, "b");

            Assert.AreEqual(0L, BytesUsedByFinds(table, 2));
        }

        [TestMethod]
        public void Find_MissingKeyInAUsedSlot_AllocatesNothing()
        {
            // 1 and 17 share a slot in a table of 16 slots, and so does 33
            HashTable<int, string> table = new HashTable<int, string>();
            table.Add(1, "a");
            table.Add(17, "b");

            Assert.AreEqual(0L, BytesUsedByFinds(table, 33));
        }

        [TestMethod]
        public void Find_KeysInTheSameSlot_EachGetsItsOwnValue()
        {
            HashTable<int, string> table = new HashTable<int, string>();
            table.Add(1, "a");
            table.Add(17, "b");
            table.Add(33, "c");

            Assert.AreEqual("a", table.Find(1));
            Assert.AreEqual("b", table.Find(17));
            Assert.AreEqual("c", table.Find(33));
            Assert.IsNull(table.Find(49));
        }

        [TestMethod]
        public void Find_StringKeys_StillFindsEachValue()
        {
            HashTable<string, int> table = new HashTable<string, int>();
            table.Add("ann@mail.com", 1);
            table.Add("bob@mail.com", 2);

            Assert.AreEqual(2, table.Find("bob@mail.com"));
            Assert.AreEqual(0, table.Find("nobody@mail.com"));
        }
    }
}