// tests for the starting size of the hash table, card 476 F20 (owner: kushal)
using CinemaBooking.DataStructures;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CinemaBooking.Tests
{
    [TestClass]
    public class HashTableSizeTests
    {
        [TestMethod]
        public void SlotsFor_NoItems_GivesTheMinimumOf16()
        {
            Assert.AreEqual(16, HashTable<int, string>.SlotsFor(0));
        }

        [TestMethod]
        public void SlotsFor_12Items_Gives16BecauseTheLoadIsExactly075()
        {
            Assert.AreEqual(16, HashTable<int, string>.SlotsFor(12));
        }

        [TestMethod]
        public void SlotsFor_13Items_Gives32()
        {
            Assert.AreEqual(32, HashTable<int, string>.SlotsFor(13));
        }

        [TestMethod]
        public void SlotsFor_100Items_Gives256()
        {
            Assert.AreEqual(256, HashTable<int, string>.SlotsFor(100));
        }
        [TestMethod]
        public void ForItemCount_100Items_NeverResizesWhileFilling()
        {
            HashTable<int, string> table = HashTable<int, string>.ForItemCount(100);
            int slots_at_start = table.SlotCount;

            for (int i = 1; i <= 100; i++)
            {
                table.Add(i, "film " + i);
            }

            Assert.AreEqual(256, slots_at_start);
            Assert.AreEqual(slots_at_start, table.SlotCount);
            Assert.AreEqual(100, table.Count);
        }

        [TestMethod]
        public void Add_LoadGoesAbove075_TheTableResizes()
        {
            HashTable<int, string> table = new HashTable<int, string>();

            for (int i = 1; i <= 12; i++)
            {
                table.Add(i, "film " + i);
            }

            Assert.AreEqual(16, table.SlotCount);

            table.Add(13, "film 13");

            Assert.AreEqual(32, table.SlotCount);
        }

        [TestMethod]
        public void ForItemCount_FilledTable_StillFindsEveryItem()
        {
            HashTable<int, string> table = HashTable<int, string>.ForItemCount(50);

            for (int i = 1; i <= 50; i++)
            {
                table.Add(i, "film " + i);
            }

            for (int i = 1; i <= 50; i++)
            {
                Assert.AreEqual("film " + i, table.Find(i));
            }
        }
    }
}