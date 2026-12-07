// our own avl tree, built next to the hash table to compare them, card 482 (owner: divyesh)
// the design and the pseudocode are in docs/design/avl-tree.md. it does not use any .NET collection.
// smaller keys go left, bigger keys go right, and at every node the two sides may differ in height by 1 at most,
// so a find, an add and a remove only ever follow one short path down the tree
namespace CinemaBooking.DataStructures
{
    public class AvlTree<TKey, TValue> where TKey : IComparable<TKey>
    {
        // one place in the tree: a key, its value, the two sides and the height of this part of the tree
        private class AvlNode
        {
            public TKey Key;
            public TValue Value;
            public AvlNode? Left;
            public AvlNode? Right;
            public int Height;

            public AvlNode(TKey key, TValue value)
            {
                Key = key;
                Value = value;
                Height = 1; // a node with no children has height 1
            }
        }

        private AvlNode? _root;
        private int _count;

        // how many keys are stored
        public int Count
        {
            get { return _count; }
        }

        // the height of the whole tree, 0 while it is empty
        public int Height
        {
            get { return HeightOf(_root); }
        }

        // adds a key and its value. false if the key is null or already in the tree
        public bool Add(TKey key, TValue value)
        {
            if (key == null)
            {
                return false;
            }

            bool is_added = false;
            _root = Insert(_root, key, value, ref is_added);
            if (is_added)
            {
                _count++;
            }
            return is_added;
        }

        // finds a value from its key, or the default value if the key is not there.
        // a loop is enough here, there is nothing to fix on the way back up
        public TValue? Find(TKey key)
        {
            if (key == null)
            {
                return default;
            }

            AvlNode? current = _root;
            while (current != null)
            {
                int compare = key.CompareTo(current.Key);
                if (compare == 0)
                {
                    return current.Value;
                }
                current = compare < 0 ? current.Left : current.Right;
            }
            return default;
        }

        // removes a key and its value. false if the key is null or not in the tree
        public bool Remove(TKey key)
        {
            if (key == null)
            {
                return false;
            }

            bool is_removed = false;
            _root = Delete(_root, key, ref is_removed);
            if (is_removed)
            {
                _count--;
            }
            return is_removed;
        }

        // every value in key order: the left side first, then the node, then the right side
        public TValue[] ListInOrder()
        {
            TValue[] values = new TValue[_count];
            int next_index = 0;
            Walk(_root, values, ref next_index);
            return values;
        }

        // true if every node keeps the height rule and has the right height stored, used by the tests
        public bool IsBalanced()
        {
            int height;
            return CheckBalanced(_root, out height);
        }

        // an empty side counts as height 0, so a missing child needs no special case
        private static int HeightOf(AvlNode? node)
        {
            return node == null ? 0 : node.Height;
        }

        // a node is one higher than its taller side
        private static void UpdateHeight(AvlNode node)
        {
            node.Height = 1 + Math.Max(HeightOf(node.Left), HeightOf(node.Right));
        }

        // left height minus right height. it must stay -1, 0 or 1
        private static int BalanceOf(AvlNode node)
        {
            return HeightOf(node.Left) - HeightOf(node.Right);
        }

        // the left side is too tall, so the left child moves up and this node moves down on its right.
        // the left child's right side moves across to this node's left, it is still in the right order
        private static AvlNode RotateRight(AvlNode node)
        {
            AvlNode pivot = node.Left!;
            node.Left = pivot.Right;
            pivot.Right = node;
            UpdateHeight(node); // node is lower now, so its height is fixed before the pivot's
            UpdateHeight(pivot);
            return pivot;       // the caller links the new top in place of node
        }

        // the same as RotateRight the other way round, for a right side that is too tall
        private static AvlNode RotateLeft(AvlNode node)
        {
            AvlNode pivot = node.Right!;
            node.Right = pivot.Left;
            pivot.Left = node;
            UpdateHeight(node);
            UpdateHeight(pivot);
            return pivot;
        }

        // fixes one node after an add or a remove under it. left-left and right-right need one rotation,
        // left-right and right-left need two, the first one turns them into left-left or right-right
        private static AvlNode Rebalance(AvlNode node)
        {
            UpdateHeight(node);
            int balance = BalanceOf(node);

            if (balance > 1) // the left side is too tall
            {
                if (BalanceOf(node.Left!) < 0) // left-right
                {
                    node.Left = RotateLeft(node.Left!);
                }
                return RotateRight(node); // left-left
            }

            if (balance < -1) // the right side is too tall
            {
                if (BalanceOf(node.Right!) > 0) // right-left
                {
                    node.Right = RotateRight(node.Right!);
                }
                return RotateLeft(node); // right-right
            }

            return node;
        }

        // goes down like a binary search and adds the new node at the bottom.
        // on the way back up every node it passed is rebalanced, because only those heights changed
        private static AvlNode Insert(AvlNode? node, TKey key, TValue value, ref bool is_added)
        {
            if (node == null)
            {
                is_added = true;
                return new AvlNode(key, value);
            }

            int compare = key.CompareTo(node.Key);
            if (compare == 0)
            {
                is_added = false; // the key is already here, nothing changes
                return node;
            }

            if (compare < 0)
            {
                node.Left = Insert(node.Left, key, value, ref is_added);
            }
            else
            {
                node.Right = Insert(node.Right, key, value, ref is_added);
            }

            return is_added ? Rebalance(node) : node;
        }

        // finds the key, takes its node out, then rebalances every node on the way back up
        private static AvlNode? Delete(AvlNode? node, TKey key, ref bool is_removed)
        {
            if (node == null)
            {
                is_removed = false; // fell off the bottom, the key is not here
                return null;
            }

            int compare = key.CompareTo(node.Key);
            if (compare < 0)
            {
                node.Left = Delete(node.Left, key, ref is_removed);
            }
            else if (compare > 0)
            {
                node.Right = Delete(node.Right, key, ref is_removed);
            }
            else
            {
                is_removed = true;
                if (node.Left == null)
                {
                    return node.Right; // nothing on the left, the right side takes its place (it can be null)
                }
                if (node.Right == null)
                {
                    return node.Left;  // nothing on the right, the left side takes its place
                }

                // two children: the smallest key on the right is the next key in order,
                // so it can take this node's place without breaking the order. it is copied here
                // and then deleted from the right side, where it has no left child so it is easy to remove
                AvlNode smallest = node.Right;
                while (smallest.Left != null)
                {
                    smallest = smallest.Left;
                }
                node.Key = smallest.Key;
                node.Value = smallest.Value;
                bool ignored = false;
                node.Right = Delete(node.Right, smallest.Key, ref ignored);
            }

            return is_removed ? Rebalance(node) : node;
        }

        // the left side, then the node, then the right side, so the values come out in key order
        private static void Walk(AvlNode? node, TValue[] values, ref int next_index)
        {
            if (node == null)
            {
                return;
            }
            Walk(node.Left, values, ref next_index);
            values[next_index] = node.Value;
            next_index++;
            Walk(node.Right, values, ref next_index);
        }

        // checks the height rule at every node and that the stored height is right
        private static bool CheckBalanced(AvlNode? node, out int height)
        {
            if (node == null)
            {
                height = 0;
                return true;
            }

            int left_height;
            int right_height;
            bool left_ok = CheckBalanced(node.Left, out left_height);
            bool right_ok = CheckBalanced(node.Right, out right_height);
            height = 1 + Math.Max(left_height, right_height);

            return left_ok && right_ok
                && Math.Abs(left_height - right_height) <= 1
                && node.Height == height;
        }
    }
}
