# Hash Table and Search Time Complexity



Owner: Kushal C Bhagan  

Card: 301



## Purpose



This document explains the time complexity of adding, finding, removing and searching films in our custom hash table.



Films are stored using their `Id` as the key. Collisions are handled using our own linked lists. This is called separate chaining.



In this analysis:



- `n` means the number of films stored.

- `m` means the number of slots in the hash table.



## Find a film by ID



The hash table uses the film ID to calculate a slot index. It then checks the linked list at that slot for a matching ID.



| Case | Time complexity | Explanation |

|---|---:|---|

| Best | O(1) | The film is the first item checked, or the slot is empty. |

| Average | O(1) | Keys are spread evenly and the load factor stays low, so chains stay short. |

| Worst | O(n) | All films could be in one chain, so every item may need to be checked. |



## Add a film



The hash table uses the film ID to calculate a slot index. It checks that slot’s chain for a duplicate ID. If the ID is not present, a new node is added at the front.



| Case | Time complexity | Explanation |

|---|---:|---|

| Best | O(1) | The slot is empty, so the film can be added immediately. |

| Average | O(1) | With evenly spread keys and a low load factor, the chain checked for duplicates is short. |

| Worst | O(n) | All films could be in one chain, so every existing ID may need to be checked. |



## Remove a film by ID



The hash table uses the film ID to calculate a slot index. It searches that slot’s chain for the matching ID. If the film is found, the links are changed to remove its node while keeping the rest of the chain connected.



| Case | Time complexity | Explanation |

|---|---:|---|

| Best | O(1) | The film is the first node checked, or the slot is empty. |

| Average | O(1) | With evenly spread keys and a low load factor, only a short chain needs to be searched. |

| Worst | O(n) | All films could be in one chain, so every node may need to be checked. |



## Resize the hash table



The load factor is calculated as `n / m`: the number of films divided by the number of slots.



When the load factor becomes greater than 0.75, the table doubles its capacity. Each existing film must be placed into its new slot because the number of slots has changed.



| Case | Time complexity | Explanation |

|---|---:|---|

| Resize | O(n) | Every existing film must be moved into the larger table. |



Adding a film has an expected amortised time of O(1), assuming keys are spread evenly. Amortised means the occasional resize cost is spread across many additions.



## Search films by title



Title search checks every film because the user may search for part of a title, in any combination of upper-case and lower-case letters.



| Case | Time complexity | Explanation |

|---|---:|---|

| Best | O(n) | Every film must still be checked because the search text can match any part of a title. |

| Average | O(n) | Every film title is checked against the search text. |

| Worst | O(n) | Every film title is checked, including when no film matches. |



## Search films by genre



Genre search checks every film because films with the same genre may be stored in different hash-table slots.



| Case | Time complexity | Explanation |

|---|---:|---|

| Best | O(n) | Every film must be checked because matching films can be in any slot. |

| Average | O(n) | Every film genre is checked against the selected genre. |

| Worst | O(n) | Every film genre is checked, including when no film matches. |



## Summary



| Operation | Best | Average | Worst |

|---|---:|---:|---:|

| Find film by ID | O(1) | O(1) | O(n) |

| Add film | O(1) | O(1) | O(n) |

| Remove film by ID | O(1) | O(1) | O(n) |

| Resize hash table | O(n) | O(n) | O(n) |

| Search films by title | O(n) | O(n) | O(n) |

| Search films by genre | O(n) | O(n) | O(n) |



These average costs assume evenly spread keys and a low load factor. Film IDs are integers, so hashing and comparing each ID are treated as constant-time operations.

## Measured times (card 425)

I measured these for card 425, and the full table is in timing-results.md. Each number is the average of 5 runs in ms, in a Debug build, and the search times are for 100 searches together.

| Operation | Big O | n = 1,000 | n = 10,000 | n = 100,000 |
|---|---|---|---|---|
| Merge sort by title | O(n log n) | 0.61 | 9.67 | 119.60 |
| Bubble sort by title (baseline only) | O(n squared) | 13.67 | 1701.32 | not run (too slow) |
| Linear search, 100 searches | O(n) each | 10.63 | 77.68 | 876.55 |
| Binary search, 100 searches | O(log n) each | 0.034 | 0.026 | 0.039 |
| Hash table lookup by id, 100 lookups | O(1) each | 0.019 | 0.020 | 0.007 |

The numbers match Big O. When n grows 10 times, merge sort gets about 13 times slower and bubble sort about 124 times slower, close to the 13 and 100 that O(n log n) and O(n squared) predict. Moreover, linear search grows about 10 times, whereas binary search and hash lookup stay flat. Thus, merge sort is the right choice for the program.

## Edit distance for spelling mistakes (card 516)

Owner: Irwin. Week 8 (analysis of algorithms, dynamic programming).

People type film names wrongly, for example "intersteller" for Interstellar or "avangers" for Avengers. Edit distance counts the smallest number of single letter changes (add a letter, remove a letter or swap one letter for another) that turn one word into the other. For example, kitten to sitting is 3: k to s, e to i, and add a g.

It is dynamic programming: table[i][j] is the distance between the first i letters of the first word and the first j letters of the second word. Each cell is worked out once from three cells that are already filled in, so nothing is worked out twice.

```text
EDIT_DISTANCE(first, second)
    n = first.length, m = second.length
    table = NEW 2D ARRAY OF (n + 1) BY (m + 1) NUMBERS
    FOR i FROM 0 TO n
        table[i][0] = i                       // remove all i letters
    END FOR
    FOR j FROM 0 TO m
        table[0][j] = j                       // add all j letters
    END FOR
    FOR i FROM 1 TO n
        FOR j FROM 1 TO m
            IF first[i - 1] = second[j - 1]
                change_cost = 0
            ELSE
                change_cost = 1
            END IF
            table[i][j] = SMALLEST OF
                table[i - 1][j] + 1               // remove a letter
                table[i][j - 1] + 1               // add a letter
                table[i - 1][j - 1] + change_cost // keep or swap a letter
        END FOR
    END FOR
    RETURN table[n][m]
END

SEARCH_BY_TITLE(text)
    found = every film whose title contains text, any case   // the search we had before
    IF found IS NOT EMPTY OR text HAS FEWER THAN 4 LETTERS
        RETURN found                          // an exact or partial match always comes first
    END IF
    FOR EACH film
        distance = SMALLEST EDIT_DISTANCE between text and the whole title or any word of 3 or more letters in it
        IF distance <= 2
            PUT film INTO close_films, keeping them in order of distance (then title)   // insertion sort
        END IF
    END FOR
    RETURN close_films                        // closest first
END
```

Complexity: EDIT_DISTANCE fills (n + 1) times (m + 1) cells and each cell takes O(1), so its time is O(n times m) and its space is O(n times m) for the 2D array. For a search with f films, a typed text of n letters and titles of at most m letters, the closest-title search is O(f times n times m), plus the insertion sort of the close films, which is O(k squared) for k close films (k is small, because only distance 2 or less is kept). It only runs when the normal search found nothing, so a normal search is still O(f) as before.

The text must have 4 or more letters and title words must have 3 or more, because almost every short word is within 2 changes of another short word ("zzz" and "the" are 3 apart, but "xy" and "of" are only 2), so short text would match nearly everything.
