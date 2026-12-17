// tests that several threads can use the shared tables at the same time (owner: divyesh)
// card 465: the UI thread and the background tasks both use ShowingTable and MemberTable. our HashTable is not
// thread-safe, so each table must keep its own lock. every test starts the threads at the same moment, repeats the
// whole thing many times, and checks that nothing is lost, nothing is added twice and no thread throws.
using CinemaBooking.DataStructures;
using CinemaBooking.Models;

namespace CinemaBooking.Tests;

// these tests use many threads, so they must not run next to other tests
[DoNotParallelize]
[TestClass]
public class SharedTableThreadTests
{
    private const int THREADS = 8;
    private const int ITEMS_PER_THREAD = 125;

    // 8 threads of 125 items each: 1000 items in all, enough to make the hash table resize several times
    private const int TOTAL_ITEMS = THREADS * ITEMS_PER_THREAD;

    // how many times the whole test is repeated, one lucky run proves nothing about threads
    private const int ROUNDS = 30;
    private const int SAME_ITEM_ROUNDS = 200;

    // a thread that has not finished after this long is counted as stuck
    private const int WAIT_SECONDS = 30;

    // ---------- helpers ----------

    // runs work on THREADS threads that all start at the same moment and waits for them. gives back the first
    // exception any thread threw, null if none did. the number given to work is the thread number, 0 to 7
    private static Exception? RunTogether(Action<int> work)
    {
        Exception? first_error = null;
        object error_lock = new object();
        Barrier start_line = new Barrier(THREADS);
        Thread[] threads = new Thread[THREADS];

        for (int number = 0; number < THREADS; number++)
        {
            int thread_number = number;

            threads[number] = new Thread(() =>
            {
                try
                {
                    start_line.SignalAndWait();
                    work(thread_number);
                }
                catch (Exception error)
                {
                    lock (error_lock)
                    {
                        if (first_error == null)
                        {
                            first_error = error;
                        }
                    }
                }
            });

            // a background thread cannot keep the test program alive if it is stuck
            threads[number].IsBackground = true;
            threads[number].Start();
        }

        for (int number = 0; number < THREADS; number++)
        {
            if (!threads[number].Join(TimeSpan.FromSeconds(WAIT_SECONDS)))
            {
                Assert.Fail("a thread did not finish within " + WAIT_SECONDS + " seconds");
            }
        }

        return first_error;
    }

    // a member with an email made from the number
    private static Member MakeMember(int number)
    {
        return new Member(number, "Thread Member", MakeEmail(number), "07123456789", Tier.Standard, 0, 0,
            new DateTime(2026, 11, 1, 12, 0, 0));
    }

    private static string MakeEmail(int number)
    {
        return "member" + number + "@thread.test";
    }

    // ---------- ShowingTable ----------

    // 8 threads add 125 showings each and read at the same time (find one, list all now and then)
    [TestMethod]
    public void ShowingTable_ManyThreadsAddAndRead_NothingIsLost()
    {
        DateTime starts_at = new DateTime(2030, 1, 1, 18, 0, 0);

        for (int round = 0; round < ROUNDS; round++)
        {
            ShowingTable table = new ShowingTable();

            Exception? error = RunTogether(thread_number =>
            {
                for (int item = 0; item < ITEMS_PER_THREAD; item++)
                {
                    int showing_id = (thread_number * ITEMS_PER_THREAD) + item + 1;

                    table.CreateShowing(showing_id, 1, 1, starts_at, 250m, 2, 2);
                    table.FindShowing(showing_id);

                    if (item % 25 == 0)
                    {
                        table.ListAll();
                    }
                }
            });

            Assert.IsNull(error, "round " + round + ": a thread threw " + error);
            Assert.AreEqual(TOTAL_ITEMS, table.Count, "round " + round + ": the count is wrong");
            Assert.HasCount(TOTAL_ITEMS, table.ListAll());

            for (int showing_id = 1; showing_id <= TOTAL_ITEMS; showing_id++)
            {
                Assert.IsNotNull(table.FindShowing(showing_id), "round " + round + ": showing " + showing_id + " was lost");
            }
        }
    }

    // the same id from every thread at once: CreateShowing looks first and then adds, so only one may win
    [TestMethod]
    public void ShowingTable_SameIdFromManyThreads_OnlyOneIsCreated()
    {
        DateTime starts_at = new DateTime(2030, 1, 1, 18, 0, 0);

        for (int round = 0; round < SAME_ITEM_ROUNDS; round++)
        {
            ShowingTable table = new ShowingTable();
            int created_count = 0;

            Exception? error = RunTogether(thread_number =>
            {
                if (table.CreateShowing(1, 1, 1, starts_at, 250m, 2, 2))
                {
                    Interlocked.Increment(ref created_count);
                }
            });

            Assert.IsNull(error, "round " + round + ": a thread threw " + error);
            Assert.AreEqual(1, created_count, "round " + round + ": more than one thread created showing 1");
            Assert.AreEqual(1, table.Count, "round " + round + ": the count is wrong");
        }
    }

    // ---------- MemberTable ----------

    // 8 threads add 125 members each and read at the same time (find one, list all now and then)
    [TestMethod]
    public void MemberTable_ManyThreadsAddAndRead_NothingIsLost()
    {
        for (int round = 0; round < ROUNDS; round++)
        {
            MemberTable table = new MemberTable();

            Exception? error = RunTogether(thread_number =>
            {
                for (int item = 0; item < ITEMS_PER_THREAD; item++)
                {
                    int number = (thread_number * ITEMS_PER_THREAD) + item + 1;

                    table.AddMember(MakeMember(number));
                    table.FindByEmail(MakeEmail(number));

                    if (item % 25 == 0)
                    {
                        table.ListAll();
                    }
                }
            });

            Assert.IsNull(error, "round " + round + ": a thread threw " + error);
            Assert.AreEqual(TOTAL_ITEMS, table.Count, "round " + round + ": the count is wrong");
            Assert.HasCount(TOTAL_ITEMS, table.ListAll());

            for (int number = 1; number <= TOTAL_ITEMS; number++)
            {
                Assert.IsNotNull(table.FindByEmail(MakeEmail(number)), "round " + round + ": member " + number + " was lost");
            }
        }
    }

    // the same email from every thread at once: only one may be added
    [TestMethod]
    public void MemberTable_SameEmailFromManyThreads_OnlyOneIsAdded()
    {
        for (int round = 0; round < SAME_ITEM_ROUNDS; round++)
        {
            MemberTable table = new MemberTable();
            int added_count = 0;

            Exception? error = RunTogether(thread_number =>
            {
                if (table.AddMember(MakeMember(1)))
                {
                    Interlocked.Increment(ref added_count);
                }
            });

            Assert.IsNull(error, "round " + round + ": a thread threw " + error);
            Assert.AreEqual(1, added_count, "round " + round + ": more than one thread added the member");
            Assert.AreEqual(1, table.Count, "round " + round + ": the count is wrong");
        }
    }
}
