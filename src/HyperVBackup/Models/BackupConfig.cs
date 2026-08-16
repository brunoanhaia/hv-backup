using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace HyperVBackup.Models
{
    public class BackupConfig
    {
        private string _backupDestination = string.Empty;

        public string BackupDestination
        {
            get => _backupDestination;
            set => _backupDestination = value;
        }

        // Backward compatibility property for existing JSON configuration files
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? BackupDrive
        {
            get => null;
            set
            {
                if (string.IsNullOrWhiteSpace(_backupDestination) && !string.IsNullOrWhiteSpace(value))
                {
                    _backupDestination = value;
                }
            }
        }

        public string SevenZipPath { get; set; } = string.Empty;
        public string RclonePath { get; set; } = string.Empty;
        public string RcloneRemote { get; set; } = "onedrive-backup:Backups_HyperV";
        public List<string> PredefinedVms { get; set; } = new List<string>();
        public bool BackupAllIfEmpty { get; set; } = true;
        public string LogDirectory { get; set; } = string.Empty;
    }
}
