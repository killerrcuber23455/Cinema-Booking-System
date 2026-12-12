# Pseudocode: AppConfig singleton (card 499)

Owner: Irwin. Week 10 (design patterns). Card 499.

AppConfig reads appsettings.json: the connection string, the data access kind (Ado or Ef) and the AI settings. Before this card, each place that needed the settings made its own new AppConfig. Now AppConfig.Current is the Singleton pattern: the whole app shares one AppConfig object. The one reason is that there must be one connection string and one API key for the whole app, read from one place.

Moreover, the constructors stay as they are, so a test can still make its own AppConfig that points to its own file. Reset is only for tests, so each test can start without a shared object.

## Pseudocode

```text
shared = NOTHING
lock = one lock object

CURRENT
    TAKE lock                      // only one thread at a time runs the next lines
        IF shared IS NOTHING
            shared = NEW AppConfig  // uses appsettings.json next to the program
        END IF
        answer = shared
    LET GO OF lock
    RETURN answer
END

RESET                              // tests only
    TAKE lock
        shared = NOTHING
    LET GO OF lock
END
```

Without the lock, two threads could both see NOTHING at the same moment and both make a new AppConfig, so there would be two. With the lock, the second thread waits, then sees the one the first thread made.

## Complexity

CURRENT is O(1): one check and, the first time only, one new object. Taking the lock costs a little each time, but it is very small next to reading the file, which each Get method still does when it is called.

## Where it is used

The desktop Program.cs now asks for AppConfig.Current instead of making a new AppConfig. The website does not use AppConfig: it reads the same appsettings.json names through ASP.NET's own settings, which already keep one copy for the whole site, and its tests give their own settings that way.
