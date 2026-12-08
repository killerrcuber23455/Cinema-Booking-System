// open addressing hash table with linear probing, an experiment next to our chained HashTable (owner: irwin)
// card 481. empty for now: every method throws, so Akilesh can write the tests for card 483 at the same time.
// it will not use List, Dictionary, HashSet, Queue or LinkedList from .NET.
using System;

namespace CinemaBooking.DataStructures
{
    public class OpenAddressingTable<TKey, TValue> where TKey : notnull
    {
        // how many items are in the table
        public int Count
        {
            get { throw new NotImplementedException(); }
        }

        // adds a new key and value. returns false if the key already exists
        public bool Add(TKey key, TValue value)
        {
            throw new NotImplementedException();
        }

        // gives back the value for the key, or the default value if the key is not there
        public TValue? Find(TKey key)
        {
            throw new NotImplementedException();
        }

        // removes the key. returns false if the key was not there
        public bool Remove(TKey key)
        {
            throw new NotImplementedException();
        }

        // gives back every value in a plain array
        public TValue[] ListAll()
        {
            throw new NotImplementedException();
        }
    }
}
