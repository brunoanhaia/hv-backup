using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace HyperVBackup.Services
{
    public interface IPathValidationService
    {
        bool IsBackupDestinationValid(string path);
        bool IsBackupDriveValid(string drive);
        bool IsToolPathSafe(string path);
        string? GetUnsafePathReason(string path);
    }

    public class PathValidationService : IPathValidationService
    {
        private static readonly Regex DriveRegex = new(@"^[A-Za-z]:$", RegexOptions.Compiled);

        private static readonly string[] ApprovedDirectories = new[]
        {
            @"C:\Program Files\",
            @"C:\Program Files (x86)\",
            @"C:\utils\",
            @"C:\Tools\",
            @"C:\rclone\",
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
            Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData)
        };

        public bool IsBackupDestinationValid(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                return false;
            }

            string trimmed = path.Trim();

            // Drive root check (e.g. F: or F:\)
            string drivePart = trimmed.TrimEnd('\\', '/');
            if (DriveRegex.IsMatch(drivePart))
            {
                return true;
            }

            // Absolute path check
            try
            {
                if (trimmed.StartsWith(@"\\", StringComparison.OrdinalIgnoreCase))
                {
                    // Network shares are discouraged
                    return false;
                }

                if (!Path.IsPathRooted(trimmed))
                {
                    return false;
                }

                // Check for invalid path chars
                char[] invalidChars = Path.GetInvalidPathChars();
                if (trimmed.IndexOfAny(invalidChars) >= 0)
                {
                    return false;
                }

                return true;
            }
            catch
            {
                return false;
            }
        }

        public bool IsBackupDriveValid(string drive)
        {
            return IsBackupDestinationValid(drive);
        }

        public bool IsToolPathSafe(string path)
        {
            return GetUnsafePathReason(path) == null;
        }

        public string? GetUnsafePathReason(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                return "Path is empty.";
            }

            string fullPath;
            try
            {
                fullPath = Path.GetFullPath(path);
            }
            catch (Exception ex)
            {
                return $"Invalid path format: {ex.Message}";
            }

            // Check for UNC network share paths
            if (fullPath.StartsWith(@"\\", StringComparison.OrdinalIgnoreCase))
            {
                return "The executable is located on a network share (UNC path). Executing tools from network shares can be unsafe.";
            }

            // Check for temporary or user-writable non-standard directories
            string tempDir = Path.GetTempPath();
            if (fullPath.StartsWith(tempDir, StringComparison.OrdinalIgnoreCase) || fullPath.Contains(@"\Temp\", StringComparison.OrdinalIgnoreCase))
            {
                return "The executable is located in a temporary directory (%TEMP%).";
            }

            string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            if ((!string.IsNullOrEmpty(appData) && fullPath.StartsWith(appData, StringComparison.OrdinalIgnoreCase)) ||
                (!string.IsNullOrEmpty(localAppData) && fullPath.StartsWith(localAppData, StringComparison.OrdinalIgnoreCase)))
            {
                return "The executable is located in user AppData (%APPDATA% / %LOCALAPPDATA%).";
            }

            string userProfile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            if (!string.IsNullOrEmpty(userProfile))
            {
                string downloads = Path.Combine(userProfile, "Downloads");
                string desktop = Path.Combine(userProfile, "Desktop");

                if (fullPath.StartsWith(downloads, StringComparison.OrdinalIgnoreCase))
                {
                    return "The executable is located in the user Downloads folder.";
                }

                if (fullPath.StartsWith(desktop, StringComparison.OrdinalIgnoreCase))
                {
                    return "The executable is located on the user Desktop.";
                }
            }

            // Check if it matches approved safe directories
            bool inApprovedDir = ApprovedDirectories
                .Where(d => !string.IsNullOrWhiteSpace(d))
                .Any(approved => fullPath.StartsWith(approved.TrimEnd('\\') + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase));

            if (!inApprovedDir)
            {
                return "The executable is located outside recommended administrative directories (e.g. Program Files, C:\\utils, C:\\Tools).";
            }

            return null;
        }
    }
}
