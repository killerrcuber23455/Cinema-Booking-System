# Pseudocode: quick sort (test-only baseline)

Owner: Irwin. Week 8. Card 492.

Quick sort is not in the program. It is only a helper inside SortPerformanceTests.cs, the same as the bubble sort, so that I can time it next to Kushal's merge sort. Moreover, it sorts films by title, any case, like the merge sort.

## Pseudocode

```text
QUICK_SORT(films)
    sorted = A COPY OF films
    SORT_PART(sorted, 0, sorted.length - 1)
    RETURN sorted
END

SORT_PART(films, low, high)
    // a part with 0 or 1 films is already sorted
    IF low >= high
        RETURN
    END IF

    pivot_position = PARTITION(films, low, high)
    SORT_PART(films, low, pivot_position - 1)
    SORT_PART(films, pivot_position + 1, high)
END

PARTITION(films, low, high)
    // the middle film is the pivot, it waits at the end while the others are checked
    middle = (low + high) / 2
    SWAP films[middle] AND films[high]
    pivot_title = films[high].title

    next_small = low
    FOR index FROM low TO high - 1
        IF films[index].title COMES BEFORE pivot_title, IGNORING CASE
            SWAP films[index] AND films[next_small]
            next_small = next_small + 1
        END IF
    END FOR

    // the pivot goes between the smaller and the bigger titles
    SWAP films[next_small] AND films[high]
    RETURN next_small
END
```

## Complexity

Each PARTITION looks at every film in its part once. On random titles the pivot splits the part into two halves of about the same size, thus there are about log n levels with n steps on each level. Hence the average time is O(n log n), the same as merge sort.

Nevertheless, if the pivot is always the smallest or biggest title, one side is empty and there are n levels, so the worst case is O(n squared). I take the middle film as the pivot and not the last one, because with the last one a list that is already sorted would hit this worst case.

For memory, quick sort only makes one copy of the array at the start and then swaps inside it, so the extra memory is O(n) for the copy and O(log n) for the recursive calls. In addition to that, merge sort makes new left, right and result arrays at every level, hence it asks for much more memory while it runs, even though both give back one array of n films at the end.
