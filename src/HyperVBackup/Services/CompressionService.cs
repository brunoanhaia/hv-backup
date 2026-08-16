using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace HyperVBackup.Services
{
    public interface ICompressionService
    {
        Task<(bool Success, string Message)> ValidateSevenZipAsync(string sevenZipPath, CancellationToken cancellationToken = default);

        Task<bool> CompressAsync(
            string sourcePath,
            string outputArchiveBaseName,
            string? sevenZipPath,
            Action<string>? logCallback = null,
            Action<string>? errorCallback = null,
            CancellationToken cancellationToken = default);
    }

    public class CompressionService : ICompressionService
    {
        public async Task<(bool Success, string Message)> ValidateSevenZipAsync(string sevenZipPath, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(sevenZipPath))
            {
                return (false, "7-Zip path is not specified.");
            }

            if (!File.Exists(sevenZipPath))
            {
                return (false, $"7-Zip executable was not found at '{sevenZipPath}'.");
            }

            try
            {
                // Run '7z.exe' with 'i' to verify format support and responsiveness
                var result = await ProcessRunner.RunAsync(
                    sevenZipPath,
                    "i",
                    cancellationToken: cancellationToken
                );

                string combined = (result.StandardOutput + " " + result.StandardError).ToLowerInvariant();
                if (result.ExitCode == 0 || combined.Contains("7-zip") || combined.Contains("peazip") || combined.Contains("p7zip"))
                {
                    return (true, "7-Zip executable verified successfully.");
                }

                return (false, $"7-Zip returned unexpected output (Exit code: {result.ExitCode}): {result.StandardError}");
            }
            catch (Exception ex)
            {
                return (false, $"Failed to execute 7-Zip test command: {ex.Message}");
            }
        }

        public async Task<bool> CompressAsync(
            string sourcePath,
            string outputArchiveBaseName,
            string? sevenZipPath,
            Action<string>? logCallback = null,
            Action<string>? errorCallback = null,
            CancellationToken cancellationToken = default)
        {
            // Ensure target directory exists
            string? targetDir = Path.GetDirectoryName(outputArchiveBaseName);
            if (!string.IsNullOrWhiteSpace(targetDir) && !Directory.Exists(targetDir))
            {
                Directory.CreateDirectory(targetDir);
            }

            if (!string.IsNullOrWhiteSpace(sevenZipPath) && File.Exists(sevenZipPath))
            {
                // Exact parameters from original backup script:
                // 7z a -t7z -m0=LZMA2 -mmt=4 -mmemuse=p30 -mx5 -md=32m -mfb=32 -ms=4g -mqs=on -sccUTF-8 -bb0 -bse0 -bsp2 -v4G <OutputFile> "<VMExportPath>"
                string arguments = $"a -t7z -m0=LZMA2 -mmt=4 -mmemuse=p30 -mx5 -md=32m -mfb=32 -ms=4g -mqs=on -sccUTF-8 -bb0 -bse0 -bsp2 -v4G \"{outputArchiveBaseName}\" \"{sourcePath}\"";
                
                var result = await ProcessRunner.RunAsync(
                    sevenZipPath,
                    arguments,
                    onOutputLine: logCallback,
                    onErrorLine: errorCallback,
                    cancellationToken: cancellationToken
                );

                return result.Success;
            }
            else
            {
                // Fallback to PowerShell Compress-Archive
                string destinationZip = outputArchiveBaseName.EndsWith(".zip", StringComparison.OrdinalIgnoreCase) 
                    ? outputArchiveBaseName 
                    : outputArchiveBaseName + ".zip";

                string safeSource = sourcePath.Replace("'", "''");
                string safeDest = destinationZip.Replace("'", "''");

                string script = $"Compress-Archive -Path '{safeSource}' -DestinationPath '{safeDest}' -Force";
                var result = await ProcessRunner.RunAsync(
                    "powershell.exe",
                    $"-NoProfile -NonInteractive -ExecutionPolicy Bypass -Command \"{script}\"",
                    onOutputLine: logCallback,
                    onErrorLine: errorCallback,
                    cancellationToken: cancellationToken
                );

                return result.Success;
            }
        }
    }
}
