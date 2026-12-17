// our own hash table that uses separate chaining and our linked list (owner: kushal)
// it stores a key and a value in each slot. it does not use List, Dictionary,
// HashSet, Queue or LinkedList from .NET.
using System;
using System.Collections.Generic; // only for EqualityComparer, a comparer, not a collection

namespace CinemaBooking.DataStructures
{
    // holds one key and one value inside the hash table
    public class HashTableEntry<TKey, TValue>
    {
        public TKey Key { get; set; }
        public TValue Value { get; set; }

        public HashTableEntry(TKey key, TValue value)
        {
            Key = key;
            Value = value;
        }
    }

    // custom hash table that uses our own linked list for chaining
    public class HashTable<TKey, TValue> where TKey : notnull
    {
        private ChainList<HashTableEntry<TKey, TValue>>?[] _slots;
        private int _count;

        private const double RESIZE_AT = 0.75;

        // a key of a value type, like int, can never be null, so the null check is skipped for it.
        // checking it anyway would box the key and allocate memory on every call (card 476, F15)
        private static readonly bool _key_is_reference = !typeof(TKey).IsValueType;

        // compares the key of an entry with the key we look for. it is made once and shared, and
        // EqualityComparer compares two keys without boxing them (card 476, F15)
        private static readonly Func<HashTableEntry<TKey, TValue>, TKey, bool> _same_key =
            (entry, wanted) => EqualityComparer<TKey>.Default.Equals(entry.Key, wanted);

        public int Count
        {
            get { return _count; }
        }

        // how many slots the table has now (card 476, F20)
        public int SlotCount
        {
            get { return _slots.Length; }
        }

        // the number of slots that fits the given number of items without a resize:
        // 16, doubled until the load is at most 0.75 (card 476, F20)
        public static int SlotsFor(int item_count)
        {
            int slots = 16;

            while ((double)item_count / slots > RESIZE_AT)
            {
                slots = slots * 2;
            }

            return slots;
        }

        // makes a table that is big enough for the given number of items, so it does not resize while it is filled
        public static HashTable<TKey, TValue> ForItemCount(int item_count)
        {
            return new HashTable<TKey, TValue>(SlotsFor(item_count));
        }

        public HashTable(int initial_slots = 16)
        {
            _slots = new ChainList<HashTableEntry<TKey, TValue>>?[initial_slots];
            _count = 0;
        }

        // works out which slot a key belongs in
        private int CalculateSlot(TKey key)
        {
            int hash_code = key.GetHashCode();
            int slot = hash_code % _slots.Length;

            if (slot < 0)
            {
                slot = slot + _slots.Length;
            }

            return slot;
        }

        // adds a new key and value. returns false if the key already exists or the key is null.
        public bool Add(TKey key, TValue value)
        {
            if (_key_is_reference && key == null)
            {
                return false;
            }

            int slot = CalculateSlot(key);

            ChainList<HashTableEntry<TKey, TValue>>? chain = _slots[slot];

            if (chain == null)
            {
                chain = new ChainList<HashTableEntry<TKey, TValue>>();
                _slots[slot] = chain;
            }

            HashTableEntry<TKey, TValue>? existing_entry = chain.FindWith(key, _same_key);

            if (existing_entry != null)
            {
                return false;
            }

            HashTableEntry<TKey, TValue> new_entry = new HashTableEntry<TKey, TValue>(key, value);
            chain.Add(new_entry);
            _count++;

            if (NeedsResizing())
            {
                Resize();
            }

            return true;
        }

        // finds a value using its key. returns the value or the default value.
        public TValue? Find(TKey key)
        {
            if (_key_is_reference && key == null)
            {
                return default;
            }

            int slot = CalculateSlot(key);

            ChainList<HashTableEntry<TKey, TValue>>? chain = _slots[slot];

            if (chain == null)
            {
                return default;
            }

            HashTableEntry<TKey, TValue>? found_entry = chain.FindWith(key, _same_key);

            if (found_entry == null)
            {
                return default;
            }

            return found_entry.Value;
        }

        // removes a key and its value. returns true if the key was found.
        public bool Remove(TKey key)
        {
            if (_key_is_reference && key == null)
            {
                return false;
            }

            int slot = CalculateSlot(key);

            ChainList<HashTableEntry<TKey, TValue>>? chain = _slots[slot];

            if (chain == null)
            {
                return false;
            }

            bool is_removed = chain.RemoveWith(key, _same_key);

            if (is_removed)
            {
                _count--;
            }

            return is_removed;
        }

        // checks whether the hash table is more than 75 percent full
        private bool NeedsResizing()
        {
            double load_factor = (double)_count / _slots.Length;

            return load_factor > RESIZE_AT;
        }

        // makes a bigger hash table and moves every entry into its new slot
        private void Resize()
        {
            ChainList<HashTableEntry<TKey, TValue>>?[] old_slots = _slots;

            _slots = new ChainList<HashTableEntry<TKey, TValue>>?[old_slots.Length * 2];
            _count = 0;

            for (int slot = 0; slot < old_slots.Length; slot++)
            {
                ChainList<HashTableEntry<TKey, TValue>>? old_chain = old_slots[slot];

                if (old_chain == null)
                {
                    continue;
                }

                HashTableEntry<TKey, TValue>[] entries = old_chain.ListAll();

                for (int entry_index = 0; entry_index < entries.Length; entry_index++)
                {
                    HashTableEntry<TKey, TValue> entry = entries[entry_index];

                    int new_slot = CalculateSlot(entry.Key);

                    ChainList<HashTableEntry<TKey, TValue>>? new_chain = _slots[new_slot];

                    if (new_chain == null)
                    {
                        new_chain = new ChainList<HashTableEntry<TKey, TValue>>();
                        _slots[new_slot] = new_chain;
                    }

                    new_chain.Add(entry);
                    _count++;
                }
            }
        }

        // returns every value in a plain array, without using a built-in collection
        public TValue[] ListAll()
        {
            TValue[] values = new TValue[_count];
            int value_index = 0;

            for (int slot = 0; slot < _slots.Length; slot++)
            {
                ChainList<HashTableEntry<TKey, TValue>>? chain = _slots[slot];

                if (chain == null)
                {
                    continue;
                }

                HashTableEntry<TKey, TValue>[] entries = chain.ListAll();

                for (int entry_index = 0; entry_index < entries.Length; entry_index++)
                {
                    values[value_index] = entries[entry_index].Value;
                    value_index++;
                }
            }

            return values;
        }
    }
}