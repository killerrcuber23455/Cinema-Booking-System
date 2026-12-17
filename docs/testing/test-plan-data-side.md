# Test plan: data side

Irwin Chinathoo (Tester 2). Card 354. Akilesh merges this part into test-plan.md.

This part covers Kushal's code: our own hash tables and linked list, the seat grid, search, the file loader and the database. All the tables use the columns we agreed on 18 Nov. If a row could not run yet, the Actual result says why and it is marked Not run.

Additionally, the sizes come from the team rules: seats are rows A to H and 1 to 12 (96 seats), and the hash table grows when it is about 75% full.

## 1. Hash table (films by ID, card 356)

| Test ID | Test type | Mode | Area | What is tested | Preconditions | Test data | Post-conditions | Expected result | Actual result | Pass/Fail | Executed date | Tester | Bug ID |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| HASH-01 | Boundary/negative | Automatic | Hash table | Empty table | Empty HashTable<int, Film> (16 slots) | New table | - | Count is 0, list all is empty | Count 0, list all empty | Pass | 15 Nov 2026 | Irwin | - |
| HASH-02 | Boundary/negative | Automatic | Hash table | Find on an empty table | Empty HashTable<int, Film> (16 slots) | Find ID 1 | - | Not found, no crash | Returns null, no crash | Pass | 15 Nov 2026 | Irwin | - |
| HASH-03 | White-box | Automatic | Hash table | Add then find | Empty HashTable<int, Film> (16 slots) | Add film ID 1, find ID 1 | - | Same film comes back | Same film returned | Pass | 15 Nov 2026 | Irwin | - |
| HASH-04 | White-box | Automatic | Hash table | Count goes up | Empty HashTable<int, Film> (16 slots) | Add 3 films | - | Count is 3 | Count is 3 | Pass | 15 Nov 2026 | Irwin | - |
| HASH-05 | Boundary/negative | Automatic | Hash table | Find a missing ID | Empty HashTable<int, Film> (16 slots) | Table has IDs 1 to 3, find ID 99 | - | Not found, no crash | Returns null, no crash | Pass | 15 Nov 2026 | Irwin | - |
| HASH-06 | White-box | Automatic | Hash table | Two films in the same slot | Empty HashTable<int, Film> (16 slots) | Two IDs that land in the same slot (picked from Kushal's hash function) | - | Both can be found, count is 2 | Both found, count is 2 | Pass | 15 Nov 2026 | Irwin | - |
| HASH-07 | White-box | Automatic | Hash table | Remove the first item in a chain | Empty HashTable<int, Film> (16 slots) | Three films in one slot, remove the first | - | Other two still found, count goes down by 1 | Other two found, count is 2 | Pass | 15 Nov 2026 | Irwin | - |
| HASH-08 | White-box | Automatic | Hash table | Remove from the middle of a chain | Empty HashTable<int, Film> (16 slots) | Three films in one slot, remove the middle one | - | Other two still found | Other two found | Pass | 15 Nov 2026 | Irwin | - |
| HASH-09 | White-box | Automatic | Hash table | Remove the last item in a chain | Empty HashTable<int, Film> (16 slots) | Three films in one slot, remove the last | - | Other two still found | Other two found | Pass | 15 Nov 2026 | Irwin | - |
| HASH-10 | Boundary/negative | Automatic | Hash table | Remove a missing ID | Empty HashTable<int, Film> (16 slots) | Remove ID 99 | - | Refused or returns false, count unchanged, no crash | Returns false, count still 1 | Pass | 15 Nov 2026 | Irwin | - |
| HASH-11 | White-box | Automatic | Hash table | Remove then find | Empty HashTable<int, Film> (16 slots) | Add ID 1, remove ID 1, find ID 1 | - | Not found | Removed film not found (checked in the three remove tests) | Pass | 15 Nov 2026 | Irwin | - |
| HASH-12 | Boundary/negative | Automatic | Hash table | Add the same ID twice | Empty HashTable<int, Film> (16 slots) | Add ID 1 twice | - | Second is refused (Add returns false), first film kept | Second add refused, first film kept, count 1 | Pass | 15 Nov 2026 | Irwin | - |
| HASH-13 | White-box | Automatic | Hash table | List all | Empty HashTable<int, Film> (16 slots) | Add 5 films | - | List all returns exactly those 5, no repeats | 5 films, each ID once | Pass | 15 Nov 2026 | Irwin | - |
| HASH-14 | White-box | Automatic | Hash table | List all after remove | Empty HashTable<int, Film> (16 slots) | Add 5, remove 2 | - | List all returns the other 3 | 3 films left, 2 and 4 not in the list | Pass | 15 Nov 2026 | Irwin | - |
| HASH-15 | Boundary/negative | Automatic | Hash table | Negative ID | Empty HashTable<int, Film> (16 slots) | Add film ID -1 | - | No crash, film can be found. (Refusing a negative film ID is the Film class's job: IsValidId, tested by Akilesh) | Added and found, no crash. The old FilmHashTable crashed here; Kushal's new table moves a negative slot back into range | Pass | 15 Nov 2026 | Irwin | BUG-04 (closed) |

Hash table tests in code (card 356):

I ran these on 15 Nov 2026 against Kushal's HashTable<int, Film> with Shankar's Film class. The file is HashTableTests.cs and all 14 tests passed.

On 12 Nov the old FilmHashTable crashed on a negative ID (HASH-15). Nevertheless, Kushal replaced it with the generic table, and the test passes now.

| Row | Test method |
|---|---|
| HASH-01 | NewTable_IsEmpty_CountIsZero |
| HASH-02 | Find_EmptyTable_ReturnsNull |
| HASH-03 | Add_ThenFind_ReturnsSameFilm |
| HASH-04 | Add_ThreeFilms_CountIsThree |
| HASH-05 | Find_MissingId_ReturnsNull |
| HASH-06 | Add_TwoIdsInSameSlot_BothFound |
| HASH-07 | Remove_FirstInChain_OthersStillFound |
| HASH-08 | Remove_MiddleOfChain_OthersStillFound |
| HASH-09 | Remove_LastInChain_OthersStillFound |
| HASH-10 | Remove_MissingId_ReturnsFalse |
| HASH-12 | Add_SameIdTwice_SecondIsRefused |
| HASH-13 | ListAll_FiveFilms_ReturnsAllFive |
| HASH-14 | ListAll_AfterRemovingTwo_ReturnsOtherThree |
| HASH-15 | Add_NegativeId_DoesNotCrash |

## 2. Resize (card 409)

The file is ResizeSearchTests.cs. The table starts with 16 slots and doubles when it is more than 75% full. The slot count is private, hence the tests check the result of a resize instead: every film is still found and the count is right.

| Test ID | Test type | Mode | Area | What is tested | Preconditions | Test data | Post-conditions | Expected result | Actual result | Pass/Fail | Executed date | Tester | Bug ID |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| RES-01 | White-box | Automatic | Resize | One resize keeps every film (method Add_ThirteenFilms_AllFoundAfterOneResize) | Empty table, 16 slots | Films 1 to 13 | Table has grown to 32 slots | Count 13, all 13 found | Count 13, all found | Pass | 20 Nov 2026 | Irwin | - |
| RES-03 | White-box | Automatic | Resize | Large load (Add_ThousandFilms_AllFound) | Empty table, 16 slots | Films 1 to 1000 | Table has grown to 2048 slots | Count 1000, all 1000 found | Count 1000, all found | Pass | 20 Nov 2026 | Irwin | - |
| RES-04 | White-box | Automatic | Resize | No copies after resize (ListAll_ThousandFilms_EachIdOnce) | 1000 films added | List all | No change | 1000 films, each ID once | 1000 films, each once | Pass | 20 Nov 2026 | Irwin | - |
| RES-05 | White-box | Automatic | Resize | Remove after resize (Remove_HalfOfThousand_OtherHalfStillFound) | 1000 films added | Remove every even ID | 500 films left | Count 500, odd IDs found, even IDs not found | As expected | Pass | 20 Nov 2026 | Irwin | - |
| RES-06 | Boundary/negative | Automatic | Resize | The 75% line: 12 films is exactly 75%, the 13th triggers the resize (Add_TwelveThenThirteen_CountStaysRight) | Empty table, 16 slots | Films 1 to 12, then film 13 | Table has grown | Count 12, then 13, film 13 found | As expected | Pass | 20 Nov 2026 | Irwin | - |
| RES-07 | White-box | Automatic | Resize | Add after resize (Add_AfterResize_NewFilmFound) | 100 films added | Film 101 | 101 films | Added and found, count 101 | As expected | Pass | 20 Nov 2026 | Irwin | - |
| RES-08 | Boundary/negative | Automatic | Resize | Same ID after resize is refused (Add_SameIdAfterResize_IsRefused) | 100 films added | Film 50 again | No change | Refused, count stays 100 | As expected | Pass | 20 Nov 2026 | Irwin | - |
| RES-09 | White-box | Automatic | Resize | Remove everything after resize (Remove_AllThousand_TableIsEmpty) | 1000 films added | Remove IDs 1 to 1000 | Table empty | Count 0, list all empty | As expected | Pass | 20 Nov 2026 | Irwin | - |
| PERF-01 | Performance | Automatic | Resize | Add 1000 films and find each one (AddAndFind_ThousandFilms_UnderOneSecond) | Empty table, 16 slots | Films 1 to 1000 | 1000 films | Under 1 second (safety limit) | 1 ms | Pass | 20 Nov 2026 | Irwin | - |

RES-02 (nothing lost after one resize) is covered by RES-01.

## 3. Showings table and members by email (card 361)

The file is SeatGridTests.cs, the same file as the seat grid. The tests cover every branch of ShowingTable and MemberTable. Moreover, SHOWDS-02 is now "each showing has its own grid", because ShowingTable has no method for the showings of one film (the services do that).

| Test ID | Test type | Mode | Area | What is tested | Preconditions | Test data | Post-conditions | Expected result | Actual result | Pass/Fail | Executed date | Tester | Bug ID |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| SHOWDS-01 | White-box | Automatic | Showings | Create then find (CreateShowing_ThenFind_ReturnsShowing) | Empty ShowingTable | Showing 10, 8 x 12 | 1 showing | Found, empty grid | As expected | Pass | 20 Nov 2026 | Irwin | - |
| SHOWDS-02 | White-box | Automatic | Showings | Each showing has its own grid (BookSeat_InOneShowing_OtherShowingStillFree) | Showings 10 and 11 | Book C5 in 10 | C5 taken in 10 only | C5 taken in 10, free in 11 | As expected | Pass | 20 Nov 2026 | Irwin | - |
| SHOWDS-03 | Boundary/negative | Automatic | Showings | Missing showing (FindShowing_MissingId_ReturnsNull) | Empty ShowingTable | ID 99 | No change | Null showing and null grid | As expected | Pass | 20 Nov 2026 | Irwin | - |
| SHOWDS-04 | Boundary/negative | Automatic | Showings | Same ID twice (CreateShowing_SameIdTwice_SecondRefused) | Showing 10 exists | Showing 10 again | Still 1 showing | False, count 1 | As expected | Pass | 20 Nov 2026 | Irwin | - |
| MEMB-01 | White-box | Automatic | Members | Find by email (AddMember_ThenFindByEmail_ReturnsMember) | Empty MemberTable | priya@example.com | 1 member | Member 1 found | As expected | Pass | 20 Nov 2026 | Irwin | - |
| MEMB-02 | White-box | Automatic | Members | Capitals and spaces ignored (FindByEmail_OtherCaseAndSpaces_FindsMember) | priya@example.com added | "  PRIYA@Example.com " | No change | Found (the table trims and lowercases) | Found | Pass | 20 Nov 2026 | Irwin | - |
| MEMB-03 | Boundary/negative | Automatic | Members | Email not in the table (FindByEmail_Missing_ReturnsNull) | priya@example.com added | nobody@example.com | No change | Null | Null | Pass | 20 Nov 2026 | Irwin | - |
| MEMB-04 | Boundary/negative | Automatic | Members | Same email, other capitals (AddMember_SameEmailOtherCase_SecondRefused) | priya@example.com added | PRIYA@example.com | Still 1 member | False, count 1 | As expected | Pass | 20 Nov 2026 | Irwin | - |
| MEMB-05 | Boundary/negative | Automatic | Members | Empty email (FindByEmail_EmptyText_ReturnsNull) | priya@example.com added | "" | No change | Null, no crash | Null | Pass | 20 Nov 2026 | Irwin | - |
| MEMB-06 | Boundary/negative | Automatic | Members | Adding nothing (AddMember_Null_IsRefused) | Empty MemberTable | null | No change | False, count 0 | As expected | Pass | 20 Nov 2026 | Irwin | - |

## 4. Seat grid (one per showing, card 361)

The file is SeatGridTests.cs. The grid is a plain 8 by 12 bool array. Not only do the tests cover free and taken seats, but they also cover booking and freeing all or nothing, codes outside the grid and badly written codes.

| Test ID | Test type | Mode | Area | What is tested | Preconditions | Test data | Post-conditions | Expected result | Actual result | Pass/Fail | Executed date | Tester | Bug ID |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| SEAT-01 | White-box | Automatic | Seat grid | New grid is all free (NewGrid_AllSeatsFree) | Empty 8 x 12 SeatGrid | - | No change | No taken seats, A1 and H12 free | As expected | Pass | 20 Nov 2026 | Irwin | - |
| SEAT-02 | White-box | Automatic | Seat grid | Book one seat (BookSeats_OneSeat_SeatIsTaken) | Empty 8 x 12 SeatGrid | C5 | C5 taken | True, C5 taken, 1 taken seat | As expected | Pass | 20 Nov 2026 | Irwin | - |
| SEAT-03 | White-box | Automatic | Seat grid | Book two seats (BookSeats_TwoSeats_BothTaken) | Empty 8 x 12 SeatGrid | C5, C6 | Both taken | True, both taken | As expected | Pass | 20 Nov 2026 | Irwin | - |
| SEAT-04 | Boundary/negative | Automatic | Seat grid | Taken seat refused (BookSeats_TakenSeat_IsRefused) | C5 taken | C5 | No change | False, still 1 taken seat | As expected | Pass | 20 Nov 2026 | Irwin | - |
| SEAT-05 | Boundary/negative | Automatic | Seat grid | All or nothing (BookSeats_OneTakenInGroup_NoneBooked) | C6 taken | C5, C6 | No change | False, C5 still free | As expected | Pass | 20 Nov 2026 | Irwin | - |
| SEAT-06 | White-box | Automatic | Seat grid | Free a taken seat (FreeSeats_TakenSeat_IsFreeAgain) | C5 taken | Free C5 | C5 free | True, C5 free | As expected | Pass | 20 Nov 2026 | Irwin | - |
| SEAT-07 | Boundary/negative | Automatic | Seat grid | Free a seat that is already free (FreeSeats_AlreadyFree_NoChange) | Empty 8 x 12 SeatGrid | Free D1 | No change | True (no change), D1 free | As expected | Pass | 20 Nov 2026 | Irwin | - |
| SEAT-08 | Boundary/negative | Automatic | Seat grid | Corner seats (BookSeats_FourCorners_AllTaken) | Empty 8 x 12 SeatGrid | A1, A12, H1, H12 | 4 taken | True, 4 taken | As expected | Pass | 20 Nov 2026 | Irwin | - |
| SEAT-09 | Boundary/negative | Automatic | Seat grid | Row outside the grid (BookSeats_RowOutsideGrid_IsRefused) | Empty 8 x 12 SeatGrid | I1 | No change | False | False | Pass | 20 Nov 2026 | Irwin | - |
| SEAT-10 | Boundary/negative | Automatic | Seat grid | Seat number outside the grid (BookSeats_SeatNumberOutsideGrid_IsRefused, 2 inputs) | Empty 8 x 12 SeatGrid | A13, A0 | No change | False for both | False for both | Pass | 20 Nov 2026 | Irwin | - |
| SEAT-11 | Boundary/negative | Automatic | Seat grid | Bad seat codes (BookSeats_BadCode_IsRefused, 4 inputs) | Empty 8 x 12 SeatGrid | "", "5C", "ZZ", "C" | No change | False, no crash | False for all 4 | Pass | 20 Nov 2026 | Irwin | - |
| SEAT-12 | Boundary/negative | Automatic | Seat grid | Lower case code (BookSeats_LowerCaseCode_IsRefused) | Empty 8 x 12 SeatGrid | "c5" | No change | False (only capital row letters, answered from the code) | False | Pass | 20 Nov 2026 | Irwin | - |
| SEAT-13 | Boundary/negative | Automatic | Seat grid | Full grid (BookSeats_FullGrid_NextSeatRefused) | Empty 8 x 12 SeatGrid | All 96 seats, then D6 | 96 taken | 96 taken, D6 refused | As expected | Pass | 20 Nov 2026 | Irwin | - |
| SEAT-14 | White-box | Automatic | Seat grid | Taken list in order (ListTakenSeats_ThreeBooked_ReturnsThemInOrder) | Empty 8 x 12 SeatGrid | H12, B2, C5 | 3 taken | B2, C5, H12 in that order | As expected | Pass | 20 Nov 2026 | Irwin | - |
| SEAT-15 | Boundary/negative | Automatic | Seat grid | Same seat twice in one request (BookSeats_SameSeatTwiceInRequest_IsRefused) | Empty 8 x 12 SeatGrid | C5, C5 | No change | False, C5 still free | As expected | Pass | 20 Nov 2026 | Irwin | - |
| SEAT-16 | Boundary/negative | Automatic | Seat grid | Empty list (BookSeats_EmptyList_IsRefused) | Empty 8 x 12 SeatGrid | No seats | No change | False | False | Pass | 20 Nov 2026 | Irwin | - |
| SEAT-17 | Boundary/negative | Automatic | Seat grid | Free with one bad code (FreeSeats_OneBadCode_NoneFreed) | C5 taken | C5, Z99 | No change | False, C5 still taken | As expected | Pass | 20 Nov 2026 | Irwin | - |
| SEAT-18 | Boundary/negative | Automatic | Seat grid | Free an empty list (FreeSeats_EmptyList_IsRefused) | Empty 8 x 12 SeatGrid | No seats | No change | False | False | Pass | 20 Nov 2026 | Irwin | - |
| SEAT-19 | Boundary/negative | Automatic | Seat grid | Is a bad code free (IsSeatFree_BadCode_ReturnsFalse, 3 inputs) | Empty 8 x 12 SeatGrid | "", I1, A13 | No change | False, no crash | False for all 3 | Pass | 20 Nov 2026 | Irwin | - |
| DB-06b | Integration | Automatic | Database | Same seat booked twice, real database (card 361) | Local CinemaBookingTest database with showing 10 | C5 for showing 10, twice | 1 booking | Second save returns -1 (unique key uq_booked_seats_showing_seat) | Not run yet: waits for the CinemaBookingTest database. Covered in memory by SEAT-04 and in the fake by FAKE-08 | Not run | - | Irwin | - |

I ran these on 20 Nov 2026: 29 test methods (35 runs, because SEAT-10, SEAT-11 and SEAT-19 have several inputs), 9 white-box and 20 boundary. Thus, all 29 passed. DB-06b on the real database was not run yet. Screenshot: 361-seat-grid-tests-green.png.

## 5. Search (card 409)

Search is in Shankar's FilmService (card 305). It checks every film, because the hash table can only look up by ID. Hence, search is a linear search.

| Test ID | Test type | Mode | Area | What is tested | Preconditions | Test data | Post-conditions | Expected result | Actual result | Pass/Fail | Executed date | Tester | Bug ID |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| SRCH-01 | White-box | Automatic | Search | Full title (SearchByTitle_FullTitle_FindsOneFilm) | FilmService with 6 films: Inception, Dune: Part Two (Sci-Fi); The Dark Knight (Action); The Lion King (Animation); Ocean's Eleven (Crime); Paddington (Family) | "Inception" | No change | Inception only | Inception only | Pass | 20 Nov 2026 | Irwin | - |
| SRCH-02 | White-box | Automatic | Search | Part of a title (SearchByTitle_PartOfTitle_FindsFilm) | FilmService with 6 films: Inception, Dune: Part Two (Sci-Fi); The Dark Knight (Action); The Lion King (Animation); Ocean's Eleven (Crime); Paddington (Family) | "incep" | No change | Inception | Inception | Pass | 20 Nov 2026 | Irwin | - |
| SRCH-03 | White-box | Automatic | Search | Different case (SearchByTitle_DifferentCase_FindsFilm) | FilmService with 6 films: Inception, Dune: Part Two (Sci-Fi); The Dark Knight (Action); The Lion King (Animation); Ocean's Eleven (Crime); Paddington (Family) | "INCEPTION" | No change | Inception | Inception | Pass | 20 Nov 2026 | Irwin | - |
| SRCH-04 | White-box | Automatic | Search | Text inside the title (SearchByTitle_TextInsideTitle_FindsFilm) | FilmService with 6 films: Inception, Dune: Part Two (Sci-Fi); The Dark Knight (Action); The Lion King (Animation); Ocean's Eleven (Crime); Paddington (Family) | "part" | No change | Dune: Part Two only | Dune: Part Two only | Pass | 20 Nov 2026 | Irwin | - |
| SRCH-05 | White-box | Automatic | Search | Several matches (SearchByTitle_SeveralMatches_FindsAll) | FilmService with 6 films: Inception, Dune: Part Two (Sci-Fi); The Dark Knight (Action); The Lion King (Animation); Ocean's Eleven (Crime); Paddington (Family) | "the" | No change | The Dark Knight and The Lion King | Both, no repeats | Pass | 20 Nov 2026 | Irwin | - |
| SRCH-06 | Boundary/negative | Automatic | Search | No match (SearchByTitle_NoMatch_ReturnsEmpty) | FilmService with 6 films: Inception, Dune: Part Two (Sci-Fi); The Dark Knight (Action); The Lion King (Animation); Ocean's Eleven (Crime); Paddington (Family) | "zzzz" | No change | Empty result, no crash | Empty result | Pass | 20 Nov 2026 | Irwin | - |
| SRCH-07 | Boundary/negative | Automatic | Search | Empty search text (SearchByTitle_EmptyText_ReturnsAllFilms) | FilmService with 6 films: Inception, Dune: Part Two (Sci-Fi); The Dark Knight (Action); The Lion King (Animation); Ocean's Eleven (Crime); Paddington (Family) | "" | No change | All 6 films (every title contains empty text) | All 6 films | Pass | 20 Nov 2026 | Irwin | - |
| SRCH-08 | White-box | Automatic | Search | By genre (SearchByGenre_SciFi_FindsBothSciFiFilms) | FilmService with 6 films: Inception, Dune: Part Two (Sci-Fi); The Dark Knight (Action); The Lion King (Animation); Ocean's Eleven (Crime); Paddington (Family) | "Sci-Fi" | No change | Inception and Dune: Part Two | Both | Pass | 20 Nov 2026 | Irwin | - |
| SRCH-09 | Boundary/negative | Automatic | Search | Genre with no films (SearchByGenre_NoFilms_ReturnsEmpty) | FilmService with 6 films: Inception, Dune: Part Two (Sci-Fi); The Dark Knight (Action); The Lion King (Animation); Ocean's Eleven (Crime); Paddington (Family) | "Western" | No change | Empty result, no crash | Empty result | Pass | 20 Nov 2026 | Irwin | - |
| SRCH-10 | Security | Automatic | Search | Apostrophe in the search text (SearchByTitle_Apostrophe_FindsFilm) | FilmService with 6 films: Inception, Dune: Part Two (Sci-Fi); The Dark Knight (Action); The Lion King (Animation); Ocean's Eleven (Crime); Paddington (Family) | "Ocean's" | No change | Ocean's Eleven, no crash | Ocean's Eleven | Pass | 20 Nov 2026 | Irwin | - |
| SRCH-11 | White-box | Automatic | Search | Genre in lower case (SearchByGenre_LowerCase_FindsFilms) | FilmService with 6 films: Inception, Dune: Part Two (Sci-Fi); The Dark Knight (Action); The Lion King (Animation); Ocean's Eleven (Crime); Paddington (Family) | "sci-fi" | No change | 2 films | 2 films | Pass | 20 Nov 2026 | Irwin | - |
| SRCH-12 | White-box | Automatic | Search | Title search after resize (SearchByTitle_AfterResize_FindsFilm) | 1000 plain films plus Inception (ID 1001) | "incep" | No change | Inception only | Inception only | Pass | 20 Nov 2026 | Irwin | - |
| SRCH-13 | White-box | Automatic | Search | Genre search after resize (SearchByGenre_AfterResize_FindsAllThousand) | 1000 Drama films | "drama" | No change | All 1000 films | 1000 films | Pass | 20 Nov 2026 | Irwin | - |

Results for card 409, run on 20 Nov 2026:

| Test type | Tests | Passed | Failed | Not run |
|---|---|---|---|---|
| White-box | 15 | 15 | 0 | 0 |
| Boundary/negative | 5 | 5 | 0 | 0 |
| Security | 1 | 1 | 0 | 0 |
| Performance | 1 | 1 | 0 | 0 |
| Total | 22 | 22 | 0 | 0 |

All 22 are automatic and, moreover, all of them passed. Screenshot: 409-resize-search-tests-green.png.

## 6. File loader

The sample files are kept in the test folder. The format is the CSV from the team rules: id, title, genre, year, duration_minutes, age_rating, description, poster_file.

| Test ID | Test type | Mode | Area | What is tested | Preconditions | Test data | Post-conditions | Expected result | Actual result | Pass/Fail | Executed date | Tester | Bug ID |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| LOAD-01 | White-box | Automatic | File loader | Good file | FileLoader, a CSV file the test makes | 10 good lines | - | Loaded 10, skipped 0 | Not run yet: FileLoaderTests.cs is the next file to write | Not run | - | Irwin | - |
| LOAD-02 | White-box | Automatic | File loader | Some bad lines | FileLoader, a CSV file the test makes | `data/films_sample.csv`: 10 good lines, 2 bad (letters in the year, extra commas) | - | Loaded 10, skipped 2 | Not run yet: FileLoaderTests.cs is the next file to write | Not run | - | Irwin | - |
| LOAD-03 | Boundary/negative | Automatic | File loader | Letters in a number column | FileLoader, a CSV file the test makes | Year "20x0" | - | That line skipped, others loaded | Not run yet: FileLoaderTests.cs is the next file to write | Not run | - | Irwin | - |
| LOAD-04 | Boundary/negative | Automatic | File loader | Missing columns | FileLoader, a CSV file the test makes | A line with only 3 values | - | That line skipped | Not run yet: FileLoaderTests.cs is the next file to write | Not run | - | Irwin | - |
| LOAD-05 | Boundary/negative | Automatic | File loader | Blank line | FileLoader, a CSV file the test makes | An empty line in the middle | - | Skipped or ignored, no crash | Not run yet: FileLoaderTests.cs is the next file to write | Not run | - | Irwin | - |
| LOAD-06 | Boundary/negative | Automatic | File loader | Header only | FileLoader, a CSV file the test makes | File with the header and no films | - | Loaded 0, skipped 0, no crash | Not run yet: FileLoaderTests.cs is the next file to write | Not run | - | Irwin | - |
| LOAD-07 | Boundary/negative | Automatic | File loader | Empty file | FileLoader, a CSV file the test makes | 0 bytes | - | Loaded 0, skipped 0, no crash (the window should then say no films were loaded) | Not run yet: FileLoaderTests.cs is the next file to write | Not run | - | Irwin | - |
| LOAD-08 | Boundary/negative | Automatic | File loader | File does not exist | FileLoader, a CSV file the test makes | Name of a missing file | - | Loader throws FileNotFoundException; the window catches it and shows a clear message, no crash | Not run yet: FileLoaderTests.cs is the next file to write | Not run | - | Irwin | - |
| LOAD-09 | Boundary/negative | Automatic | File loader | Same ID twice in the file | FileLoader, a CSV file the test makes | Two lines with ID 5 | - | Second one skipped and counted (confirmed: Kushal's loader refuses a duplicate ID) | Not run yet: FileLoaderTests.cs is the next file to write | Not run | - | Irwin | - |
| LOAD-10 | Boundary/negative | Automatic | File loader | Comma inside the description | FileLoader, a CSV file the test makes | Description with a comma | - | Line skipped and counted (decided: descriptions cannot contain commas) | Not run yet: FileLoaderTests.cs is the next file to write | Not run | - | Irwin | - |
| LOAD-11 | Boundary/negative | Automatic | File loader | Very long title | FileLoader, a CSV file the test makes | 500-character title | - | Skipped or cut, no crash | Not run yet: FileLoaderTests.cs is the next file to write | Not run | - | Irwin | - |

## 7. Database

All database tests use a separate test database, never the real one.

| Test ID | Test type | Mode | Area | What is tested | Preconditions | Test data | Post-conditions | Expected result | Actual result | Pass/Fail | Executed date | Tester | Bug ID |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| DB-01 | Integration | Automatic | Database | Script builds from nothing | Local CinemaBookingTest database built from cinema.sql | Run `cinema.sql` on an empty database | - | All tables created, no errors | Not run yet: waits for the CinemaBookingTest database | Not run | - | Irwin | - |
| DB-02 | Integration | Automatic | Database | Save then read back a film | Local CinemaBookingTest database built from cinema.sql | Save Inception, load all | - | Same film, every field equal | Not run yet: waits for the CinemaBookingTest database | Not run | - | Irwin | - |
| DB-03 | Integration | Automatic | Database | Delete a film | Local CinemaBookingTest database built from cinema.sql | Delete Inception, load all | - | Inception is gone | Not run yet: waits for the CinemaBookingTest database | Not run | - | Irwin | - |
| DB-04 | Integration | Automatic | Database | Save and read back a showing | Local CinemaBookingTest database built from cinema.sql | Save a showing, load it | - | Same film, screen, time and price | Not run yet: waits for the CinemaBookingTest database | Not run | - | Irwin | - |
| DB-05 | Integration | Automatic | Database | Save and read back a member | Local CinemaBookingTest database built from cinema.sql | Save a member with tier and points | - | Same tier and points | Not run yet: waits for the CinemaBookingTest database | Not run | - | Irwin | - |
| DB-06 | Integration | Automatic | Database | Same seat booked twice | Local CinemaBookingTest database built from cinema.sql | Save C5 for showing 10, then save C5 for showing 10 again | - | Second save refused by the unique key `uq_booked_seats_showing_seat` (showing_id, seat_code), plain message, no crash | Not run yet: waits for the CinemaBookingTest database | Not run | - | Irwin | - |
| DB-07 | Integration | Automatic | Database | Same seat, different showing | Local CinemaBookingTest database built from cinema.sql | Save C5 for showing 10 and C5 for showing 11 | - | Both saved | Not run yet: waits for the CinemaBookingTest database | Not run | - | Irwin | - |
| DB-08 | Integration | Automatic | Database | Guest booking | Local CinemaBookingTest database built from cinema.sql | Booking with no member (member ID empty) | - | Saved, read back with member ID still empty | Not run yet: waits for the CinemaBookingTest database | Not run | - | Irwin | - |
| DB-09 | Integration | Automatic | Database | Booking total | Local CinemaBookingTest database built from cinema.sql | Booking with total 475.50 | - | Reads back as 475.50 exactly | Not run yet: waits for the CinemaBookingTest database | Not run | - | Irwin | - |
| DB-10 | Security | Automatic | Database | SQL injection text | Local CinemaBookingTest database built from cinema.sql | Title `x'); DROP TABLE films;--` | - | Stored and read back as plain text, films table still there | Not run yet: waits for the CinemaBookingTest database | Not run | - | Irwin | - |
| DB-11 | Security | Automatic | Database | Apostrophe in text | Local CinemaBookingTest database built from cinema.sql | Title "Ocean's Eleven" | - | Saved and read back correctly | Not run yet: waits for the CinemaBookingTest database | Not run | - | Irwin | - |
| DB-12 | Integration | Automatic | Database | Database down | Local CinemaBookingTest database built from cinema.sql | Stop SQL Server, then load | - | Clear message, no crash | Not run yet: waits for the CinemaBookingTest database | Not run | - | Irwin | - |
| DB-13 | Integration | Automatic | Database | Restart keeps data | Local CinemaBookingTest database built from cinema.sql | Save, close, reopen, load | - | Data is still there | Not run yet: waits for the CinemaBookingTest database | Not run | - | Irwin | - |

## 8. Users and audit log (card 337)

The file is DatabaseUserTests.cs. These are integration tests on my local CinemaBookingTestDb (set with CINEMA_TEST_DB, steps in test-database-setup.md). Kushal's UserRepositoryTests already check the normal cases, thus these rows add reading back every field, the audit row details, security text, bad data, the database being down and a timing. The old rows USER-03, 04 and 05 were removed because Kushal's tests cover them.

| Test ID | Test type | Mode | Area | What is tested | Preconditions | Test data | Post-conditions | Expected result | Actual result | Pass/Fail | Executed date | Tester | Bug ID |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| USER-01 | Integration | Automatic | Users | Save and read back every field (SaveUser_CustomerWithMember_ReadsBackAllFields) | CinemaBookingTestDb built from cinema.sql (card 318), users and audit_log emptied | "Ann@Mail.com", hash123, salt123, Customer, a new member row | 1 user, 1 audit row | Same id, email lowercased, same hash, salt, role and member id | As expected | Pass | 22 Nov 2026 | Irwin | - |
| AUD-01 | Integration | Automatic | Audit log | Saving a user writes an audit row (SaveUser_WritesAuditRowWithTime) | CinemaBookingTestDb built from cinema.sql (card 318), users and audit_log emptied | boss@x.com, Admin | 1 audit row | Row with the user id, "boss@x.com as Admin", time within the last minute | As expected | Pass | 22 Nov 2026 | Irwin | - |
| AUD-03 | Integration | Automatic | Audit log | Audit row keeps the user id (WriteAudit_WithUser_KeepsUserId) | CinemaBookingTestDb built from cinema.sql (card 318), users and audit_log emptied | Staff user, action film_added | 1 extra audit row | True, row has the user id | As expected | Pass | 22 Nov 2026 | Irwin | - |
| AUD-04 | Boundary/negative | Automatic | Audit log | Empty action refused (WriteAudit_EmptyAction_ReturnsFalse) | CinemaBookingTestDb built from cinema.sql (card 318), users and audit_log emptied | Action "   " | No audit rows | False, nothing written | As expected | Pass | 22 Nov 2026 | Irwin | - |
| SEC-03 | Security | Automatic | Users | SQL injection text in the email (SaveUser_SqlInjectionEmail_StoredAsText) | CinemaBookingTestDb built from cinema.sql (card 318), users and audit_log emptied | x'); DROP TABLE users;--@x.com | 1 user | Saved and found as plain text, users table still there | As expected | Pass | 22 Nov 2026 | Irwin | - |
| SEC-04 | Security | Automatic | Users | Apostrophe in the email (SaveUser_ApostropheEmail_ReadsBack) | CinemaBookingTestDb built from cinema.sql (card 318), users and audit_log emptied | o'brien@x.com | 1 user | Read back unchanged | As expected | Pass | 22 Nov 2026 | Irwin | - |
| BND-05 | Boundary/negative | Automatic | Users | Blank email (SaveUser_BlankEmail_ReturnsMinusOne, 2 inputs) | CinemaBookingTestDb built from cinema.sql (card 318), users and audit_log emptied | "" and "   " | No users | -1 | -1 for both | Pass | 22 Nov 2026 | Irwin | - |
| BND-06 | Boundary/negative | Automatic | Users | Find a blank email (FindByEmail_BlankEmail_ReturnsNull) | CinemaBookingTestDb built from cinema.sql (card 318), users and audit_log emptied | "  " | No change | Null | Null | Pass | 22 Nov 2026 | Irwin | - |
| BND-07 | Boundary/negative | Automatic | Users | Guest role has no account (SaveUser_GuestRole_ReturnsMinusOne) | CinemaBookingTestDb built from cinema.sql (card 318), users and audit_log emptied | guest@x.com, role Guest | No users | -1, no crash (the users table only allows Customer, Staff, Admin) | Retest 26 Nov 2026 after Kushal's fix (318): -1, no crash. First run 22 Nov 2026: throws SqlException, the test crashes (ck_users_role) | Pass | 26 Nov 2026 | Irwin | BUG-05 (closed) |
| BND-08 | Boundary/negative | Automatic | Users | Negative failed attempts (SetFailedAttempts_Negative_ReturnsFalse) | CinemaBookingTestDb built from cinema.sql (card 318), users and audit_log emptied | Failed attempts -1 | User unchanged | False, no crash | Retest 26 Nov 2026 after Kushal's fix (318): False, no crash. First run 22 Nov 2026: throws SqlException, the test crashes (ck_users_failed) | Pass | 26 Nov 2026 | Irwin | BUG-06 (closed) |
| BND-09 | Boundary/negative | Automatic | Users | Email longer than the column (SaveUser_EmailTooLong_ReturnsMinusOne) | CinemaBookingTestDb built from cinema.sql (card 318), users and audit_log emptied | 101-letter email | No users | -1, no crash | Retest 26 Nov 2026 after Kushal's fix (318): -1, no crash. First run 22 Nov 2026: throws SqlException, the test crashes (string would be truncated) | Pass | 26 Nov 2026 | Irwin | BUG-07 (closed) |
| BND-10 | Boundary/negative | Automatic | Users | Member id that does not exist (SaveUser_MissingMemberId_ReturnsMinusOne) | CinemaBookingTestDb built from cinema.sql (card 318), users and audit_log emptied | Customer with member id 999999 | No users | -1, no crash | Retest 26 Nov 2026 after Kushal's fix (318): -1, no crash. First run 22 Nov 2026: throws SqlException, the test crashes (fk_users_member) | Pass | 26 Nov 2026 | Irwin | BUG-08 (closed) |
| DB-12b | Integration | Automatic | Users | Database down (FindByEmail_DatabaseDown_ClearMessage) | No SQL Server at that name | Server name that does not exist, 2 second limit | - | "The database could not be reached..." message, no raw SQL error | As expected | Pass | 22 Nov 2026 | Irwin | - |
| PERF-04 | Performance | Automatic | Users | 50 saves and 50 finds (SaveAndFind_FiftyUsers_UnderTenSeconds) | CinemaBookingTestDb built from cinema.sql (card 318), users and audit_log emptied | user1 to user50 | 50 users | Under 10 seconds | About 170 ms (Test Explorer duration) | Pass | 22 Nov 2026 | Irwin | - |
| USER-02 | Security | Automatic | Users | No plain password stored | Local CinemaBookingTest database built from cinema.sql | Save a user with password "abc123" | - | The password column holds a hash, not "abc123" | Not run yet: the hash is made by Shankar's PasswordHasher (card 333), tested with the login service | Not run | - | Irwin | - |
| AUD-02 | Integration | Automatic | Audit log | Rows come back in order | Local CinemaBookingTest database built from cinema.sql | Write 3 rows | - | Read back oldest to newest (or newest first, TBC) | Not run: UserRepository has no method to read audit rows back in order | Not run | - | Irwin | - |

On 22 Nov 2026, 15 ran, 11 passed and 4 failed. The 4 failures were real bugs (BUG-05 to BUG-08): when a database rule refused the data, UserRepository let the SqlException out instead of returning -1 or false. The team rules say the Data layer should catch it. Thus, Kushal fixed it in card 318. Screenshot: 337-database-user-tests.png.

On 26 Nov 2026 I cherry-picked Kushal's 318 fix (116ebf6 and e637a18) and ran them again: all 15 passed, hence BUG-05 to BUG-08 are closed. Screenshot: 337-database-user-tests-retest.png.

## 9. Manual tests: full journeys (cards 363 and 364)

These are run on the program by hand. In addition to that, for each step I also try bad input, such as blank boxes, letters in number boxes and very long text. Every problem gets a Bug card with the steps, expected and actual result, and a screenshot.

J1. Guest books seats
1. Start the app. Click "Book without an account".
2. Pick a film, then a showing.
3. Click two free seats. Check that the price is right.
4. Try to click a taken seat. It should not be picked.
5. Leave name, email or phone empty and click Book. A clear message should appear.
6. Fill in the details and book. A booking reference should be shown.

J2. Guest finds and cancels a booking
1. Open "Find my booking". Type the reference and the email.
2. Try the right reference with the wrong email. It should be refused.
3. Cancel the booking and confirm Yes. The seats should be free again on the seat map.
4. Try to cancel the same booking again. It should be refused.

J3. Guest signs up
1. From the booking summary, click "Create account".
2. Sign up. The new member should be Standard with 0 points.
3. Try to sign up again with the same email. It should be refused.

J4. Customer books and cancels
1. Log in. Check the name, tier and points in the side menu.
2. Book seats. Check the discount for the tier and the points earned.
3. Use points on a booking. Check the money taken off (100 points = Rs 50).
4. Open "My tickets" and cancel. The points earned should be taken back and the points used returned.
5. Type a wrong password 3 times. The account should lock.

J5. Staff books for a walk-in
1. Log in as staff.
2. Book seats for a walk-in customer.
3. Register a new member, then edit them.
4. Cancel another person's booking.
5. Check that staff cannot see the Admin windows (films, showings, staff accounts).

J6. Admin adds a showing
1. Log in as admin.
2. Add a film with a poster. Remove the poster file, then reopen the film. A placeholder should show, with no crash.
3. Add a showing. Type letters in the price box. A clear message should appear.
4. Try two showings on the same screen at the same time. The second must be refused (decided 16 Nov; the database also has the unique key on screen_id, starts_at).
5. Load a film file with some bad lines. A message like "Loaded 8, skipped 2" should appear.

## 10. Fake database (card 432)

The files are Fakes/FakeDatabase.cs and FakeDatabaseTests.cs. The fake implements IDatabase and keeps everything in memory with our own HashTable and MemberTable, so service tests can run without SQL Server. It gives the same return values as the real Database class (for example -1 for a taken seat and false for a double cancel), but it has no business rules. Moreover, I wrote the tests first, so there is a red commit and then a green one.

| Test ID | Test type | Mode | Area | What is tested | Preconditions | Test data | Post-conditions | Expected result | Actual result | Pass/Fail | Executed date | Tester | Bug ID |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| FAKE-01 | White-box | Automatic | Films | Save and load a film (LoadFilms_AfterAddFilm_FilmIsLoaded) | Empty FakeDatabase | Inception, ID 1 | Film in the table | Loaded 1, Inception found | Loaded 1, found | Pass | 20 Nov 2026 | Irwin | - |
| FAKE-02 | White-box | Automatic | Members | New member gets an ID (SaveMember_NewEmail_ReturnsNewId) | Empty FakeDatabase | ann@mail.com | 1 member | ID above 0 | ID 1 | Pass | 20 Nov 2026 | Irwin | - |
| FAKE-03 | Boundary/negative | Automatic | Members | Same email, other case and spaces (SaveMember_SameEmailOtherCaseAndSpaces_ReturnsMinusOne) | ann@mail.com saved | " ANN@mail.com " | Still 1 member | -1 | -1 | Pass | 20 Nov 2026 | Irwin | - |
| FAKE-04 | White-box | Automatic | Members | Saved member is listed (GetAllMembers_AfterSave_HasMemberWithId) | ann@mail.com saved | GetAllMembers | No change | 1 member with the new ID | As expected | Pass | 20 Nov 2026 | Irwin | - |
| FAKE-05 | White-box | Automatic | Members | Points and tier saved (UpdateMemberPoints_ExistingMember_SavesPoints) | ann@mail.com saved | 120 points, Silver | Member has 120 points, Silver | True, values saved | As expected | Pass | 20 Nov 2026 | Irwin | - |
| FAKE-06 | Boundary/negative | Automatic | Members | Update a missing member (UpdateMemberPoints_MissingMember_ReturnsFalse) | Empty FakeDatabase | Member ID 99 | No change | False | False | Pass | 20 Nov 2026 | Irwin | - |
| FAKE-07 | White-box | Automatic | Bookings | Save on free seats (SaveBooking_FreeSeats_ReturnsIdAndReferenceExists) | Empty FakeDatabase | CB-AAAAAA, showing 1, C5 and C6 | Booking saved | ID above 0, reference exists | As expected | Pass | 20 Nov 2026 | Irwin | - |
| FAKE-08 | Boundary/negative | Automatic | Bookings | Taken seat refused, all or nothing (SaveBooking_TakenSeat_ReturnsMinusOne) | C5 booked for showing 1 | CB-BBBBBB, C4 and C5 | No change | -1, CB-BBBBBB not saved, C4 still free | As expected | Pass | 20 Nov 2026 | Irwin | - |
| FAKE-09 | White-box | Automatic | Bookings | Same seat, other showing (SaveBooking_SameSeatOtherShowing_IsSaved) | C5 booked for showing 1 | C5 for showing 2 | 2 bookings | ID above 0 | As expected | Pass | 20 Nov 2026 | Irwin | - |
| FAKE-10 | White-box | Automatic | Bookings | Taken seats after a save (GetTakenSeats_AfterSave_ReturnsSeats) | C5 and C6 booked for showing 1 | GetTakenSeats(1) | No change | C5 and C6 | As expected | Pass | 20 Nov 2026 | Irwin | - |
| FAKE-11 | White-box | Automatic | Bookings | Cancel frees the seats (CancelBooking_Confirmed_FreesSeats) | C5 booked | Cancel, then book C5 again | Booking Cancelled | True, no taken seats, C5 can be booked again | As expected | Pass | 20 Nov 2026 | Irwin | - |
| FAKE-12 | Boundary/negative | Automatic | Bookings | No double cancel (CancelBooking_Twice_SecondReturnsFalse) | Booking already cancelled | Cancel again | No change | False | False | Pass | 20 Nov 2026 | Irwin | - |
| FAKE-13 | Boundary/negative | Automatic | Bookings | Cancel a missing booking (CancelBooking_MissingId_ReturnsFalse) | Empty FakeDatabase | Booking ID 99 | No change | False | False | Pass | 20 Nov 2026 | Irwin | - |
| FAKE-14 | White-box | Automatic | Bookings | Find by reference (FindBooking_Saved_HasSeatsAndStatus) | CB-AAAAAA with C5 and C6 | "CB-AAAAAA" | No change | Booking with 2 seats, Confirmed | As expected | Pass | 20 Nov 2026 | Irwin | - |
| FAKE-15 | Boundary/negative | Automatic | Bookings | Missing reference (FindBooking_MissingReference_ReturnsNull) | Empty FakeDatabase | "CB-ZZZZZZ" | No change | Null | Null | Pass | 20 Nov 2026 | Irwin | - |
| FAKE-16 | White-box | Automatic | Bookings | Bookings per member (GetBookingsForMember_TwoMembers_OnlyTheirOwn) | Member 1 has 2 bookings, member 2 has 1 | Member 1 | No change | 2 bookings | 2 bookings | Pass | 20 Nov 2026 | Irwin | - |
| FAKE-17 | Boundary/negative | Automatic | Showings | Same showing ID twice (SaveShowing_SameIdTwice_SecondReturnsFalse) | Showing 1 saved | Showing 1 again | Still 1 showing | False | False | Pass | 20 Nov 2026 | Irwin | - |
| FAKE-18 | Boundary/negative | Automatic | Showings | Same screen, same time (SaveShowing_SameScreenSameTime_SecondReturnsFalse) | Showing 1 on screen 1 at 20:30 | Showing 2 on screen 1 at 20:30 | Still 1 showing | False | False | Pass | 20 Nov 2026 | Irwin | - |
| FAKE-19 | White-box | Automatic | Showings | Load marks booked seats (LoadShowings_WithBooking_SeatIsTakenInGrid) | Showing 1 with C5 booked | LoadShowings | Table has showing 1 | 1 added, C5 taken, C6 free | As expected | Pass | 20 Nov 2026 | Irwin | - |
| FAKE-20 | Integration | Automatic | Service | BookingService runs with the fake, no SQL Server (BookingService_WithFake_GuestBookingIsSaved) | Showing 1 loaded into the table | Guest Kevin books C5 and C6 | 2 seats taken in the fake | True, booking returned, 2 seats taken | As expected | Pass | 20 Nov 2026 | Irwin | - |

The same 20 tests on the real Database are not run yet. Additionally, by design, the fake does not sort GetTakenSeats or GetBookingsForMember like the real database does, and it does not check that the film and screen of a showing exist.

I ran these on 20 Nov 2026: 20 tests (11 white-box, 8 boundary and 1 integration), and all 20 passed. Screenshots: 432-fake-database-red.png and 432-fake-database-green.png.

## 11. Sort and search timings (cards 425 and 492)

The file is SortPerformanceTests.cs. It times Kushal's merge sort and binary search (card 424) against bubble sort (only in the test file), linear search and the hash table lookup. Each test checks that the answer is right and prints the average time. The full table is in timing-results.md. The red commit is 23d5ed6 and the green one is cbba8d4. Additionally, card 492 added TIME-15 to 20: a quick sort (only in the test file, like the bubble sort) and a memory test for the three sorts. Its screenshots are 492-quick-sort-red.png and 492-quick-sort-green.png.

| Test ID | Test type | Mode | Area | What is tested | Preconditions | Test data | Post-conditions | Expected result | Actual result | Pass/Fail | Executed date | Tester | Bug ID |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| TIME-01 | Performance | Automatic | Sort | Time merge sort (MergeSort_RandomFilms_SortedAndTimed (1000)) | n films with random 8-letter titles, seed 42; 1 warm-up run, then average of 5 runs | 1,000 films | Original films unchanged | Sorted by title, all 1,000 films kept; time printed | Sorted by title, all 1,000 films kept; 0.6101 ms | Pass | 26 Nov 2026 | Irwin | - |
| TIME-02 | Performance | Automatic | Sort | Time merge sort (MergeSort_RandomFilms_SortedAndTimed (10000)) | n films with random 8-letter titles, seed 42; 1 warm-up run, then average of 5 runs | 10,000 films | Original films unchanged | Sorted by title, all 10,000 films kept; time printed | Sorted by title, all 10,000 films kept; 9.6715 ms | Pass | 26 Nov 2026 | Irwin | - |
| TIME-03 | Performance | Automatic | Sort | Time merge sort (MergeSort_RandomFilms_SortedAndTimed (100000)) | n films with random 8-letter titles, seed 42; 1 warm-up run, then average of 5 runs | 100,000 films | Original films unchanged | Sorted by title, all 100,000 films kept; time printed | Sorted by title, all 100,000 films kept; 119.6030 ms | Pass | 26 Nov 2026 | Irwin | - |
| TIME-04 | Performance | Automatic | Sort | Time bubble sort (baseline) (BubbleSort_RandomFilms_SortedAndTimed (1000)) | n films with random 8-letter titles, seed 42; 1 warm-up run, then average of 5 runs | 1,000 films | Original films unchanged | Sorted by title, all 1,000 films kept; time printed | Sorted by title, all 1,000 films kept; 13.6700 ms | Pass | 26 Nov 2026 | Irwin | - |
| TIME-05 | Performance | Automatic | Sort | Time bubble sort (baseline) (BubbleSort_RandomFilms_SortedAndTimed (10000)) | n films with random 8-letter titles, seed 42; 1 warm-up run, then average of 5 runs | 10,000 films | Original films unchanged | Sorted by title, all 10,000 films kept; time printed | Sorted by title, all 10,000 films kept; 1701.3211 ms | Pass | 26 Nov 2026 | Irwin | - |
| TIME-06 | Performance | Automatic | Search | Time linear search (LinearSearch_RandomFilms_FoundAndTimed (1000)) | n films with random 8-letter titles, seed 42; 1 warm-up run, then average of 5 runs | 1,000 films, 100 titles spread across them | Original films unchanged | All 100 titles found; time printed | All 100 titles found; 10.6273 ms for 100 searches | Pass | 26 Nov 2026 | Irwin | - |
| TIME-07 | Performance | Automatic | Search | Time linear search (LinearSearch_RandomFilms_FoundAndTimed (10000)) | n films with random 8-letter titles, seed 42; 1 warm-up run, then average of 5 runs | 10,000 films, 100 titles | Original films unchanged | All 100 titles found; time printed | All 100 titles found; 77.6784 ms for 100 searches | Pass | 26 Nov 2026 | Irwin | - |
| TIME-08 | Performance | Automatic | Search | Time linear search (LinearSearch_RandomFilms_FoundAndTimed (100000)) | n films with random 8-letter titles, seed 42; 1 warm-up run, then average of 5 runs | 100,000 films, 100 titles | Original films unchanged | All 100 titles found; time printed | All 100 titles found; 876.5503 ms for 100 searches | Pass | 26 Nov 2026 | Irwin | - |
| TIME-09 | Performance | Automatic | Search | Time binary search (BinarySearch_SortedFilms_FoundAndTimed (1000)) | n films with random 8-letter titles, seed 42; 1 warm-up run, then average of 5 runs | 1,000 films sorted by merge sort, 100 titles | Original films unchanged | All 100 titles found at the right place; time printed | All 100 titles found at the right place; 0.0342 ms for 100 searches | Pass | 26 Nov 2026 | Irwin | - |
| TIME-10 | Performance | Automatic | Search | Time binary search (BinarySearch_SortedFilms_FoundAndTimed (10000)) | n films with random 8-letter titles, seed 42; 1 warm-up run, then average of 5 runs | 10,000 sorted films, 100 titles | Original films unchanged | All 100 titles found at the right place; time printed | All 100 titles found at the right place; 0.0261 ms for 100 searches | Pass | 26 Nov 2026 | Irwin | - |
| TIME-11 | Performance | Automatic | Search | Time binary search (BinarySearch_SortedFilms_FoundAndTimed (100000)) | n films with random 8-letter titles, seed 42; 1 warm-up run, then average of 5 runs | 100,000 sorted films, 100 titles | Original films unchanged | All 100 titles found at the right place; time printed | All 100 titles found at the right place; 0.0387 ms for 100 searches | Pass | 26 Nov 2026 | Irwin | - |
| TIME-12 | Performance | Automatic | Hash table | Time hash lookup (HashLookup_RandomFilms_FoundAndTimed (1000)) | n films with random 8-letter titles, seed 42; 1 warm-up run, then average of 5 runs | 1,000 films in HashTable<int, Film>, 100 ids | Original films unchanged | All 100 ids found; time printed | All 100 ids found; 0.0188 ms for 100 lookups | Pass | 26 Nov 2026 | Irwin | - |
| TIME-13 | Performance | Automatic | Hash table | Time hash lookup (HashLookup_RandomFilms_FoundAndTimed (10000)) | n films with random 8-letter titles, seed 42; 1 warm-up run, then average of 5 runs | 10,000 films, 100 ids | Original films unchanged | All 100 ids found; time printed | All 100 ids found; 0.0203 ms for 100 lookups | Pass | 26 Nov 2026 | Irwin | - |
| TIME-14 | Performance | Automatic | Hash table | Time hash lookup (HashLookup_RandomFilms_FoundAndTimed (100000)) | n films with random 8-letter titles, seed 42; 1 warm-up run, then average of 5 runs | 100,000 films, 100 ids | Original films unchanged | All 100 ids found; time printed | All 100 ids found; 0.0074 ms for 100 lookups | Pass | 26 Nov 2026 | Irwin | - |
| TIME-15 | Performance | Automatic | Sort | Time quick sort (test-only helper) (QuickSort_RandomFilms_SortedAndTimed (1000)) | n films with random 8-letter titles, seed 42; 1 warm-up run, then average of 5 runs | 1,000 films | Original films unchanged | Sorted by title, all 1,000 films kept; time printed | Sorted by title, all 1,000 films kept; 0.1269 ms | Pass | 7 Dec 2026 | Irwin | - |
| TIME-16 | Performance | Automatic | Sort | Time quick sort (test-only helper) (QuickSort_RandomFilms_SortedAndTimed (10000)) | n films with random 8-letter titles, seed 42; 1 warm-up run, then average of 5 runs | 10,000 films | Original films unchanged | Sorted by title, all 10,000 films kept; time printed | Sorted by title, all 10,000 films kept; 2.6336 ms | Pass | 7 Dec 2026 | Irwin | - |
| TIME-17 | Performance | Automatic | Sort | Time quick sort (test-only helper) (QuickSort_RandomFilms_SortedAndTimed (100000)) | n films with random 8-letter titles, seed 42; 1 warm-up run, then average of 5 runs | 100,000 films | Original films unchanged | Sorted by title, all 100,000 films kept; time printed | Sorted by title, all 100,000 films kept; 41.6044 ms | Pass | 7 Dec 2026 | Irwin | - |
| TIME-18 | Performance | Automatic | Sort | Memory of the films and of merge, quick and bubble sort (Memory_ThreeSorts_Measured (1000)) | n films with random 8-letter titles, seed 42; GC.GetTotalMemory(true) before and after, GC.GetAllocatedBytesForCurrentThread during; 1 warm-up run first | 1,000 films | Original films unchanged | All three sorts sort the titles; memory printed | All sorted; films 117,336 bytes; each sort kept 8,024 bytes; merge sort made 263,544 bytes, quick and bubble sort 8,024 bytes | Pass | 7 Dec 2026 | Irwin | - |
| TIME-19 | Performance | Automatic | Sort | Memory of the films and of merge, quick and bubble sort (Memory_ThreeSorts_Measured (10000)) | n films with random 8-letter titles, seed 42; GC.GetTotalMemory(true) before and after, GC.GetAllocatedBytesForCurrentThread during; 1 warm-up run first | 10,000 films | Original films unchanged | All three sorts sort the titles; memory printed | All sorted; films 1,208,248 bytes; each sort kept 80,024 bytes; merge sort made 3,177,784 bytes, quick and bubble sort 80,024 bytes | Pass | 7 Dec 2026 | Irwin | - |
| TIME-20 | Performance | Automatic | Sort | Memory of the films and of merge and quick sort, no bubble sort (Memory_ThreeSorts_Measured (100000)) | n films with random 8-letter titles, seed 42; GC.GetTotalMemory(true) before and after, GC.GetAllocatedBytesForCurrentThread during; 1 warm-up run first | 100,000 films | Original films unchanged | Merge and quick sort sort the titles; memory printed | Both sorted; films 12,000,024 bytes; merge sort kept 791,800 and made 37,102,776 bytes; quick sort kept 800,048 and made 800,024 bytes | Pass | 7 Dec 2026 | Irwin | - |

When n grows 10 times, merge sort gets about 12 to 16 times slower (O(n log n) predicts about 13) and bubble sort 124 times slower (O(n squared) predicts 100). Moreover, linear search grows about 10 times, whereas binary search and hash lookup stay flat.

I ran these on 26 Nov 2026: 14 performance tests, all passed. Nevertheless, I left out bubble sort at 100,000 films on purpose, because one sort takes about 3 minutes.

## 12. Extra test types (card 418) and summary

The file is PerformanceSecurityTests.cs. These run without SQL Server, hence they are quick, because the booking tests use the fake database from card 432. The times show in Test Explorer under Standard Output.

| Test ID | Test type | Mode | Area | What is tested | Preconditions | Test data | Post-conditions | Expected result | Actual result | Pass/Fail | Executed date | Tester | Bug ID |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| PERF-02 | Performance | Automatic | Search | Search by title through 1000 films (SearchByTitle_ThousandFilms_UnderOneSecond) | FilmService with 1000 films | "film 99" | No change | 11 films, under 1 second | 11 films, 2 ms (Stopwatch) | Pass | 20 Nov 2026 | Irwin | - |
| PERF-03 | Performance | Automatic | Booking | One guest booking of 2 seats (BookSeats_OneBooking_UnderOneSecond) | BookingService with FakeDatabase, showing 1 (8 x 12) | Guest Kevin, C5 and C6 | 2 seats taken | Booked, under 1 second | Booked, 0 ms (under 1 ms, Stopwatch) | Pass | 20 Nov 2026 | Irwin | - |
| SEC-01 | Security | Automatic | Search | SQL injection text in the search box (SearchByTitle_SqlInjectionText_NothingFoundNothingChanged) | FilmService with 1000 films | x'); DROP TABLE films;-- | Still 1000 films | No match, all 1000 films still there | As expected | Pass | 20 Nov 2026 | Irwin | - |
| SEC-02 | Security | Automatic | Booking | SQL injection text as the guest name (BookSeats_SqlInjectionGuestName_NoCrash) | BookingService with FakeDatabase, showing 1 (8 x 12) | Name x'); DROP TABLE films;-- | - | Refused with a message, or saved as plain text; never a crash | No crash | Pass | 20 Nov 2026 | Irwin | - |
| BND-01 | Boundary/negative | Automatic | Search | Very long search text (SearchByTitle_VeryLongText_ReturnsEmpty) | FilmService with 10 films | 10,000 letters "a" | No change | Empty result, no crash | Empty | Pass | 20 Nov 2026 | Irwin | - |
| BND-02 | Boundary/negative | Automatic | Search | Null search text (SearchByTitle_NullText_ReturnsAllFilms) | FilmService with 10 films | null | No change | Treated as empty: all 10 films | 10 films | Pass | 20 Nov 2026 | Irwin | - |
| BND-03 | Boundary/negative | Automatic | Booking | Showing that does not exist (BookSeats_MissingShowing_IsRefused) | BookingService with FakeDatabase, showing 1 (8 x 12) | Showing 99, C5 | No change | False, "this showing does not exist" | As expected | Pass | 20 Nov 2026 | Irwin | - |
| BND-04 | Boundary/negative | Automatic | Booking | Taken seat through the service (BookSeats_TakenSeat_IsRefused) | BookingService with FakeDatabase, showing 1 (8 x 12), C5 already booked | Second guest, C5 | Still 1 seat taken | False, "seat C5 is already taken", 1 seat taken | As expected | Pass | 20 Nov 2026 | Irwin | - |

## 13. Coverage gaps (card 490)

The coverage run for card 490 showed that ChainList.Remove and the sort step in ScreenService.ListScreens never ran. Divyesh asked for a test for each. The code already worked, so for the red run I broke one line in each program file on my PC on purpose and did not commit it (5 of 7 failed), then put it back (7 of 7 passed). Screenshots: 490-coverage-gaps-red.png and 490-coverage-gaps-green.png. The details are in coverage.md.

| Test ID | Test type | Mode | Area | What is tested | Preconditions | Test data | Post-conditions | Expected result | Actual result | Pass/Fail | Executed date | Tester | Bug ID |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| COV-01 | White-box | Automatic | ChainList | Remove the first item (ChainListRemoveTests.Remove_FirstItem_IsGoneAndCountDrops) | Chain 3, 2, 1 | Remove 3 | Chain is 2, 1 | True; Count 2; chain 2, 1 | True; Count 2; chain 2, 1 | Pass | 7 Dec 2026 | Irwin | - |
| COV-02 | White-box | Automatic | ChainList | Remove an item in the middle (Remove_ItemInTheMiddle_TheNodesAroundAreJoined) | Chain 3, 2, 1 | Remove 2 | Chain is 3, 1 | True; Count 2; chain 3, 1 | True; Count 2; chain 3, 1 | Pass | 7 Dec 2026 | Irwin | - |
| COV-03 | White-box | Automatic | ChainList | Remove the last item (Remove_LastItem_IsGone) | Chain 3, 2, 1 | Remove 1 | Chain is 3, 2 | True; chain 3, 2 | True; chain 3, 2 | Pass | 7 Dec 2026 | Irwin | - |
| COV-04 | White-box | Automatic | ChainList | Remove with no match (Remove_NoMatch_ReturnsFalseAndKeepsEverything) | Chain 3, 2, 1 | Remove 9 | Chain unchanged | False; Count 3; chain 3, 2, 1 | False; Count 3; chain 3, 2, 1 | Pass | 7 Dec 2026 | Irwin | - |
| COV-05 | White-box | Automatic | ChainList | Remove from an empty chain (Remove_EmptyChain_ReturnsFalse) | Empty chain | Remove 1 | Chain still empty | False; Count 0 | False; Count 0 | Pass | 7 Dec 2026 | Irwin | - |
| COV-06 | White-box | Automatic | ChainList | Two matching items, only the first goes (Remove_TwoMatches_OnlyTheFirstIsRemoved) | Chain 5, 7, 5 | Remove 5 | Chain is 7, 5 | True; chain 7, 5 | True; chain 7, 5 | Pass | 7 Dec 2026 | Irwin | - |
| COV-07 | White-box | Automatic | Screens | Screens out of order are listed lowest id first (ScreenServiceOrderTests.ListScreens_ScreensOutOfOrder_AreGivenBackLowestIdFirst) | Fake database with screens 1 and 2, then 17 and 33 saved | Admin lists the screens; the hash table gives 1, 17, 33, 2 | Nothing is changed | Screens 1, 2, 17, 33 | Screens 1, 2, 17, 33 | Pass | 7 Dec 2026 | Irwin | - |

## Regression: the whole suite after every merge and fix

| Date | What changed | Command | Result |
|---|---|---|---|
| 15 Nov 2026 | Merged Kushal's generic HashTable, moved the hash table tests to it | Test Explorer, Run All | 15 tests, 15 passed |
| 17 Nov 2026 | Merged `dev` (all branches) | `dotnet test CinemaBooking.slnx` | 161 tests, 161 passed |
| 20 Nov 2026 | Merged Kushal's IDatabase (card 413), added resize and search tests (409) | Test Explorer, Run All | 187 tests, 187 passed |
| 20 Nov 2026 | Added FakeDatabase (432), red step | Test Explorer, Run All | 207 tests, 187 passed, 20 failed on purpose (red) |
| 20 Nov 2026 | FakeDatabase green step | Test Explorer, Run All | 207 tests, 207 passed |
| 20 Nov 2026 | Added seat grid, showing and member tests (361) | Test Explorer, Run All | 242 tests, 242 passed |
| 20 Nov 2026 | Added performance, security and boundary tests (418) | Test Explorer, Run All | 250 tests, 250 passed |
| 22 Nov 2026 | Added SaveFilm to the fake (316); merged Kushal (318, test database); added users and audit tests (337) | Test Explorer, Run All | 296 tests, 292 passed, 4 failed (BUG-05 to BUG-08) |
| 23 Nov 2026 | Added sort and search timing tests (425), red step | Test Explorer, Run All | SortPerformanceTests fail on purpose (sort helper still stubs) |
| 26 Nov 2026 | Cherry-picked Kushal's merge sort and binary search (424, `59dd5ee`), 425 green | Test Explorer, Run All | 310 tests, 306 passed, 4 failed (the same BUG-05 to BUG-08 rows; Kushal's fix in 318 is not on this branch yet) |
| 26 Nov 2026 | Cherry-picked Kushal's 318 fix (`116ebf6`, `e637a18`), retest of BUG-05 to BUG-08 | Test Explorer, Run All on `feature/irwin` at `a1d752a`, CINEMA_TEST_DB set to CinemaBookingTestDb | 310 tests, 310 passed, 0 failed, 0 skipped |
| 1 Dec 2026 | Merged dev (`d048292`) into this branch: all of Kushal's, Shankar's and Divyesh's Sprint 3 work plus my test files | Test Explorer, Run All on `feature/irwin` at merge `6a992bd`, CINEMA_TEST_DB set to CinemaBookingTestDb | 1248 tests, 1248 passed, 0 failed, 0 skipped |
| 1 Dec 2026 | Start of Sprint 4: branch brought level with dev | Test Explorer, Run All on `feature/irwin` at `84bb593` (same as dev), CINEMA_TEST_DB set to CinemaBookingTestDb | 1256 tests, 1256 passed, 0 failed, 0 skipped |

## Runs on other branches

I ran these on a teammate's branch, because the tests for those cards are not on feature/irwin yet. Thus the counts are different from the 310 above, since it is different code. Every run had CINEMA_TEST_DB set to the test database and 0 skipped, so all the database tests really ran.

| Date | Branch and commit | Cards checked | Full run | Card tests |
|---|---|---|---|---|
| 26 Nov 2026 | `feature/kushal` at `cc43f8c` (includes 405 green `a5463ba`) | 446, 444, 443, 405 | 890 run, 890 passed, 0 failed, 0 skipped | 446 UpdatePassword 16 of 16 (8 fake, 8 database); 444 DatabaseFilmTests 10 of 10; 443 FilmServiceSortTests 11 of 11; 405 DeleteShowing 15 of 15 (8 fake, 7 database, the first run of the database ones) |
| 27 Nov 2026 | `feature/shankar` at `1974f67` (includes 447 green `dd19bba`, and Kushal's 318 and 446) | 447 | 894 run, 894 passed, 0 failed, 0 skipped | ChangePasswordTests 35 of 35. The hand test of the change password screen is Not run (no screen yet, Sprint 4), see HT-46 in `hand-tests.md` |

I sent the screenshots of these runs to Divyesh and the card owners in the group chat, but I did not save them here because the tests are not on this branch.

HASH-15 (BUG-04) failed on 12 Nov on the old FilmHashTable, and it has passed on the new HashTable<int, Film> in every run since 15 Nov.

## Performance

| Test ID | What | Measured |
|---|---|---|
| PERF-01 | Add 1000 films (many resizes) and find each one | 1 ms |
| PERF-02 | Search by title through 1000 films | 2 ms |
| PERF-03 | One booking through BookingService (fake database) | 0 ms (under 1 ms) |
| PERF-04 | 50 user saves and 50 finds on SQL Server | About 170 ms |
| Not run yet | A booking on SQL Server | Waits for the database version of the fake tests |
| TIME-01 to 03 | Merge sort at 1,000, 10,000 and 100,000 films | 0.61 ms, 9.67 ms, 119.60 ms |
| TIME-04 and 05 | Bubble sort (baseline) at 1,000 and 10,000 films | 13.67 ms, 1701.32 ms |
| TIME-06 to 08 | 100 linear searches at 1,000, 10,000 and 100,000 films | 10.63 ms, 77.68 ms, 876.55 ms |
| TIME-09 to 11 | 100 binary searches at 1,000, 10,000 and 100,000 films | 0.034 ms, 0.026 ms, 0.039 ms |
| TIME-12 to 14 | 100 hash lookups at 1,000, 10,000 and 100,000 films | 0.019 ms, 0.020 ms, 0.007 ms |
| TIME-15 to 17 | Quick sort (baseline) at 1,000, 10,000 and 100,000 films, 7 Dec run | 0.13 ms, 2.63 ms, 41.60 ms |
| TIME-18 to 20 | Memory made by merge sort against quick sort at 1,000, 10,000 and 100,000 films | 263,544 / 8,024 bytes, 3,177,784 / 80,024 bytes, 37,102,776 / 800,024 bytes |

## Security

| What the card asks | Where it is tested | Result |
|---|---|---|
| SQL injection text | SEC-01 (search box), SEC-02 (guest name), SEC-03 (email on SQL Server); DB-10 (film title on SQL Server) | SEC-01, SEC-02 and SEC-03 pass; DB-10 not run yet |
| SQL injection in every text box | Hand tests, card 363 | Not run, waits for the windows |
| Role checks | Akilesh's ServiceTests (for example `AddFilm_NotAnAdmin_IsRefused`, also for remove) | Pass (Akilesh's tests, card 359) |
| Lock-out after 3 wrong passwords | Columns saved: Kushal's SetFailedAttempts tests (pass). Lock-out rule: Akilesh's card 336 | Columns pass; the rule waits for Shankar's card 400 |
| No plain text passwords | USER-02 | Not run, waits for Shankar's PasswordHasher (card 333) |
| Apostrophes in text | SRCH-10 (pass); DB-11 on SQL Server (not run) | |

## Boundary and negative

In the code, these are every row marked Boundary/negative above, for example empty tables, missing IDs, the same ID twice, a negative ID, seats outside the grid, a full grid and very long text. In addition to that, the database rows in section 7 wait for the test database, and the windows are covered by the hand tests in section 9.

## Totals for this file (26 Nov 2026, with TIME-15 to 20 and COV-01 to 07 added on 7 Dec)

| Test type | Tests | Passed | Failed | Not run |
|---|---|---|---|---|
| White-box | 53 | 51 | 0 | 2 |
| Boundary/negative | 59 | 50 | 0 | 9 |
| Integration | 18 | 5 | 0 | 13 |
| Security | 8 | 5 | 0 | 3 |
| Performance | 24 | 24 | 0 | 0 |
| Total | 162 | 135 | 0 | 27 |

All 162 rows are automatic MSTest tests, and the journeys J1 to J6 in section 9 are done by hand in Sprint 4. Moreover, all 135 tests that were run passed. There are no open bugs: BUG-04 and BUG-05 to BUG-08 are all closed.
