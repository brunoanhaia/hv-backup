using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace HyperVBackup.Models
{
    public class BackupConfig
    {
        public string BackupDestination { get; set; } = string.Empty;

        // Backward compatibility property for existing JSON configuration files
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? BackupDrive
        {
            get => null;
            set
            {
                if (string.IsNullOrWhiteSpace(BackupDestination) && !string.IsNullOrWhiteSpace(value))
                {
                    BackupDestination = value;
                }
            }
        }

        public string SevenZipPath { get; set; } = string.Empty;
        public string RclonePath { get; set; } = string.Empty;
        public string RcloneRemote { get; set; } = string.Empty;
        public List<string> PredefinedVms { get; set; } = new List<string>();
        public bool BackupAllIfEmpty { get; set; } = true;
        public string LogDirectory { get; set; } = string.Empty;

        public string RcloneZipUrl { get; set; } = "https://downloads.rclone.org/v1.75.0/rclone-v1.75.0-windows-amd64.zip";
        public string RcloneSha256SumsUrl { get; set; } = "https://downloads.rclone.org/v1.75.0/SHA256SUMS";
        public string KnownRcloneSha256 { get; set; } = "203581f0a7baeae873f2347483a798c79e2eaf5c384a4e9d866aa374f1c89ac0";

        public string SevenZipInstallerUrl { get; set; } = "https://www.7-zip.org/a/7z2602-x64.exe";
        public string KnownSevenZipSha256 { get; set; } = "6745fa76dc2ea031596d8678f6f6b99c3c1b435b4164a63485adbbc7b8d82ef0";
    }
}
