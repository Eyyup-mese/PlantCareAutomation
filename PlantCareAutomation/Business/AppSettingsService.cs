using System;
using System.IO;
using System.Text.Json;

namespace PlantCareAutomation.Business
{
    public static class AppSettingsService
    {
        private static readonly string SettingsFolder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "PlantCareAutomation");

        private static readonly string SettingsFilePath = Path.Combine(SettingsFolder, "settings.json");

        private class AppSettingsModel
        {
            public string GeminiApiKey { get; set; } = string.Empty;
        }

        public static string LoadApiKey()
        {
            try
            {
                if (!File.Exists(SettingsFilePath))
                    return Environment.GetEnvironmentVariable("GEMINI_API_KEY") ?? string.Empty;

                string json = File.ReadAllText(SettingsFilePath);
                var model = JsonSerializer.Deserialize<AppSettingsModel>(json);
                return model?.GeminiApiKey ?? string.Empty;
            }
            catch
            {
                return string.Empty;
            }
        }

        public static void SaveApiKey(string? apiKey)
        {
            try
            {
                Directory.CreateDirectory(SettingsFolder);
                var model = new AppSettingsModel
                {
                    GeminiApiKey = (apiKey ?? string.Empty).Trim()
                };
                string json = JsonSerializer.Serialize(model, new JsonSerializerOptions { WriteIndented = true });
                File.WriteAllText(SettingsFilePath, json);
            }
            catch
            {
                // Dosya yazma izni kısıtlıysa sessizce devam et
            }
        }
    }
}
