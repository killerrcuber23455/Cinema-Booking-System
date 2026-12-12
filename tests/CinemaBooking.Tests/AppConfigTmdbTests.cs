// tests for AppConfig.GetTmdbKey: reading the TMDB api key from appsettings.json (card 485, owner: kushal)
using System;
using System.IO;
using CinemaBooking.Data;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CinemaBooking.Tests
{
    [TestClass]
    public class AppConfigTmdbTests
    {
        // writes a json file in its own temp folder, runs the check on it and cleans up
        private static string ReadKey(string json)
        {
            string folder = Path.Combine(Path.GetTempPath(), "tmdb-config-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            try
            {
                string file_path = Path.Combine(folder, "appsettings.json");
                File.WriteAllText(file_path, json);
                return new AppConfig(file_path).GetTmdbKey();
            }
            finally
            {
                Directory.Delete(folder, true);
            }
        }

        [TestMethod]
        public void GetTmdbKey_KeyPresent_ReturnsKey()
        {
            Assert.AreEqual("abc123", ReadKey("{ \"Tmdb\": { \"ApiKey\": \"abc123\" } }"));
        }

        [TestMethod]
        public void GetTmdbKey_KeyHasSpaces_ReturnsTrimmedKey()
        {
            Assert.AreEqual("abc123", ReadKey("{ \"Tmdb\": { \"ApiKey\": \"  abc123  \" } }"));
        }

        [TestMethod]
        public void GetTmdbKey_NoTmdbSection_ReturnsEmpty()
        {
            Assert.AreEqual("", ReadKey("{ \"DataAccess\": \"Ado\" }"));
        }

        [TestMethod]
        public void GetTmdbKey_SectionWithoutApiKey_ReturnsEmpty()
        {
            Assert.AreEqual("", ReadKey("{ \"Tmdb\": { } }"));
        }

        [TestMethod]
        public void GetTmdbKey_BlankKey_ReturnsEmpty()
        {
            Assert.AreEqual("", ReadKey("{ \"Tmdb\": { \"ApiKey\": \"   \" } }"));
        }

        [TestMethod]
        public void GetTmdbKey_KeyIsNotText_ReturnsEmpty()
        {
            Assert.AreEqual("", ReadKey("{ \"Tmdb\": { \"ApiKey\": 12345 } }"));
        }

        [TestMethod]
        public void GetTmdbKey_FileMissing_Throws()
        {
            string missing = Path.Combine(Path.GetTempPath(), "no-such-" + Guid.NewGuid().ToString("N"), "appsettings.json");
            Assert.ThrowsExactly<FileNotFoundException>(() => new AppConfig(missing).GetTmdbKey());
        }
    }
}