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
        public string ToolsRootDirectory { get; }

        public ToolProvisioningService(IConfigService configService)
            : this(configService, new HttpClient { Timeout = TimeSpan.FromMinutes(5) }, null)
        {
        }

        internal ToolProvisioningService(IConfigService configService, HttpClient httpClient, string? toolsRootDirectory)
        {
            _configService = configService;
            _httpClient = httpClient;
            string programData = Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData);
            ToolsRootDirectory = toolsRootDirectory ?? Path.Combine(programData, "Orih Tech", "HyperVBackup", "tools");
        }

        public async Task<string> EnsureRcloneAsync(Action<string>? logCallback = null, CancellationToken cancellationToken = default)
        {
            string rcloneDir = Path.Combine(ToolsRootDirectory, "rclone");
            string rcloneExe = Path.Combine(rcloneDir, "rclone.exe");

            if (File.Exists(rcloneExe))
            {
                logCallback?.Invoke($"Rclone already exists in ProgramData tools at '{rcloneExe}'.");
                return rcloneExe;
            }

            Directory.CreateDirectory(rcloneDir);
            string tempZip = Path.Combine(rcloneDir, "rclone_download.zip");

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

                // 3. Verify against pinned SHA-256 or dynamic SHA256SUMS from Rclone official release
                bool verified = false;
                if (computedHash.Equals(PinnedToolChecksums.RcloneSha256, StringComparison.OrdinalIgnoreCase))
                {
                    verified = true;
                    logCallback?.Invoke("SHA-256 verified successfully against official published checksum.");
                }
                else
                {
                    try
                    {
                        string sumsContent = await _httpClient.GetStringAsync(PinnedToolChecksums.RcloneSha256SumsUrl, cancellationToken);
                        if (sumsContent.Contains(computedHash, StringComparison.OrdinalIgnoreCase))
                        {
                            verified = true;
                            logCallback?.Invoke("SHA-256 verified successfully via official SHA256SUMS manifest.");
                        }
                    }
                    catch (Exception ex)
                    {
                        logCallback?.Invoke($"Note: Could not reach SHA256SUMS endpoint ({ex.Message}).");
                    }
                }

                if (!verified)
                {
                    throw new InvalidOperationException($"SHA-256 verification failed for Rclone! Expected {PinnedToolChecksums.RcloneSha256}, got {computedHash}. The downloaded file will be deleted.");
                }

                // 4. Extract rclone.exe from zip
                logCallback?.Invoke($"Extracting rclone.exe to '{rcloneDir}'...");
                using (var archive = ZipFile.OpenRead(tempZip))
                {
                    var rcloneEntry = archive.Entries.FirstOrDefault(e => e.Name.Equals("rclone.exe", StringComparison.OrdinalIgnoreCase));
                    if (rcloneEntry == null)
                    {
                        throw new FileNotFoundException("rclone.exe was not found inside the downloaded archive.");
                    }

                    rcloneEntry.ExtractToFile(rcloneExe, overwrite: true);
                }

                logCallback?.Invoke($"Rclone setup successfully completed: '{rcloneExe}'");
                return rcloneExe;
            }
            finally
            {
                try
                {
                    if (File.Exists(tempZip))
                    {
                        File.Delete(tempZip);
                    }
                }
                catch
                {
                    // Ignore temp file cleanup error
                }
            }
        }

        public async Task<string> EnsureSevenZipAsync(Action<string>? logCallback = null, CancellationToken cancellationToken = default)
        {
            string sevenZipDir = Path.Combine(ToolsRootDirectory, "7z");
            string sevenZipExe = Path.Combine(sevenZipDir, "7z.exe");

            if (File.Exists(sevenZipExe))
            {
                logCallback?.Invoke($"7-Zip already exists in ProgramData tools at '{sevenZipExe}'.");
                return sevenZipExe;
            }

            Directory.CreateDirectory(sevenZipDir);
            string tempInstaller = Path.Combine(sevenZipDir, "7z_installer.exe");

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
                try
                {
                    if (File.Exists(tempInstaller))
                    {
                        File.Delete(tempInstaller);
                    }
                }
                catch
                {
                    // Ignore temp file cleanup error
                }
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
