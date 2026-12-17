# Code coverage (card 490)

Irwin Chinathoo (Tester 2). Card 490.

I used Microsoft's own coverage tool, dotnet-coverage. It is installed on my PC as a .NET tool and is not a package in the solution, so it does not break the no third-party rule. I ran it on 7 Dec 2026 on feature/irwin at e625d10, with CINEMA_TEST_DB set to my test database, so the database tests ran too.

```
dotnet tool install --global dotnet-coverage
dotnet-coverage collect "dotnet test CinemaBooking.slnx" -f cobertura -o coverage.cobertura.xml
```

The run gave 1394 tests, 1390 passed, 0 failed and 4 skipped (the AVL benchmarks, which need CINEMA_BENCHMARK). The coverage file (coverage.cobertura.xml) is not committed, because git ignores coverage*.xml. The percentages below are line coverage, so they show how many lines of our program code ran at least once during the tests.

| Folder | Lines run | Lines in total | Coverage |
|---|---|---|---|
| Algorithms | 80 | 80 | 100.0% |
| Agent | 109 | 115 | 94.8% |
| DataStructures | 641 | 677 | 94.7% |
| Services | 1255 | 1353 | 92.8% |
| Data | 914 | 1013 | 90.2% |

Moreover, Models is at 95.6%. The UI folder is only at 18.0%, which is expected, because the windows are tested by hand (hand-tests.md) and not by unit tests. Hence the whole program comes out at about 44%, while the five folders the card asks about are all above 90%.

## The three lowest files

ChainList.cs (DataStructures) is at 73.5%. The method Remove, which takes away the first item that matches a rule, never runs. Since Kushal's card 476 the hash table removes items itself, so nothing in the program calls ChainList.Remove any more. Nevertheless it is real logic with no test, thus it should either get a test or be deleted. Divyesh asked to keep it and test it, so I added ChainListRemoveTests.cs (6 tests), and ChainList.cs is now at 100.0%.

AppConfig.cs (Data) is at 75.4%. The lines that do not run are the error messages for a missing or empty appsettings.json, and the default constructor that reads the real file. The tests give AppConfig their own test file instead, so these error paths are never hit. They only throw an error with a message, hence this is low risk.

ScreenService.cs (Services) is at 77.6%. The catch blocks for when the database fails do not run, because the fake database never fails. In addition to that, the part of the sort that moves a screen down the list only runs when the screens come back out of order, and in the tests they always come back in order already. That sort step is real logic, so a test with screens in reverse order would cover it. Hence I added ScreenServiceOrderTests.cs, where screens 17 and 33 share a hash table slot with screen 1 and come out as 1, 17, 33, 2, so the sort has to move screen 2 down. ScreenService.cs is now at 82.9%, and only the catch blocks are left.

FileLoader.cs (Data) is also at 77.6%. The lines that skip some kinds of bad rows in the film file do not run, so a test file with those bad rows would cover them.

I told Divyesh and Akilesh about ChainList.Remove and the ScreenService sort, because they have real logic, so a test can be added for them.

## Run again after the two new tests

The new tests test code that already works, so they would pass straight away. Thus, for the red run I broke one line in each program file on purpose on my PC (Remove started with return false, and the line that moves a screen down was taken out). 5 of the 7 tests failed. Then I put both lines back without committing them, and all 7 passed. The screenshots are 490-coverage-gaps-red.png and 490-coverage-gaps-green.png.

Moreover, I ran dotnet-coverage again on 7 Dec 2026 with the same command. It gave 1407 tests, 1403 passed, 0 failed and 4 skipped. DataStructures went from 94.7% to 97.9% and Services from 92.8% to 93.1%. In addition to that, the other folders did not change, and the whole program is still at about 44%.

Screenshot of the first run: coverage.png (the end of the dotnet-coverage run with the test summary).
