using System;
using System.IO;
using System.Text.Json;

namespace RobloxMultiUtility
{
    public class JsonConfigService : IConfigService
    {
        private readonly string _configPath;

        public JsonConfigService()
        {
            string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            string folder = Path.Combine(appData, "SPTS_Pro_Utility");
            Directory.CreateDirectory(folder);
            _configPath = Path.Combine(folder, "config.json");
        }

        public AppSettings Load()
        {
            try
            {
                if (File.Exists(_configPath))
                {
                    string json = File.ReadAllText(_configPath);
                    AppSettings? loaded = JsonSerializer.Deserialize<AppSettings>(json);
                    if (loaded != null)
                    {
                        if (loaded.Profiles.Count == 4)
                        {
                            loaded.Profiles.Add(new StatProfile("Jump", "100M", "1B", "500K", 1.00));
                        }
                        if (loaded.Profiles.Count >= 5)
                        {
                            if (Math.Abs(loaded.Profiles[0].FixedInterval - 1.15) < 0.01)
                            {
                                loaded.Profiles[0].FixedInterval = 0.71;
                            }
                            Save(loaded);
                            return loaded;
                        }
                    }
                }
            }
            catch
            {
            }
            return new AppSettings();
        }

        public void Save(AppSettings settings)
        {
            try
            {
                JsonSerializerOptions options = new JsonSerializerOptions { WriteIndented = true };
                string json = JsonSerializer.Serialize(settings, options);
                File.WriteAllText(_configPath, json);
            }
            catch
            {
            }
        }
    }
}
