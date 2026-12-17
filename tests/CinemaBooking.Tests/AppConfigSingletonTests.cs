// tests for AppConfig.Current, the Singleton for the settings, card 499 (owner: irwin)
// the class shares one static AppConfig, so these tests must not run at the same time as each other
using CinemaBooking.Data;

namespace CinemaBooking.Tests;

[TestClass]
[DoNotParallelize]
public class AppConfigSingletonTests
{
    private const int THREADS = 50;

    [TestInitialize]
    public void SetUp()
    {
        AppConfig.Reset();
    }

    [TestCleanup]
    public void TearDown()
    {
        AppConfig.Reset();
    }

    // SINGLE-01: two calls give back the very same object, not two copies
    [TestMethod]
    public void Current_TwoCalls_GiveTheSameObject()
    {
        AppConfig first = AppConfig.Current;
        AppConfig second = AppConfig.Current;

        Assert.AreSame(first, second);
    }

    // SINGLE-02: many threads asking at the same moment still all get the one object (thread-safe)
    [TestMethod]
    public void Current_ManyThreadsAtOnce_AllGetTheSameObject()
    {
        AppConfig[] seen = new AppConfig[THREADS];

        Parallel.For(0, THREADS, index =>
        {
            seen[index] = AppConfig.Current;
        });

        for (int index = 0; index < THREADS; index++)
        {
            Assert.AreSame(seen[0], seen[index], "thread " + index);
        }
    }

    // SINGLE-03: after Reset the next call makes a new object (only the tests use Reset)
    [TestMethod]
    public void Reset_ThenCurrent_GivesANewObject()
    {
        AppConfig before = AppConfig.Current;

        AppConfig.Reset();
        AppConfig after = AppConfig.Current;

        Assert.AreNotSame(before, after);
    }

    // SINGLE-04: the constructor still makes a separate AppConfig, so a test can use its own file
    [TestMethod]
    public void Constructor_WithOwnFile_IsNotTheSharedOne()
    {
        AppConfig own = new AppConfig("test-settings.json");

        Assert.AreNotSame(AppConfig.Current, own);
    }
}
