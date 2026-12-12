// tests for PosterCache, card 445
using System.Drawing;
using CinemaBooking.UI;

namespace CinemaBooking.Tests;

[TestClass]
public class PosterCacheTests
{
    private int _loads;
    private int _builds;

    // stands in for the disk, "missing.jpg" has no file
    private Image? Load(string file)
    {
        _loads++;
        return file == "missing.jpg" ? null : new Bitmap(10, 10);
    }

    private Bitmap Build(Image poster, int width, int height)
    {
        _builds++;
        return new Bitmap(width, height);
    }

    [TestMethod]
    public void PC_01_SamePosterIsLoadedOnce()
    {
        // arrange
        PosterCache cache = new PosterCache(Load);

        // act
        Image? first = cache.Poster("a.jpg");
        Image? second = cache.Poster("a.jpg");

        // assert
        Assert.AreSame(first, second);
        Assert.AreEqual(1, _loads);
    }

    [TestMethod]
    public void PC_02_DifferentPostersAreLoadedSeparately()
    {
        // arrange
        PosterCache cache = new PosterCache(Load);

        // act
        cache.Poster("a.jpg");
        cache.Poster("b.jpg");

        // assert
        Assert.AreEqual(2, _loads);
        Assert.AreEqual(2, cache.PosterCount);
    }

    [TestMethod]
    public void PC_03_MissingPosterIsNotLoadedAgain()
    {
        // arrange
        PosterCache cache = new PosterCache(Load);

        // act
        Image? first = cache.Poster("missing.jpg");
        Image? second = cache.Poster("missing.jpg");

        // assert
        Assert.IsNull(first);
        Assert.IsNull(second);
        Assert.AreEqual(1, _loads);
    }

    [TestMethod]
    public void PC_04_SameThumbIsBuiltOnce()
    {
        // arrange
        PosterCache cache = new PosterCache(Load);

        // act
        Bitmap? first = cache.Thumb("a.jpg", 100, 150, Build);
        Bitmap? second = cache.Thumb("a.jpg", 100, 150, Build);

        // assert
        Assert.AreSame(first, second);
        Assert.AreEqual(1, _builds);
        Assert.AreEqual(1, _loads);
    }

    [TestMethod]
    public void PC_05_OtherSizeBuildsANewThumb()
    {
        // arrange
        PosterCache cache = new PosterCache(Load);

        // act
        cache.Thumb("a.jpg", 100, 150, Build);
        cache.Thumb("a.jpg", 120, 180, Build);

        // assert
        Assert.AreEqual(2, _builds);
        Assert.AreEqual(2, cache.ThumbCount);
        Assert.AreEqual(1, _loads);
    }

    [TestMethod]
    public void PC_06_MissingPosterGivesNoThumb()
    {
        // arrange
        PosterCache cache = new PosterCache(Load);

        // act
        Bitmap? thumb = cache.Thumb("missing.jpg", 100, 150, Build);

        // assert
        Assert.IsNull(thumb);
        Assert.AreEqual(0, _builds);
    }

    [TestMethod]
    public void PC_07_ForgetThumbsFreesThemAndKeepsPosters()
    {
        // arrange
        PosterCache cache = new PosterCache(Load);
        Bitmap? old_thumb = cache.Thumb("a.jpg", 100, 150, Build);

        // act
        cache.ForgetThumbs();
        Bitmap? new_thumb = cache.Thumb("a.jpg", 100, 150, Build);

        // assert
        Assert.AreNotSame(old_thumb, new_thumb);
        Assert.AreEqual(2, _builds);
        Assert.AreEqual(1, _loads);
        Assert.Throws<ArgumentException>(() => _ = old_thumb!.Width);
    }

    [TestMethod]
    public void PC_08_DisposeFreesThePosters()
    {
        // arrange
        PosterCache cache = new PosterCache(Load);
        Image? poster = cache.Poster("a.jpg");

        // act
        cache.Dispose();

        // assert
        Assert.Throws<ArgumentException>(() => _ = poster!.Width);
    }
}
