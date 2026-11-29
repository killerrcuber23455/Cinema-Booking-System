// tests for reading the ai settings from appsettings.json, using a temporary file (owner: shankar)
// written before the code for card 372, so they fail first (red) and pass after (green)
using CinemaBooking.Data;
using System.Drawing;

namespace CinemaBooking.Tests;

[TestClass]
public class AppConfigAiTests
{
    private const string CONNECTION = "Server=test;Database=CinemaBookingTest;";
    private const String FULL_JSON = """
        {
          "ConnectionStrings": { "CinemaDb": "Server=test;Database=CinemaBookingTest;" },
          "Ai": { "ApiKey": "test-key", "Endpoint": "https://example.com/ai", "Model": "test-model" }
        }
        """;
    private const string NO_AI_JSON = """
        { "ConnectionStrings": { "CinemaDb": "Server=test;Database=CinemaBookingTest;" } }
        """;

    private const string NOT_TEXT_JSON = """
        { "Ai": { "ApiKey": 123, "Endpoint": true, "Model": null } }
        """;
    private string _file_path = "";

    [TestInitialize]
    public void SetUp()
    {
        _file_path = Path.Combine(Path.GetTempPath(), "appsettings-test-" + Guid.NewGuid() + ".json");
    }

    [TestCleanup]
    public void TearDown()
    {
        if (File.Exists(_file_path))
        {
            File.Delete(_file_path);
        }
    }

    private AppConfig WriteConfig(string json_text)
    {
        File.WriteAllText(_file_path, json_text);
        return new AppConfig(_file_path);
    }

    //AICLIENT-15
    [TestMethod]
    public void GetAiSettings_FullSection_ReadsAllThree()
    {
        AppConfig config = WriteConfig(FULL_JSON);

        config.GetAiSettings(out string endpoint, out string model_name, out string api_key);

        Assert.AreEqual("https://example.com/ai", endpoint);
        Assert.AreEqual("test-model", model_name);
        Assert.AreEqual("test-key", api_key);
    }

    // AICLIENT-16
    [TestMethod]
    public void GetAiSettings_NoAiSection_GivesEmptyValues()
    {
        AppConfig config = WriteConfig(NO_AI_JSON);

        config.GetAiSettings(out string endpoint, out string model_name, out string api_key);

        Assert.AreEqual("", endpoint);
        Assert.AreEqual("", model_name);
        Assert.AreEqual("", api_key);
    }

    // AICLIENT-17
    [TestMethod]
    public void GetAiSettings_ValuesNotText_GivesEmptyValues()
    {
        AppConfig config = WriteConfig(NOT_TEXT_JSON);

        config.GetAiSettings(out string endpoint, out string model_name, out string api_key);

        Assert.AreEqual("", endpoint);
        Assert.AreEqual("", model_name);
        Assert.AreEqual("", api_key);
    }

    // AICLIENT-18
    [TestMethod]
    public void GetAiSettings_MissingFile_Throws()
    {
        AppConfig config = new AppConfig(_file_path);

        Assert.ThrowsExactly<FileNotFoundException>(() => config.GetAiSettings(out _, out _, out _));
    }

    // AICLIENT-19
    [TestMethod]
    public void GetConnectionString_WithAiSection_StillReadsConnection()
    {
        AppConfig config = WriteConfig(FULL_JSON);

        Assert.AreEqual(CONNECTION, config.GetConnectionString());
    }
}