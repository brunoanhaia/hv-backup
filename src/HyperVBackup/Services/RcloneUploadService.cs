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
                if (cancellationToken.IsCancellationRequested)
                {
                    break;
                }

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
    }
}
