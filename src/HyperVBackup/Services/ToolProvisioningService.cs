using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace HyperVBackup.Services
{
    public interface IToolProvisioningService
    {
        string ToolsRootDirectory { get; }
        Task<string> EnsureRcloneAsync(Action<string>? logCallback = null, CancellationToken cancellationToken = default);
        Task<string> EnsureSevenZipAsync(Action<string>? logCallback = null, CancellationToken cancellationToken = default);
    }

    public class ToolProvisioningService : IToolProvisioningService
    {
        private readonly HttpClient _httpClient;
        private readonly IConfigService _configService;
        private readonly string _rcloneSha256;
        public string ToolsRootDirectory { get; }

        public ToolProvisioningService(IConfigService configService)
            : this(configService, new HttpClient { Timeout = TimeSpan.FromMinutes(5) }, null, null)
        {
        }

        internal ToolProvisioningService(
            IConfigService configService,
            HttpClient httpClient,
            string? toolsRootDirectory,
            string? rcloneSha256 = null)
        {
            _configService = configService;
            _httpClient = httpClient;
            _rcloneSha256 = rcloneSha256 ?? PinnedToolChecksums.RcloneSha256;
            string programData = Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData);
            ToolsRootDirectory = toolsRootDirectory ?? Path.Join(programData, "Orih Tech", "HyperVBackup", "tools");
        }

        public async Task<string> EnsureRcloneAsync(Action<string>? logCallback = null, CancellationToken cancellationToken = default)
        {
            string rcloneDir = Path.Join(ToolsRootDirectory, "rclone");
            string rcloneExe = Path.Join(rcloneDir, "rclone.exe");

            if (File.Exists(rcloneExe))
            {
                logCallback?.Invoke($"Rclone already exists in ProgramData tools at '{rcloneExe}'.");
                return rcloneExe;
            }

            Directory.CreateDirectory(rcloneDir);
            string tempZip = Path.Join(rcloneDir, "rclone_download.zip");

            var config = _configService.LoadConfig();

            try
            {
                logCallback?.Invoke($"Downloading official Rclone from {config.RcloneZipUrl}...");
                
                // 1. Download Zip
                using (var response = await _httpClient.GetAsync(config.RcloneZipUrl, HttpCompletionOption.ResponseHeadersRead, cancellationToken))
                {
                    response.EnsureSuccessStatusCode();
                    await using var fs = new FileStream(tempZip, FileMode.Create, FileAccess.Write, FileShare.None);
                    await response.Content.CopyToAsync(fs, cancellationToken);
                }

                logCallback?.Invoke("Download complete. Verifying SHA-256 integrity...");

                // 2. Compute SHA-256 of downloaded zip
                string computedHash = await ComputeSha256Async(tempZip, cancellationToken);
                logCallback?.Invoke($"Computed SHA-256: {computedHash}");

                // 3. Verify against the pinned SHA-256, the single source of trust.
                // There is deliberately no manifest fallback: a configurable manifest
                // authorizes hashes, so trusting it would let a crafted config.json
                // approve an arbitrary archive.
                if (!computedHash.Equals(_rcloneSha256, StringComparison.OrdinalIgnoreCase))
                {
                    throw new InvalidOperationException($"SHA-256 verification failed for Rclone! Expected {_rcloneSha256}, got {computedHash}. The downloaded file will be deleted.");
                }
                logCallback?.Invoke("SHA-256 verified successfully against official published checksum.");

                // 4. Extract rclone.exe to a staging file and publish it only after a
                // successful extraction, so a cancelled or partial extraction never
                // leaves a truncated rclone.exe that the early-exit check would trust.
                logCallback?.Invoke($"Extracting rclone.exe to '{rcloneDir}'...");
                string stagedRcloneExe = Path.Join(rcloneDir, "rclone.exe.staging");
                try
                {
                    using (var archive = await ZipFile.OpenReadAsync(tempZip, cancellationToken))
                    {
                        var rcloneEntry = archive.Entries.FirstOrDefault(e => e.Name.Equals("rclone.exe", StringComparison.OrdinalIgnoreCase));
                        if (rcloneEntry == null)
                        {
                            throw new FileNotFoundException("rclone.exe was not found inside the downloaded archive.");
                        }

                        await rcloneEntry.ExtractToFileAsync(stagedRcloneExe, overwrite: true, cancellationToken);
                    }

                    cancellationToken.ThrowIfCancellationRequested();
                    File.Move(stagedRcloneExe, rcloneExe, overwrite: true);
                }
                finally
                {
                    TryDeleteFile(stagedRcloneExe);
                }

                logCallback?.Invoke($"Rclone setup successfully completed: '{rcloneExe}'");
                return rcloneExe;
            }
            finally
            {
                TryDeleteFile(tempZip);
            }
        }

        public async Task<string> EnsureSevenZipAsync(Action<string>? logCallback = null, CancellationToken cancellationToken = default)
        {
            string sevenZipDir = Path.Join(ToolsRootDirectory, "7z");
            string sevenZipExe = Path.Join(sevenZipDir, "7z.exe");

            if (File.Exists(sevenZipExe))
            {
                logCallback?.Invoke($"7-Zip already exists in ProgramData tools at '{sevenZipExe}'.");
                return sevenZipExe;
            }

            Directory.CreateDirectory(sevenZipDir);
            string tempInstaller = Path.Join(sevenZipDir, "7z_installer.exe");

            var config = _configService.LoadConfig();

            try
            {
                logCallback?.Invoke($"Downloading official 7-Zip from {config.SevenZipInstallerUrl}...");

                // 1. Download official 7-Zip installer
                using (var response = await _httpClient.GetAsync(config.SevenZipInstallerUrl, HttpCompletionOption.ResponseHeadersRead, cancellationToken))
                {
                    response.EnsureSuccessStatusCode();
                    await using var fs = new FileStream(tempInstaller, FileMode.Create, FileAccess.Write, FileShare.None);
                    await response.Content.CopyToAsync(fs, cancellationToken);
                }

                logCallback?.Invoke("Download complete. Verifying SHA-256 integrity...");

                // 2. Compute SHA-256 of downloaded installer
                string computedHash = await ComputeSha256Async(tempInstaller, cancellationToken);
                logCallback?.Invoke($"Computed SHA-256: {computedHash}");

                // 3. Validate SHA-256 against the pinned official 7-Zip release checksum
                if (!computedHash.Equals(PinnedToolChecksums.SevenZipSha256, StringComparison.OrdinalIgnoreCase))
                {
                    throw new InvalidOperationException($"SHA-256 verification failed for 7-Zip! Expected {PinnedToolChecksums.SevenZipSha256}, got {computedHash}. The downloaded file will be deleted.");
                }
                logCallback?.Invoke("SHA-256 verified successfully against official 7-Zip release checksum.");

                // 4. Extract / install 7-Zip silently into tools/7z/ directory
                logCallback?.Invoke($"Extracting 7-Zip into '{sevenZipDir}'...");
                var result = await ProcessRunner.RunAsync(
                    tempInstaller,
                    $"/S /D=\"{sevenZipDir}\"",
                    cancellationToken: cancellationToken
                );

                if (File.Exists(sevenZipExe))
                {
                    logCallback?.Invoke($"7-Zip setup successfully completed: '{sevenZipExe}'");
                    return sevenZipExe;
                }

                throw new InvalidOperationException($"7-Zip extraction completed but 7z.exe was not found in '{sevenZipDir}'. Installer exit code: {result.ExitCode}");
            }
            finally
            {
                TryDeleteFile(tempInstaller);
            }
        }

        internal static void TryDeleteFile(string path)
        {
            try
            {
                if (File.Exists(path))
                {
                    File.Delete(path);
                }
            }
            catch
            {
                // Best-effort cleanup: never mask the original failure.
            }
        }

        private static async Task<string> ComputeSha256Async(string filePath, CancellationToken cancellationToken)
        {
            using var sha256 = SHA256.Create();
            await using var stream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read);
            byte[] hash = await sha256.ComputeHashAsync(stream, cancellationToken);

            var sb = new StringBuilder(hash.Length * 2);
            foreach (byte b in hash)
            {
                sb.Append(b.ToString("x2"));
            }
            return sb.ToString();
        }
    }
}
