# Merge sort with one helper array (card 467, owner: shankar)

The old merge sort made a new array for the left half, a new array for the right half and a new array for the result at every split. For n films that is about n log n references asked from .NET, and the garbage collector has to clear them. The new version makes two arrays in total: one copy of the films (the original must stay as it is) and one helper array, both made once.

```
MergeSort(films, sort_by)
    result = a copy of films            // the original is left alone
    if result has 2 or more films
        helper = a new array as long as result    // made once, used at every level
        SortRange(result, helper, 0, length of result, sort_by)
    return result

SortRange(items, helper, low, high, sort_by)        // sorts items from low up to (not including) high
    if high - low < 2
        return
    middle = (low + high) / 2
    SortRange(items, helper, low, middle, sort_by)
    SortRange(items, helper, middle, high, sort_by)
    MergeRanges(items, helper, low, middle, high, sort_by)

MergeRanges(items, helper, low, middle, high, sort_by)
    copy items from low up to high into helper (same positions)
    left = low, right = middle, put = low
    while left < middle and right < high
        if Compare(helper[left], helper[right]) <= 0        // equal: take the left one, so the sort is stable
            items[put] = helper[left]
            left = left + 1
        else
            items[put] = helper[right]
            right = right + 1
        put = put + 1
    while left < middle
        items[put] = helper[left]
        left = left + 1
        put = put + 1
    // when the left part is finished, the rest of the right part is already at the end of items, in place
```

Time: O(n log n) in every case, as before. Extra memory: one helper array, O(n), instead of new arrays at every split.
Stable: an equal pair always takes the left film first, so films with the same key keep their order. The sort keys are title, year and rating, compared by the same Compare as before.

Search (same card): SearchByTitle and SearchByGenre test `text.IndexOf(search_text, OrdinalIgnoreCase) >= 0` on the title or genre itself, so no lower case copy of any title is made. An empty search text finds every film, as before.


## Insertion sort for small pieces (card 480)

A piece of fewer than 16 films is sorted by insertion sort. Merge sort needs recursion, a helper array and many small merges, which cost more than they save on a piece this small. For 16 or more films the merge sort goes on as before.

```
SortRange(items, helper, low, high, sort_by)
    if high - low < 16
        InsertionSort(items, low, high, sort_by)
        return
    middle = (low + high) / 2
    SortRange(items, helper, low, middle, sort_by)
    SortRange(items, helper, middle, high, sort_by)
    MergeRanges(items, helper, low, middle, high, sort_by)

InsertionSort(items, low, high, sort_by)
    for i = low + 1 up to high - 1
        current = items[i]
        j = i - 1
        while j >= low and Compare(items[j], current) > 0     // strictly bigger, so equal films do not pass each other (stable)
            items[j + 1] = items[j]
            j = j - 1
        items[j + 1] = current
```

Time: a piece of at most 15 films costs at most about 15 x 15 steps, a constant, so the whole sort is still O(n log n). Extra memory: one helper array, and none at all when the whole array is under 16 films, because it is sorted in place on the copy.
