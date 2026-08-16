using System;
using System.IO;
using System.Text.Json;
using HyperVBackup.Models;

namespace HyperVBackup.Services
{
    public interface IConfigService
    {
        string ConfigFolderPath { get; }
        string ConfigFilePath { get; }
        BackupConfig LoadConfig();
        void SaveConfig(BackupConfig config);
    }

    public class ConfigService : IConfigService
    {
        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            WriteIndented = true
        };

        public string ConfigFolderPath { get; }
        public string ConfigFilePath { get; }

        public ConfigService()
        {
            string programData = Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData);
            ConfigFolderPath = Path.Combine(programData, "Orih Tech", "HyperVBackup");
            ConfigFilePath = Path.Combine(ConfigFolderPath, "config.json");
        }

        public BackupConfig LoadConfig()
        {
            try
            {
                if (File.Exists(ConfigFilePath))
                {
                    string json = File.ReadAllText(ConfigFilePath);
                    var config = JsonSerializer.Deserialize<BackupConfig>(json, JsonOptions);
                    if (config != null)
                    {
                        return config;
                    }
                }
            }
            catch
            {
                // Fallback to default config on read error
            }

            var defaultConfig = new BackupConfig();
            return defaultConfig;
        }

        public void SaveConfig(BackupConfig config)
        {
            try
            {
                if (!Directory.Exists(ConfigFolderPath))
                {
                    Directory.CreateDirectory(ConfigFolderPath);
                }

                string json = JsonSerializer.Serialize(config, JsonOptions);
                File.WriteAllText(ConfigFilePath, json);
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException($"Failed to save configuration to '{ConfigFilePath}': {ex.Message}", ex);
            }
        }
    }
}
