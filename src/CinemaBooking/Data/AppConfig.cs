// reads the connection string and the ai settings from appsettings.json (owner: kushal, ai settings: shankar)
using System;
using System.IO;
using System.Text.Json;

namespace CinemaBooking.Data
{
    // reads settings from the appsettings.json file next to the program
    // AppConfig.Current is the Singleton pattern (card 499, irwin): the whole app shares one AppConfig,
    // so there is one connection string and one api key for the whole app. it is made the first time
    // it is asked for. the constructors stay, so a test can still make its own AppConfig with its own file
    public class AppConfig
    {
        // the name of the config file
        private const string CONFIG_FILE_NAME = "appsettings.json";

        // the one shared AppConfig, made the first time Current is asked for (card 499)
        private static AppConfig? _current;

        // only one thread at a time may check and make _current, so two threads cannot make two of them
        private static readonly object _current_lock = new object();

        // the one AppConfig for the whole app, the same object every time
        public static AppConfig Current
        {
            get
            {
                lock (_current_lock)
                {
                    if (_current == null)
                    {
                        _current = new AppConfig();
                    }

                    return _current;
                }
            }
        }

        // for tests only: forgets the shared AppConfig, so the next Current makes a new one
        public static void Reset()
        {
            lock (_current_lock)
            {
                _current = null;
            }
        }

        // the full path of the config file
        private readonly string _file_path;

        // uses appsettings.json in the folder where the program runs
        public AppConfig()
        {
            _file_path = Path.Combine(AppContext.BaseDirectory, CONFIG_FILE_NAME);
        }

        // uses a given path, so a test can point to its own file
        public AppConfig(string file_path)
        {
            _file_path = file_path;
        }

        // returns the sql server connection string from the config file.
        // throws FileNotFoundException if the file is missing,
        // and InvalidOperationException if the connection string is missing or empty.
        public string GetConnectionString()
        {
            if (!File.Exists(_file_path))
            {
                throw new FileNotFoundException(
                    "appsettings.json was not found. Copy appsettings.example.json to appsettings.json and fill in your values.",
                    _file_path);
            }

            string json_text = File.ReadAllText(_file_path);

            using (JsonDocument document = JsonDocument.Parse(json_text))
            {
                JsonElement connection_strings;
                JsonElement connection_string;

                if (!document.RootElement.TryGetProperty("ConnectionStrings", out connection_strings)
                    || !connection_strings.TryGetProperty("CinemaDb", out connection_string))
                {
                    throw new InvalidOperationException("ConnectionStrings:CinemaDb is missing in appsettings.json.");
                }

                string? result = connection_string.GetString();

                if (string.IsNullOrWhiteSpace(result))
                {
                    throw new InvalidOperationException("ConnectionStrings:CinemaDb is empty in appsettings.json.");
                }

                return result;
            }
        }

        // reads the "Ai" section: endpoint, model and api key (owner: shankar).
        // a missing section or a missing value gives "", so the ai is simply off and the app keeps working.
        // throws FileNotFoundException if the file is missing, the same as GetConnectionString.
        public void GetAiSettings(out string endpoint, out string model_name, out string api_key)
        {
            endpoint = "";
            model_name = "";
            api_key = "";

            if (!File.Exists(_file_path))
            {
                throw new FileNotFoundException(
                    "appsettings.json was not found. Copy appsettings.example.json to appsettings.json and fill in your values.",
                    _file_path);
            }

            string json_text = File.ReadAllText(_file_path);

            using (JsonDocument document = JsonDocument.Parse(json_text))
            {
                JsonElement ai_section;
                if (!document.RootElement.TryGetProperty("Ai", out ai_section) || ai_section.ValueKind != JsonValueKind.Object)
                {
                    return;
                }

                endpoint = ReadText(ai_section, "Endpoint");
                model_name = ReadText(ai_section, "Model");
                api_key = ReadText(ai_section, "ApiKey");
            }
        }

        // reads the DataAccess setting: Ado or Ef, in any case. a missing or blank setting gives Ado.
        // throws FileNotFoundException if the file is missing, and InvalidOperationException if the value is not Ado or Ef.
        public DataAccessKind GetDataAccess()
        {
            if (!File.Exists(_file_path))
            {
                throw new FileNotFoundException(
                    "appsettings.json was not found. Copy appsettings.example.json to appsettings.json and fill in your values.",
                    _file_path);
            }

            string json_text = File.ReadAllText(_file_path);

            using (JsonDocument document = JsonDocument.Parse(json_text))
            {
                JsonElement setting;

                if (!document.RootElement.TryGetProperty("DataAccess", out setting))
                {
                    return DataAccessKind.Ado;
                }

                if (setting.ValueKind != JsonValueKind.String)
                {
                    throw new InvalidOperationException("DataAccess must be Ado or Ef in appsettings.json.");
                }

                string text = (setting.GetString() ?? "").Trim();

                if (text == "" || string.Equals(text, "Ado", StringComparison.OrdinalIgnoreCase))
                {
                    return DataAccessKind.Ado;
                }

                if (string.Equals(text, "Ef", StringComparison.OrdinalIgnoreCase))
                {
                    return DataAccessKind.Ef;
                }

                throw new InvalidOperationException("DataAccess must be Ado or Ef in appsettings.json.");
            }
        }
        // reads the Tmdb section: the api key for the film refresh (card 485, owner: kushal)
        // a missing section or a missing or blank value gives "", so the refresh is simply off
        // throws FileNotFoundException if the file is missing, the same as GetConnectionString
        public string GetTmdbKey()
        {
            if (!File.Exists(_file_path))
            {
                throw new FileNotFoundException(
                    "appsettings.json was not found. Copy appsettings.example.json to appsettings.json and fill in your values.",
                    _file_path);
            }

            string json_text = File.ReadAllText(_file_path);

            using (JsonDocument document = JsonDocument.Parse(json_text))
            {
                JsonElement tmdb_section;
                if (!document.RootElement.TryGetProperty("Tmdb", out tmdb_section) || tmdb_section.ValueKind != JsonValueKind.Object)
                {
                    return "";
                }

                return ReadText(tmdb_section, "ApiKey");
            }
        }
        // the text of one setting, trimmed, or "" if it is missing or is not text (owner: shankar)
        private static string ReadText(JsonElement section, string name)
        {
            JsonElement value;

            if (!section.TryGetProperty(name, out value) || value.ValueKind != JsonValueKind.String)
            {
                return "";
            }

            string? text = value.GetString();

            if (text == null)
            {
                return "";
            }

            return text.Trim();
        }
    }
}