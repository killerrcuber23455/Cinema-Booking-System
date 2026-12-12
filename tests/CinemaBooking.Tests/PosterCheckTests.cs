// tests for checking many poster files at once in the film import, card 500 (owner: irwin)
// written before the code, so they fail first (red) and pass after (green)
using CinemaBooking.Services;

namespace CinemaBooking.Tests;

[TestClass]
public class PosterCheckTests
{
    private static readonly byte[] JPG_START = { 0xFF, 0xD8, 0xFF, 0xE0 };
    private static readonly byte[] PNG_START = { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A };

    private string _work = "";

    [TestInitialize]
    public void MakeFolder()
    {
        _work = Path.Combine(Path.GetTempPath(), "poster_check_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_work);
    }

    [TestCleanup]
    public void DeleteFolder()
    {
        if (Directory.Exists(_work))
        {
            Directory.Delete(_work, true);
        }
    }

    // a file that starts with the given bytes and is filled up to the given size with zeros
    private string MakeFile(string name, byte[] start, int bytes)
    {
        byte[] content = new byte[Math.Max(bytes, start.Length)];
        Array.Copy(start, content, start.Length);
        string path = Path.Combine(_work, name);
        File.WriteAllBytes(path, content);
        return path;
    }

    // PC-01: good JPG and PNG posters give no problem, one by one and in parallel
    [TestMethod]
    public void CheckAll_GoodPosters_NoProblems()
    {
        string[] paths =
        {
            MakeFile("one.jpg", JPG_START, 2000),
            MakeFile("two.png", PNG_START, 2000),
            MakeFile("three.jpeg", JPG_START, 2000),
        };

        string[] one_by_one = PosterCheck.CheckAllOneByOne(paths);
        string[] parallel = PosterCheck.CheckAllParallel(paths);

        for (int index = 0; index < paths.Length; index++)
        {
            Assert.AreEqual("", one_by_one[index], "one by one, file " + index);
            Assert.AreEqual("", parallel[index], "parallel, file " + index);
        }
        Assert.AreEqual("", PosterCheck.Report(paths, parallel));
    }

    // PC-02: a file that is not there gives the missing message
    [TestMethod]
    public void CheckOne_MissingFile_GivesTheMissingMessage()
    {
        string path = Path.Combine(_work, "gone.jpg");

        Assert.AreEqual(PosterImport.MISSING_TEXT, PosterCheck.CheckOne(path));
    }

    // PC-03: a text file named film.jpg is not a real picture
    [TestMethod]
    public void CheckOne_TextFileNamedJpg_IsNotAPicture()
    {
        string path = Path.Combine(_work, "film.jpg");
        File.WriteAllText(path, "this is only text, not a picture");

        Assert.AreEqual(PosterCheck.NOT_PICTURE_TEXT, PosterCheck.CheckOne(path));
    }

    // PC-04: a real JPG that is one byte over the 5 MB limit is too big
    [TestMethod]
    public void CheckOne_FileOverTheLimit_GivesTheTooBigMessage()
    {
        string path = MakeFile("huge.jpg", JPG_START, PosterImport.MAX_BYTES + 1);

        Assert.AreEqual(PosterImport.BIG_TEXT, PosterCheck.CheckOne(path));
    }

    // PC-05: 200 good and bad files at once give exactly the same answers as one by one, in the same order
    [TestMethod]
    public void CheckAllParallel_ManyFiles_SameAnswersAsOneByOne()
    {
        string[] paths = new string[200];

        for (int index = 0; index < paths.Length; index++)
        {
            if (index % 4 == 0)
            {
                paths[index] = MakeFile("poster" + index + ".jpg", JPG_START, 1000);
            }
            else if (index % 4 == 1)
            {
                paths[index] = MakeFile("poster" + index + ".png", PNG_START, 1000);
            }
            else if (index % 4 == 2)
            {
                paths[index] = Path.Combine(_work, "missing" + index + ".jpg");
            }
            else
            {
                paths[index] = MakeFile("text" + index + ".png", new byte[] { 0x41, 0x42 }, 1000);
            }
        }

        string[] one_by_one = PosterCheck.CheckAllOneByOne(paths);
        string[] parallel = PosterCheck.CheckAllParallel(paths);

        Assert.AreEqual(one_by_one.Length, parallel.Length);
        for (int index = 0; index < paths.Length; index++)
        {
            Assert.AreEqual(one_by_one[index], parallel[index], "file " + index);
        }
        Assert.AreEqual("", parallel[0]);
        Assert.AreEqual(PosterImport.MISSING_TEXT, parallel[2]);
        Assert.AreEqual(PosterCheck.NOT_PICTURE_TEXT, parallel[3]);
    }

    // PC-06: the report lists every problem together, one line each, in the order of the files
    [TestMethod]
    public void Report_SomeProblems_ListsEachWithItsFileName()
    {
        string[] paths =
        {
            MakeFile("good.jpg", JPG_START, 1000),
            Path.Combine(_work, "gone.png"),
            MakeFile("fake.jpg", new byte[] { 0x41 }, 1000),
        };

        string report = PosterCheck.Report(paths, PosterCheck.CheckAllParallel(paths));

        string expected = "gone.png: " + PosterImport.MISSING_TEXT + Environment.NewLine
            + "fake.jpg: " + PosterCheck.NOT_PICTURE_TEXT;
        Assert.AreEqual(expected, report);
    }
}
