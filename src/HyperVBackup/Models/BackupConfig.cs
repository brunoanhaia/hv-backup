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

        // Download endpoints are configurable; the expected SHA-256 checksums are NOT,
        // they are pinned as compile-time constants in PinnedToolChecksums to keep the
        // integrity verification tamper-resistant.
        public string RcloneZipUrl { get; set; } = "https://downloads.rclone.org/v1.75.0/rclone-v1.75.0-windows-amd64.zip";
        public string RcloneSha256SumsUrl { get; set; } = "https://downloads.rclone.org/v1.75.0/SHA256SUMS";
        public string SevenZipInstallerUrl { get; set; } = "https://www.7-zip.org/a/7z2602-x64.exe";
    }
}
