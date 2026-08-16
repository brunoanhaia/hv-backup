using System;
using System.Collections.Generic;

namespace HyperVBackup.Models
{
    public class BackupConfig
    {
        public string BackupDestination { get; set; } = string.Empty;

        // Backward compatibility property for existing JSON configuration files
        public string BackupDrive
        {
            get => BackupDestination;
            set => BackupDestination = value;
        }

        public string SevenZipPath { get; set; } = string.Empty;
        public string RclonePath { get; set; } = string.Empty;
        public string RcloneRemote { get; set; } = "onedrive-backup:Backups_HyperV";
        public List<string> PredefinedVms { get; set; } = new List<string>();
        public bool BackupAllIfEmpty { get; set; } = true;
        public string LogDirectory { get; set; } = string.Empty;
    }
}
