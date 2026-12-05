using System;
using System.IO;
using System.Text.Json;

namespace FLPresence
{
    public sealed class AppSettings
    {
        public bool MatchLogo { get; set; }
        public bool LogoAnim { get; set; }

        private static readonly string DirectoryPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "FLPresence"
        );

        private static readonly string FilePath = Path.Combine(
            DirectoryPath,
            "settings.json"
        );

        public static AppSettings Load()
        {
            try
            {
                if (File.Exists(FilePath))
                {
                    return JsonSerializer.Deserialize<AppSettings>(
                        File.ReadAllText(FilePath)
                    ) ?? new AppSettings();
                }
            }
            catch
            {
            }

            return new AppSettings();
        }

        public void Save()
        {
            try
            {
                Directory.CreateDirectory(DirectoryPath);

                File.WriteAllText(
                    FilePath,
                    JsonSerializer.Serialize(
                        this,
                        new JsonSerializerOptions { WriteIndented = true }
                    )
                );
            }
            catch
            {
            }
        }
    }
}