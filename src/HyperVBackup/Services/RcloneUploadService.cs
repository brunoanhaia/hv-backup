using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace HyperVBackup.Services
{
    public interface ICloudUploadService
    {
        Task<(bool Success, string Message)> ValidateRcloneAsync(string rclonePath, CancellationToken cancellationToken = default);
        Task<(bool Success, string Message)> ValidateRemoteAsync(string rclonePath, string rcloneRemote, CancellationToken cancellationToken = default);

        Task<bool> UploadFilesAsync(
            string searchPatternBase,
            string rclonePath,
            string rcloneRemote,
            Action<string>? logCallback = null,
            Action<string>? errorCallback = null,
            CancellationToken cancellationToken = default);
    }

    public class RcloneUploadService : ICloudUploadService
    {
        private static readonly string[] LineSeparators = { "\r\n", "\r", "\n" };

        public async Task<(bool Success, string Message)> ValidateRcloneAsync(string rclonePath, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(rclonePath))
            {
                return (false, "Rclone path is not specified.");
            }

            if (!File.Exists(rclonePath))
            {
                return (false, $"Rclone executable was not found at '{rclonePath}'.");
            }

            try
            {
                var result = await ProcessRunner.RunAsync(
                    rclonePath,
                    "version",
                    cancellationToken: cancellationToken
                );

                if (result.Success && result.StandardOutput.Contains("rclone", StringComparison.OrdinalIgnoreCase))
                {
                    return (true, "Rclone binary verified successfully.");
                }

                return (false, $"Rclone verification failed (Exit code: {result.ExitCode}): {result.StandardError}");
            }
            catch (Exception ex)
            {
                return (false, $"Failed to execute Rclone version command: {ex.Message}");
            }
        }

        public async Task<(bool Success, string Message)> ValidateRemoteAsync(string rclonePath, string rcloneRemote, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(rcloneRemote))
            {
                return (false, "Rclone remote target is empty.");
            }

            var rcloneValidation = await ValidateRcloneAsync(rclonePath, cancellationToken);
            if (!rcloneValidation.Success)
            {
                return rcloneValidation;
            }

            try
            {
                // Extract remote name before colon
                int colonIndex = rcloneRemote.IndexOf(':');
                if (colonIndex <= 0)
                {
                    return (false, $"Invalid Rclone remote format: '{rcloneRemote}'. Expected 'remoteName:path'.");
                }

                string remoteName = rcloneRemote.Substring(0, colonIndex + 1); // e.g. "onedrive-backup:"

                // 1. Verify remote exists in configured remotes
                var listResult = await ProcessRunner.RunAsync(
                    rclonePath,
                    "listremotes",
                    cancellationToken: cancellationToken
                );

                if (!listResult.Success)
                {
                    return (false, $"Failed to query Rclone remotes: {listResult.StandardError}");
                }

                var remotes = ParseRemotes(listResult.StandardOutput);

                if (!remotes.Any(r => r.Equals(remoteName, StringComparison.OrdinalIgnoreCase)))
                {
                    return (false, $"Remote '{remoteName}' is not defined in Rclone configuration. Available remotes: {string.Join(", ", remotes)}");
                }

                // 2. Test connectivity to the remote (using lsd or mkdir on target path with a short timeout)
                string safeRemote = rcloneRemote.TrimEnd('/', '\\');
                var accessResult = await ProcessRunner.RunAsync(
                    rclonePath,
                    $"mkdir \"{safeRemote}\" --timeout 15s",
                    cancellationToken: cancellationToken
                );

                if (accessResult.Success)
                {
                    return (true, $"Rclone remote '{rcloneRemote}' connected and verified successfully.");
                }

                // If mkdir returned an error, capture detailed error
                string errorMsg = !string.IsNullOrWhiteSpace(accessResult.StandardError)
                    ? accessResult.StandardError
                    : accessResult.StandardOutput;

                return (false, $"Cannot access Rclone remote '{rcloneRemote}': {errorMsg}");
            }
            catch (Exception ex)
            {
                return (false, $"Error validating Rclone remote '{rcloneRemote}': {ex.Message}");
            }
        }

        public async Task<bool> UploadFilesAsync(
            string searchPatternBase,
            string rclonePath,
            string rcloneRemote,
            Action<string>? logCallback = null,
            Action<string>? errorCallback = null,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(rclonePath) || !File.Exists(rclonePath))
            {
                throw new FileNotFoundException($"Rclone binary was not found at '{rclonePath}'.");
            }

            string? dir = Path.GetDirectoryName(searchPatternBase);
            string baseFileName = Path.GetFileName(searchPatternBase);

            if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir))
            {
                logCallback?.Invoke($"[Upload] Directory '{dir}' does not exist. No files found to upload.");
                return true;
            }

            // Find all matching archive parts (e.g., .7z.001, .7z.002, .zip, etc.)
            var matchingFiles = Directory.GetFiles(dir, $"{baseFileName}*")
                .Where(f => !f.EndsWith(".log", StringComparison.OrdinalIgnoreCase))
                .ToList();

            if (matchingFiles.Count == 0)
            {
                logCallback?.Invoke($"[Upload] No matching compressed files found for pattern: {baseFileName}* in {dir}");
                return true;
            }

            bool allSucceeded = true;

            foreach (var file in matchingFiles)
            {
                cancellationToken.ThrowIfCancellationRequested();

                logCallback?.Invoke($"-> File [{file}]");

                // Execute rclone move
                string arguments = $"move \"{file}\" \"{rcloneRemote}\" --log-level INFO";

                var result = await ProcessRunner.RunAsync(
                    rclonePath,
                    arguments,
                    onOutputLine: logCallback,
                    onErrorLine: errorCallback,
                    cancellationToken: cancellationToken
                );

                if (result.Success)
                {
                    logCallback?.Invoke("-> Upload completed successfully and local file removed.");
                }
                else
                {
                    allSucceeded = false;
                    errorCallback?.Invoke($"-> ERROR in Rclone upload for file '{file}'. Exit code: {result.ExitCode}");
                }
            }

            return allSucceeded;
        }

        internal static List<string> ParseRemotes(string output)
        {
            return output
                .Split(LineSeparators, StringSplitOptions.RemoveEmptyEntries)
                .Select(r => r.Trim())
                .ToList();
        }
    }
}
