using System;
using System.IO;
using System.Runtime.Serialization.Json;
using TremorGuard.Models;

namespace TremorGuard.Services
{
    public sealed class SettingsService
    {
        private static readonly string SettingsDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "TremorGuard");

        private static readonly string SettingsPath = Path.Combine(SettingsDir, "settings.json");

        public AppSettings Load()
        {
            try
            {
                if (!File.Exists(SettingsPath))
                {
                    return new AppSettings();
                }

                using var stream = File.OpenRead(SettingsPath);
                var serializer = new DataContractJsonSerializer(typeof(AppSettings));
                if (serializer.ReadObject(stream) is AppSettings loaded)
                {
                    return loaded;
                }
            }
            catch
            {
                // При повреждении файла возвращаем настройки по умолчанию
            }

            return new AppSettings();
        }

        public void Save(AppSettings settings)
        {
            try
            {
                Directory.CreateDirectory(SettingsDir);
                using var stream = File.Create(SettingsPath);
                var serializer = new DataContractJsonSerializer(typeof(AppSettings));
                serializer.WriteObject(stream, settings);
            }
            catch
            {
                // Игнорируем временные ошибки записи
            }
        }
    }
}
