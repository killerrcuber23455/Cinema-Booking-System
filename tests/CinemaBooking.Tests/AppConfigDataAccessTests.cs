// tests for the DataAccess setting (Ado or Ef) in appsettings.json (owner: kushal)
using System;
using System.IO;
using CinemaBooking.Data;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CinemaBooking.Tests;

[TestClass]
public class AppConfigDataAccessTests
{
    private string _file_path = "";

    [TestInitialize]
    public void SetUp()
    {
        _file_path = Path.Combine(Path.GetTempPath(), "cinema_data_access_" + Guid.NewGuid().ToString("N") + ".json");
    }

    [TestCleanup]
    public void TearDown()
    {
        if (File.Exists(_file_path))
        {
            File.Delete(_file_path);
        }
    }

    // writes the given json to a temporary file and reads the setting from it
    private DataAccessKind Read(string json_text)
    {
        File.WriteAllText(_file_path, json_text);
        return new AppConfig(_file_path).GetDataAccess();
    }

    [TestMethod]
    public void GetDataAccess_NoSetting_GivesAdo()
    {
        Assert.AreEqual(DataAccessKind.Ado, Read("{}"));
    }

    [TestMethod]
    public void GetDataAccess_AdoSetting_GivesAdo()
    {
        Assert.AreEqual(DataAccessKind.Ado, Read("{ \"DataAccess\": \"Ado\" }"));
    }

    [TestMethod]
    [DataRow("Ef")]
    [DataRow("ef")]
    [DataRow("EF")]
    [DataRow("  Ef  ")]
    public void GetDataAccess_EfSettingInAnyCase_GivesEf(string text)
    {
        Assert.AreEqual(DataAccessKind.Ef, Read("{ \"DataAccess\": \"" + text + "\" }"));
    }

    [TestMethod]
    public void GetDataAccess_BlankSetting_GivesAdo()
    {
        Assert.AreEqual(DataAccessKind.Ado, Read("{ \"DataAccess\": \"   \" }"));
    }

    [TestMethod]
    public void GetDataAccess_UnknownText_IsRefusedAndSaysAdoOrEf()
    {
        InvalidOperationException error = Assert.ThrowsExactly<InvalidOperationException>(() => Read("{ \"DataAccess\": \"Banana\" }"));
        Assert.Contains("Ado or Ef", error.Message);
    }

    [TestMethod]
    public void GetDataAccess_ValueNotText_IsRefused()
    {
        Assert.ThrowsExactly<InvalidOperationException>(() => Read("{ \"DataAccess\": 5 }"));
    }

    [TestMethod]
    public void GetDataAccess_MissingFile_Throws()
    {
        AppConfig config = new AppConfig(_file_path);
        Assert.ThrowsExactly<FileNotFoundException>(() => config.GetDataAccess());
    }
}
