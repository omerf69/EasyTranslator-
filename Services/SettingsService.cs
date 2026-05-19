using System;
using System.IO;
using Newtonsoft.Json;

namespace EasyTranslator.Services
{
    public enum TranslatorEngine
    {
        Google,
        DeepL,
        Gemini
    }

    public class AppSettings
    {
        public TranslatorEngine SelectedEngine { get; set; } = TranslatorEngine.DeepL;
        public string DeepLApiKey { get; set; } = string.Empty;
        public string GeminiApiKey { get; set; } = string.Empty;
    }

    public static class SettingsService
    {
        private static readonly string SettingsPath = Path.Combine(
            AppDomain.CurrentDomain.BaseDirectory, "settings.json");

        private static AppSettings _current = Load();

        public static AppSettings Current => _current;

        public static AppSettings Load()
        {
            try
            {
                if (File.Exists(SettingsPath))
                {
                    string json = File.ReadAllText(SettingsPath);
                    _current = JsonConvert.DeserializeObject<AppSettings>(json) ?? new AppSettings();
                    return _current;
                }
            }
            catch { }
            _current = new AppSettings();
            return _current;
        }

        public static void Save()
        {
            try
            {
                string json = JsonConvert.SerializeObject(_current, Formatting.Indented);
                File.WriteAllText(SettingsPath, json);
            }
            catch { }
        }

        public static void SetEngine(TranslatorEngine engine)
        {
            _current.SelectedEngine = engine;
            Save();
        }

        public static void SetDeepLApiKey(string key)
        {
            _current.DeepLApiKey = key.Trim();
            Save();
        }

        public static void SetGeminiApiKey(string key)
        {
            _current.GeminiApiKey = key.Trim();
            Save();
        }
    }
}
