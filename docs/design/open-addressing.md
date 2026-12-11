# Pseudocode: open addressing hash table (card 481)

Owner: Irwin. Week 8 (hash tables). Card 481, an experiment next to Kushal's chained HashTable.

Our HashTable keeps a small linked list in each slot, so two keys with the same slot sit in the same list (chaining). OpenAddressingTable does it the other way: every item sits straight in the array. If the slot is taken, it tries the next slot, then the next one, until it finds a free one. This is called linear probing.

Moreover, it has the same public methods as HashTable (Add, Find, Remove, Count and ListAll), so Akilesh's tests for card 483 can run the same work on both tables and compare every answer.

## How a slot looks

Each slot has a state:

- EMPTY: never used. A search can stop here, because the key cannot be further on.
- USED: holds a key and a value.
- DELETED: a deletion marker. It held an item that was removed.

The marker is needed because of probing. If key B was placed one slot after key A because of a collision, and A is then removed, an EMPTY slot there would stop the search before it reaches B, so B would look lost. A DELETED slot says "keep going", hence B is still found.

## Pseudocode

```text
FIND_SLOT(key)
    // gives back the slot that holds key, or -1
    slot = HASH(key)
    WHILE state[slot] IS NOT EMPTY
        IF state[slot] IS USED AND keys[slot] EQUALS key
            RETURN slot
        END IF
        slot = (slot + 1) MOD size          // linear probing, go round to 0 at the end
    END WHILE
    RETURN -1
END

HASH(key)
    slot = key.hash_code MOD size
    IF slot < 0
        slot = slot + size                   // negative hash codes, like negative ids
    END IF
    RETURN slot
END

ADD(key, value)
    IF FIND_SLOT(key) IS NOT -1
        RETURN FALSE                         // the key is already there, keep the first value
    END IF
    IF (count + deleted + 1) * 2 > size
        RESIZE()                             // never more than half full, markers counted too
    END IF
    slot = HASH(key)
    WHILE state[slot] IS USED
        slot = (slot + 1) MOD size
    END WHILE
    IF state[slot] IS DELETED
        deleted = deleted - 1                // a freed place is used again
    END IF
    keys[slot] = key, values[slot] = value, state[slot] = USED
    count = count + 1
    RETURN TRUE
END

FIND(key)
    slot = FIND_SLOT(key)
    IF slot IS -1
        RETURN the default value
    END IF
    RETURN values[slot]
END

REMOVE(key)
    slot = FIND_SLOT(key)
    IF slot IS -1
        RETURN FALSE
    END IF
    state[slot] = DELETED, keys[slot] = default, values[slot] = default
    count = count - 1
    deleted = deleted + 1
    RETURN TRUE
END

RESIZE()
    // grow only if the real items need it, otherwise only clear the markers
    IF (count + 1) * 2 > size
        new_size = size * 2
    ELSE
        new_size = size
    END IF
    old arrays = the current arrays
    make new empty arrays of new_size, count = 0, deleted = 0
    FOR EACH slot IN the old arrays
        IF its state IS USED
            ADD(its key, its value)          // markers are not copied, so they disappear
        END IF
    END FOR
END

LIST_ALL()
    result = new array of count values, next = 0
    FOR EACH slot
        IF state[slot] IS USED
            result[next] = values[slot], next = next + 1
        END IF
    END FOR
    RETURN result
END
```

## Complexity

I chose a load of 0.5: the table resizes before more than half of its slots are USED or DELETED. With linear probing, the average number of slots looked at is about (1 + 1/(1 - a)) / 2 for a key that is found and (1 + 1/(1 - a)^2) / 2 for a key that is not there, where a is the load. At a = 0.5 that is about 1.5 and 2.5 slots. Thus Add, Find and Remove are O(1) on average.

Nevertheless, the worst case is O(n): if many keys land next to each other they make one long run (clustering), and a search may walk the whole run. Keeping the load at 0.5 keeps these runs short, and counting the markers in the load means a search always reaches an EMPTY slot and stops.

RESIZE is O(n), because every item is put back. Since the size doubles each time, it happens rarely, hence Add is still O(1) on average over many adds (amortised). LIST_ALL is O(size), and size is at most about 4 times count.

For memory, the table uses three arrays of size slots (states, keys, values) and no node objects, whereas the chained HashTable makes a list and an entry object for every item. In addition to that, the open table needs more empty slots, because it must stay at most half full, while HashTable allows 0.75.
