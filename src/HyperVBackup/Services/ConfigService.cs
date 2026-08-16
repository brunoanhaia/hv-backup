using System;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using HyperVBackup.Models;

namespace HyperVBackup.Services
{
    public interface IConfigService
    {
        string ConfigFolderPath { get; }
        string ConfigFilePath { get; }
        string LogsFolderPath { get; }
        string DefaultBackupFolderPath { get; }
        BackupConfig LoadConfig();
        void SaveConfig(BackupConfig config);
    }

    public class ConfigService : IConfigService
    {
        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            WriteIndented = true,
            PropertyNameCaseInsensitive = true,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
        };

        public string ConfigFolderPath { get; }
        public string ConfigFilePath { get; }
        public string LogsFolderPath { get; }
        public string DefaultBackupFolderPath { get; }

        public ConfigService()
        {
            string programData = Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData);
            ConfigFolderPath = Path.Combine(programData, "Orih Tech", "HyperVBackup");
            ConfigFilePath = Path.Combine(ConfigFolderPath, "config.json");
            LogsFolderPath = Path.Combine(ConfigFolderPath, "logs");
            DefaultBackupFolderPath = Path.Combine(ConfigFolderPath, "backups");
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
                        if (string.IsNullOrWhiteSpace(config.BackupDestination))
                        {
                            config.BackupDestination = DefaultBackupFolderPath;
                        }
                        return config;
                    }
                }
            }
            catch (Exception)
            {
                // Fallback to clean default config on read error or corrupted file
            }

            var defaultConfig = new BackupConfig
            {
                BackupDestination = DefaultBackupFolderPath
            };

            // If config file doesn't exist yet, save the default config to ensure it's persisted in %ProgramData%
            try
            {
                SaveConfig(defaultConfig);
            }
            catch
            {
                // Non-fatal if initial save fails
            }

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
