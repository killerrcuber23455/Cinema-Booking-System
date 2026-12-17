// pseudocode for our own avl tree, built next to the hash table to compare them (owner: divyesh)
// card 482. it is an experiment: it only goes into the real program if the timings show it is faster

// an avl tree is a binary search tree that keeps itself balanced.
// smaller keys go on the left, bigger keys on the right, so a find only follows one path down.
// the height rule: at every node the left and right sides may differ in height by 1 at most,
// otherwise the tree could turn into one long line and a find would be as slow as a list
// keys must be comparable (CompareTo gives less than 0, 0 or more than 0)
// the same key twice is refused, the same as our hash table

Declare AvlNode : record
    Key : TKey
    Value : TValue
    Left : AvlNode          // null when there is nothing on the left
    Right : AvlNode         // null when there is nothing on the right
    Height : integer        // a node with no children has height 1
end record

Declare root : AvlNode      // null while the tree is empty
Declare count : integer     // how many keys are stored

// an empty side counts as height 0, so a missing child needs no special case
Procedure HeightOf(ByVal node : AvlNode, ByRef height : integer)
    If node = null then
        height ← 0
    else
        height ← node.Height
    endif
end procedure

// a node is one higher than its taller side
Procedure UpdateHeight(ByRef node : AvlNode)
    Declare left_height, right_height : integer
    call HeightOf(node.Left, left_height)
    call HeightOf(node.Right, right_height)
    node.Height ← 1 + MAX(left_height, right_height)
end procedure

// left height minus right height. it must stay -1, 0 or 1, more than 1 means the left is too tall
Procedure BalanceOf(ByVal node : AvlNode, ByRef balance : integer)
    Declare left_height, right_height : integer
    call HeightOf(node.Left, left_height)
    call HeightOf(node.Right, right_height)
    balance ← left_height - right_height
end procedure

// the left side is too tall, so the left child moves up and this node moves down on its right.
// the left child's right side moves across to this node's left, it is still in the right order:
// bigger than the left child, smaller than this node
Procedure RotateRight(ByRef node : AvlNode)
    Declare pivot : AvlNode
    pivot ← node.Left
    node.Left ← pivot.Right
    pivot.Right ← node
    call UpdateHeight(node)            // node is lower now, so its height is fixed before the pivot's
    call UpdateHeight(pivot)
    node ← pivot                       // the link that pointed at node now points at the new top
end procedure

// the same as RotateRight the other way round, for a right side that is too tall
Procedure RotateLeft(ByRef node : AvlNode)
    Declare pivot : AvlNode
    pivot ← node.Right
    node.Right ← pivot.Left
    pivot.Left ← node
    call UpdateHeight(node)
    call UpdateHeight(pivot)
    node ← pivot
end procedure

// fixes one node after an insert or a delete under it. there are four cases:
// left-left and right-right need one rotation,
// left-right and right-left need two, the first one turns them into left-left or right-right
Procedure Rebalance(ByRef node : AvlNode)
    Declare balance, child_balance : integer
    call UpdateHeight(node)
    call BalanceOf(node, balance)

    If balance > 1 then                                // the left side is too tall
        call BalanceOf(node.Left, child_balance)
        If child_balance < 0 then                      // left-right: the extra height is on the left child's right
            call RotateLeft(node.Left)
        endif
        call RotateRight(node)                         // left-left
    else
        If balance < -1 then                           // the right side is too tall
            call BalanceOf(node.Right, child_balance)
            If child_balance > 0 then                  // right-left: the extra height is on the right child's left
                call RotateRight(node.Right)
            endif
            call RotateLeft(node)                      // right-right
        endif
    endif
end procedure

// adds a key and its value. false if the key is null or already in the tree
Procedure Add(ByVal key : TKey, ByVal value : TValue, ByRef is_added : boolean)
    If key = null then
        is_added ← false
    else
        call Insert(root, key, value, is_added)
        If is_added then
            count ← count + 1
        endif
    endif
end procedure

// goes down like a binary search and adds the new node at the bottom.
// on the way back up every node it passed is rebalanced, because only those heights changed
Procedure Insert(ByRef node : AvlNode, ByVal key : TKey, ByVal value : TValue, ByRef is_added : boolean)
    Declare compare : integer
    If node = null then
        node ← new AvlNode(key, value, Left ← null, Right ← null, Height ← 1)
        is_added ← true
    else
        compare ← key.CompareTo(node.Key)
        If compare = 0 then
            is_added ← false                           // the key is already here, nothing changes
        else
            If compare < 0 then
                call Insert(node.Left, key, value, is_added)
            else
                call Insert(node.Right, key, value, is_added)
            endif
            If is_added then
                call Rebalance(node)
            endif
        endif
    endif
end procedure

// finds a value from its key. a loop is enough here, there is nothing to fix on the way back
Procedure Find(ByVal key : TKey, ByRef value : TValue, ByRef is_found : boolean)
    Declare current : AvlNode
    Declare compare : integer
    current ← root
    is_found ← false
    While current <> null AND is_found = false
        compare ← key.CompareTo(current.Key)
        If compare = 0 then
            value ← current.Value
            is_found ← true
        else
            If compare < 0 then
                current ← current.Left
            else
                current ← current.Right
            endif
        endif
    endwhile
    If is_found = false then
        value ← default
    endif
end procedure

// removes a key and its value. false if the key is null or not in the tree
Procedure Remove(ByVal key : TKey, ByRef is_removed : boolean)
    If key = null then
        is_removed ← false
    else
        call Delete(root, key, is_removed)
        If is_removed then
            count ← count - 1
        endif
    endif
end procedure

// finds the key, takes its node out, then rebalances every node on the way back up
Procedure Delete(ByRef node : AvlNode, ByVal key : TKey, ByRef is_removed : boolean)
    Declare compare : integer
    Declare smallest : AvlNode
    Declare ignored : boolean
    If node = null then
        is_removed ← false                             // fell off the bottom, the key is not here
    else
        compare ← key.CompareTo(node.Key)
        If compare < 0 then
            call Delete(node.Left, key, is_removed)
        else
            If compare > 0 then
                call Delete(node.Right, key, is_removed)
            else
                is_removed ← true
                If node.Left = null then
                    node ← node.Right                  // nothing on the left, the right side takes its place (it can be null)
                else
                    If node.Right = null then
                        node ← node.Left               // nothing on the right, the left side takes its place
                    else
                        // two children: the smallest key on the right is the next key in order,
                        // so it can take this node's place without breaking the order. it is copied here
                        // and then deleted from the right side, where it has no left child so it is easy to remove
                        smallest ← node.Right
                        While smallest.Left <> null
                            smallest ← smallest.Left
                        endwhile
                        node.Key ← smallest.Key
                        node.Value ← smallest.Value
                        call Delete(node.Right, smallest.Key, ignored)
                    endif
                endif
            endif
        endif
        If is_removed AND node <> null then
            call Rebalance(node)
        endif
    endif
end procedure

// gives every value in key order: the left side first, then the node, then the right side
Procedure ListInOrder(ByRef values : array of TValue)
    Declare next_index : integer
    values ← new array of TValue with count places
    next_index ← 0
    call Walk(root, values, next_index)
end procedure

Procedure Walk(ByVal node : AvlNode, ByRef values : array of TValue, ByRef next_index : integer)
    If node <> null then
        call Walk(node.Left, values, next_index)
        values[next_index] ← node.Value
        next_index ← next_index + 1
        call Walk(node.Right, values, next_index)
    endif
end procedure

// used by the tests: true if every node keeps the height rule and has the right height stored
Procedure IsBalanced(ByVal node : AvlNode, ByRef is_balanced : boolean, ByRef height : integer)
    Declare left_ok, right_ok : boolean
    Declare left_height, right_height : integer
    If node = null then
        is_balanced ← true
        height ← 0
    else
        call IsBalanced(node.Left, left_ok, left_height)
        call IsBalanced(node.Right, right_ok, right_height)
        height ← 1 + MAX(left_height, right_height)
        is_balanced ← left_ok AND right_ok AND ABS(left_height - right_height) <= 1 AND node.Height = height
    endif
end procedure

// time complexity, n is the number of keys
// find: avl tree O(log n) every time. our hash table O(1) on average but O(n) if every key lands in one slot.
//       the sorted array O(log n) with binary search
// insert: avl tree O(log n). hash table O(1) on average, O(n) on the insert that makes it resize.
//         sorted array O(n), the items after the new one all move up one place
// delete: avl tree O(log n). hash table O(1) on average. sorted array O(n), the items after it move down
// every key in order: avl tree O(n) with the walk. hash table O(n log n), it has to be sorted first.
//                     sorted array O(n), it is already in order
// the tree never gets taller than about 1.44 times log2(n), so even its worst case stays O(log n).
// each insert or delete rotates at most once per node on the way up, and one rotation only moves three links
// what we expect: the hash table is fastest for finding one id or email, the avl tree is best when the keys
// are needed in order after many changes, the sorted array finds fast but is slow to change.
// the measured numbers go in docs/testing/timing-results.md
