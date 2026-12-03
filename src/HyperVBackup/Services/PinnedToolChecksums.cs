using System;

namespace HyperVBackup.Services
{
    /// <summary>
    /// Compile-time pinned SHA-256 checksums for the externally provisioned tools.
    /// These values are supply-chain integrity anchors: they MUST stay as code constants
    /// and never be exposed through user-editable configuration (e.g. config.json),
    /// otherwise a local editor could repoint the download URL and register the matching
    /// hash, silently defeating the integrity verification. The Rclone SHA256SUMS manifest
    /// URL is pinned for the same reason: the manifest authorizes hashes, so allowing it
    /// to be user-editable would reintroduce the same weakness.
    /// </summary>
    public static class PinnedToolChecksums
    {
        // Official Rclone v1.75.0 windows-amd64 zip
        public const string RcloneSha256 = "203581f0a7baeae873f2347483a798c79e2eaf5c384a4e9d866aa374f1c89ac0";

        // Official 7-Zip v26.02 x64 installer
        public const string SevenZipSha256 = "6745fa76dc2ea031596d8678f6f6b99c3c1b435b4164a63485adbbc7b8d82ef0";

        // Official Rclone SHA256SUMS manifest, used as a fallback when the pinned zip
        // hash does not match (e.g. a newer Rclone release URL set in BackupConfig).
        public const string RcloneSha256SumsUrl = "https://downloads.rclone.org/v1.75.0/SHA256SUMS";
    }
}
