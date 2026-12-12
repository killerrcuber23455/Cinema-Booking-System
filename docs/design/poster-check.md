# Pseudocode: parallel poster checks in the film import (card 500)

Owner: Irwin. Week 9 (threads and Parallel.ForEach). Card 500.

When an admin imports many films with their posters, every poster file must be checked before anything is saved: the file exists, it is a real JPG or PNG, and it is not over the 5 MB limit. Moreover, the checks do not depend on each other, so they can run at the same time on different processor cores with Parallel.ForEach.

PosterCheck sits next to Divyesh's PosterImport and uses PosterImport.Check for the rules it already has (name, type by extension, file exists, name length, size). In addition to that, it reads the first bytes of the file, because a real JPG always starts with FF D8 FF and a real PNG with 89 50 4E 47 0D 0A 1A 0A. A text file renamed to film.jpg passes the name check but fails this one.

## Pseudocode

```text
CHECK_ONE(path)
    IF PosterImport.Check(path) FAILS
        RETURN its message                 // blank, missing, wrong type, name too long or too big
    END IF
    first_bytes = THE FIRST 8 BYTES OF THE FILE
    IF first_bytes START WITH FF D8 FF OR WITH 89 50 4E 47 0D 0A 1A 0A
        RETURN ""                          // a good poster
    END IF
    RETURN "not a real JPG or PNG picture"
END

CHECK_ALL_ONE_BY_ONE(paths)
    results = NEW ARRAY OF paths.length TEXTS
    FOR index FROM 0 TO paths.length - 1
        results[index] = CHECK_ONE(paths[index])
    END FOR
    RETURN results
END

CHECK_ALL_PARALLEL(paths)
    results = NEW ARRAY OF paths.length TEXTS
    PARALLEL FOR EACH path WITH ITS index      // .NET shares the paths out between the cores
        results[index] = CHECK_ONE(path)
    END PARALLEL
    RETURN results
END

REPORT(paths, results)
    text = ""
    FOR index FROM 0 TO paths.length - 1
        IF results[index] IS NOT ""
            ADD "file name: message" AS A NEW LINE TO text
        END IF
    END FOR
    RETURN text                             // every problem together, in the order of the files
END
```

Why this is thread-safe without a lock: each thread only writes into its own place in the results array (its own index), and no two threads ever have the same index. Thus there is nothing to fight over, and the answers come out in the order of the files, not in the order the threads finish. No List or other .NET collection is used, only an array.

## Complexity

Checking one file is O(1): it reads the file's details and its first 8 bytes, never the whole picture. Checking n files one by one is O(n). With Parallel.ForEach the work is still O(n) in total, but split over p cores the waiting time can drop towards n / p, plus the cost of starting the threads and sharing out the work. REPORT is O(n).

Whether parallel pays off is measured in docs/testing/timing-results.md, on 18 posters (the size of our film file) and on 500.
