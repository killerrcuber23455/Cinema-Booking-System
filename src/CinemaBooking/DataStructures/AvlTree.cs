// our own avl tree, built next to the hash table to compare them, card 482 (owner: divyesh)
// empty for now so the tests can be written first (red). the design is in docs/design/avl-tree.md
namespace CinemaBooking.DataStructures
{
    public class AvlTree<TKey, TValue> where TKey : IComparable<TKey>
    {
        // how many keys are stored
        public int Count
        {
            get { return 0; }
        }

        // the height of the whole tree, 0 while it is empty
        public int Height
        {
            get { return 0; }
        }

        // adds a key and its value. false if the key is null or already in the tree
        public bool Add(TKey key, TValue value)
        {
            return false;
        }

        // finds a value from its key, or the default value if the key is not there
        public TValue? Find(TKey key)
        {
            return default;
        }

        // removes a key and its value. false if the key is null or not in the tree
        public bool Remove(TKey key)
        {
            return false;
        }

        // every value in key order
        public TValue[] ListInOrder()
        {
            return new TValue[0];
        }

        // true if every node keeps the height rule, used by the tests
        public bool IsBalanced()
        {
            return false;
        }
    }
}
