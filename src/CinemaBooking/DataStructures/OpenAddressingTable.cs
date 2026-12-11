// open addressing hash table with linear probing, an experiment next to our chained HashTable (owner: irwin)
// card 481. every item sits straight in the array: if its slot is taken it tries the next one (linear probing).
// removed items leave a deletion marker so a search does not stop too early, and the table never gets
// more than half full (load 0.5). the pseudocode and complexity are in docs/design/open-addressing.md.
// it does not use List, Dictionary, HashSet, Queue or LinkedList from .NET.
using System;
using System.Collections.Generic; // only for EqualityComparer, a comparer, not a collection

namespace CinemaBooking.DataStructures
{
    public class OpenAddressingTable<TKey, TValue> where TKey : notnull
    {
        // the three states a slot can be in
        private const int EMPTY = 0;
        private const int USED = 1;
        private const int DELETED = 2;

        private const int START_SLOTS = 16;

        private TKey[] _keys;
        private TValue[] _values;
        private int[] _states;
        private int _count;
        private int _deleted;

        // a key of a value type, like int, can never be null, so the null check is skipped for it
        private static readonly bool _key_is_reference = !typeof(TKey).IsValueType;

        public OpenAddressingTable()
        {
            _keys = new TKey[START_SLOTS];
            _values = new TValue[START_SLOTS];
            _states = new int[START_SLOTS];
            _count = 0;
            _deleted = 0;
        }

        // how many items are in the table
        public int Count
        {
            get { return _count; }
        }

        // works out the first slot to try for a key, the same way HashTable does
        private int CalculateSlot(TKey key)
        {
            int slot = key.GetHashCode() % _keys.Length;

            if (slot < 0)
            {
                slot = slot + _keys.Length;
            }

            return slot;
        }

        // gives back the slot that holds the key, or -1 if it is not there.
        // it walks forward from the key's slot and stops at the first EMPTY slot, but not at a DELETED one
        private int FindSlot(TKey key)
        {
            int slot = CalculateSlot(key);

            while (_states[slot] != EMPTY)
            {
                if (_states[slot] == USED && EqualityComparer<TKey>.Default.Equals(_keys[slot], key))
                {
                    return slot;
                }

                slot = (slot + 1) % _keys.Length;
            }

            return -1;
        }

        // adds a new key and value. returns false if the key already exists or the key is null
        public bool Add(TKey key, TValue value)
        {
            if (_key_is_reference && key == null)
            {
                return false;
            }

            if (FindSlot(key) != -1)
            {
                return false;
            }

            // never more than half full, deletion markers counted too, so a search always reaches an EMPTY slot
            if ((_count + _deleted + 1) * 2 > _keys.Length)
            {
                Resize();
            }

            int slot = CalculateSlot(key);

            while (_states[slot] == USED)
            {
                slot = (slot + 1) % _keys.Length;
            }

            // a place that was freed by Remove is used again
            if (_states[slot] == DELETED)
            {
                _deleted--;
            }

            _keys[slot] = key;
            _values[slot] = value;
            _states[slot] = USED;
            _count++;
            return true;
        }

        // gives back the value for the key, or the default value if the key is not there
        public TValue? Find(TKey key)
        {
            if (_key_is_reference && key == null)
            {
                return default;
            }

            int slot = FindSlot(key);

            if (slot == -1)
            {
                return default;
            }

            return _values[slot];
        }

        // removes the key and leaves a deletion marker. returns false if the key was not there
        public bool Remove(TKey key)
        {
            if (_key_is_reference && key == null)
            {
                return false;
            }

            int slot = FindSlot(key);

            if (slot == -1)
            {
                return false;
            }

            _states[slot] = DELETED;
            _keys[slot] = default!;
            _values[slot] = default!;
            _count--;
            _deleted++;
            return true;
        }

        // gives back every value in a plain array (in slot order, not in the order they were added)
        public TValue[] ListAll()
        {
            TValue[] result = new TValue[_count];
            int next = 0;

            for (int slot = 0; slot < _states.Length; slot++)
            {
                if (_states[slot] == USED)
                {
                    result[next] = _values[slot];
                    next++;
                }
            }

            return result;
        }

        // makes new arrays and puts back only the real items, so the deletion markers disappear.
        // it doubles the size only if the real items need it, otherwise it keeps the size and just clears the markers
        private void Resize()
        {
            int new_size = _keys.Length;

            if ((_count + 1) * 2 > _keys.Length)
            {
                new_size = _keys.Length * 2;
            }

            TKey[] old_keys = _keys;
            TValue[] old_values = _values;
            int[] old_states = _states;

            _keys = new TKey[new_size];
            _values = new TValue[new_size];
            _states = new int[new_size];
            _count = 0;
            _deleted = 0;

            for (int slot = 0; slot < old_states.Length; slot++)
            {
                if (old_states[slot] == USED)
                {
                    Add(old_keys[slot], old_values[slot]);
                }
            }
        }
    }
}
