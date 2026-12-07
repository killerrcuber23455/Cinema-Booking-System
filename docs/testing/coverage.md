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

ChainList.cs (DataStructures) is at 73.5%. The method Remove, which takes away the first item that matches a rule, never runs. Since Kushal's card 476 the hash table removes items itself, so nothing in the program calls ChainList.Remove any more. Nevertheless it is real logic with no test, thus it should either get a test or be deleted.

AppConfig.cs (Data) is at 75.4%. The lines that do not run are the error messages for a missing or empty appsettings.json, and the default constructor that reads the real file. The tests give AppConfig their own test file instead, so these error paths are never hit. They only throw an error with a message, hence this is low risk.

ScreenService.cs (Services) is at 77.6%. The catch blocks for when the database fails do not run, because the fake database never fails. In addition to that, the part of the sort that moves a screen down the list only runs when the screens come back out of order, and in the tests they always come back in order already. That sort step is real logic, so a test with screens in reverse order would cover it.

FileLoader.cs (Data) is also at 77.6%. The lines that skip some kinds of bad rows in the film file do not run, so a test file with those bad rows would cover them.

I told Divyesh and Akilesh about ChainList.Remove and the ScreenService sort, because they have real logic, so a test can be added for them.

Screenshot: coverage.png (the end of the dotnet-coverage run with the test summary).
