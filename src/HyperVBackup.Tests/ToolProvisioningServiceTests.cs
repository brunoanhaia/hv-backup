using System.IO;
using System.IO.Compression;
using System.Net;
using HyperVBackup.Models;
using HyperVBackup.Services;

namespace HyperVBackup.Tests
{
    public class ToolProvisioningServiceTests : IDisposable
    {
        private const string RcloneZipUrl = "https://stub.local/rclone-v1.75.0-windows-amd64.zip";
        private const string SevenZipInstallerUrl = "https://stub.local/7z2602-x64.exe";

        private readonly TempDirectory _root = new TempDirectory();

        private string ToolsRoot => Path.Join(_root.Path, "tools");

        public void Dispose()
        {
            _root.Dispose();
            GC.SuppressFinalize(this);
        }

        private static byte[] CreateZipBytes(params (string EntryName, byte[] Content)[] entries)
        {
            using var stream = new MemoryStream();
            using (var archive = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true))
            {
                foreach (var (entryName, content) in entries)
                {
                    ZipArchiveEntry entry = archive.CreateEntry(entryName);
                    using var entryStream = entry.Open();
                    entryStream.Write(content, 0, content.Length);
                }
            }

            return stream.ToArray();
        }

        private static string Sha256Hex(byte[] bytes)
        {
            return Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(bytes)).ToLowerInvariant();
        }

        private static void CreateExistingTool(string path)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, "stub binary");
        }

        [Fact]
        public async Task EnsureRcloneAsync_ReturnsExistingPath_WithoutNetworkOrConfigAccess()
        {
            string existing = Path.Join(ToolsRoot, "rclone", "rclone.exe");
            CreateExistingTool(existing);
            var stubConfig = new StubConfigService(new BackupConfig());
            using var httpClient = new HttpClient(new StubHttpMessageHandler(_ => throw new InvalidOperationException("no HTTP call expected")));
            var service = new ToolProvisioningService(stubConfig, httpClient, ToolsRoot);

            string result = await service.EnsureRcloneAsync();

            Assert.Equal(existing, result);
            Assert.False(stubConfig.LoadConfigCalled);
        }

        [Fact]
        public async Task EnsureRcloneAsync_DownloadsVerifiesPinnedHashAndExtracts()
        {
            byte[] rcloneBinary = { 0x01, 0x02, 0x03 };
            byte[] zipBytes = CreateZipBytes(("rclone-v1.75.0-windows-amd64/rclone.exe", rcloneBinary));
            var handler = new StubHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new ByteArrayContent(zipBytes)
            });
            var stubConfig = new StubConfigService(new BackupConfig
            {
                RcloneZipUrl = RcloneZipUrl
            });
            using var httpClient = new HttpClient(handler);
            // The internal constructor accepts the expected hash so the success path can be
            // exercised with a fabricated archive; the public constructor always uses the
            // compile-time pin.
            var service = new ToolProvisioningService(stubConfig, httpClient, ToolsRoot, Sha256Hex(zipBytes));
            var logs = new List<string>();

            string result = await service.EnsureRcloneAsync(logs.Add);

            Assert.Equal(Path.Join(ToolsRoot, "rclone", "rclone.exe"), result);
            Assert.True(File.Exists(result));
            Assert.Equal(rcloneBinary, await File.ReadAllBytesAsync(result));
            Assert.False(File.Exists(Path.Join(ToolsRoot, "rclone", "rclone_download.zip")));
            Assert.False(File.Exists(Path.Join(ToolsRoot, "rclone", "rclone.exe.staging")));
            Assert.Contains(logs, line => line.Contains("SHA-256 verified successfully", StringComparison.OrdinalIgnoreCase));
            Assert.Single(handler.Requests);
            Assert.Equal(RcloneZipUrl, handler.Requests[0].RequestUri!.ToString());
        }

        [Fact]
        public async Task EnsureRcloneAsync_Throws_WhenDownloadedHashDoesNotMatchPinnedChecksum()
        {
            byte[] zipBytes = CreateZipBytes(("rclone-v1.75.0-windows-amd64/rclone.exe", new byte[] { 0x04 }));
            var handler = new StubHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new ByteArrayContent(zipBytes)
            });
            var stubConfig = new StubConfigService(new BackupConfig
            {
                RcloneZipUrl = RcloneZipUrl
            });
            using var httpClient = new HttpClient(handler);
            var service = new ToolProvisioningService(stubConfig, httpClient, ToolsRoot);

            var exception = await Assert.ThrowsAsync<InvalidOperationException>(
                () => service.EnsureRcloneAsync());

            Assert.Contains("SHA-256 verification failed for Rclone", exception.Message);
            Assert.Contains(PinnedToolChecksums.RcloneSha256, exception.Message);
            Assert.False(File.Exists(Path.Join(ToolsRoot, "rclone", "rclone_download.zip")));
            Assert.Single(handler.Requests);
        }

        [Fact]
        public async Task EnsureRcloneAsync_Throws_AndRemovesStagingFile_WhenPublishingFails()
        {
            byte[] rcloneBinary = { 0x10, 0x11 };
            byte[] zipBytes = CreateZipBytes(("rclone-v1.75.0-windows-amd64/rclone.exe", rcloneBinary));
            var handler = new StubHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new ByteArrayContent(zipBytes)
            });
            var stubConfig = new StubConfigService(new BackupConfig
            {
                RcloneZipUrl = RcloneZipUrl
            });
            using var httpClient = new HttpClient(handler);
            var service = new ToolProvisioningService(stubConfig, httpClient, ToolsRoot, Sha256Hex(zipBytes));

            // Occupy the publish path with a directory so the staged file cannot be moved.
            Directory.CreateDirectory(Path.Join(ToolsRoot, "rclone", "rclone.exe"));

            await Assert.ThrowsAnyAsync<UnauthorizedAccessException>(() => service.EnsureRcloneAsync());

            Assert.False(File.Exists(Path.Join(ToolsRoot, "rclone", "rclone.exe.staging")));
            Assert.True(Directory.Exists(Path.Join(ToolsRoot, "rclone", "rclone.exe")));
        }

        [Fact]
        public async Task EnsureRcloneAsync_Throws_WhenArchiveDoesNotContainRcloneExe()
        {
            byte[] zipBytes = CreateZipBytes(("rclone-v1.75.0-windows-amd64/README.txt", new byte[] { 0x06 }));
            var handler = new StubHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new ByteArrayContent(zipBytes)
            });
            var stubConfig = new StubConfigService(new BackupConfig
            {
                RcloneZipUrl = RcloneZipUrl
            });
            using var httpClient = new HttpClient(handler);
            var service = new ToolProvisioningService(stubConfig, httpClient, ToolsRoot, Sha256Hex(zipBytes));

            var exception = await Assert.ThrowsAsync<FileNotFoundException>(
                () => service.EnsureRcloneAsync());

            Assert.Contains("rclone.exe was not found inside the downloaded archive", exception.Message);
            Assert.False(File.Exists(Path.Join(ToolsRoot, "rclone", "rclone.exe")));
            Assert.False(File.Exists(Path.Join(ToolsRoot, "rclone", "rclone.exe.staging")));
        }

        [Fact]
        public async Task EnsureSevenZipAsync_ReturnsExistingPath_WithoutNetworkOrConfigAccess()
        {
            string existing = Path.Join(ToolsRoot, "7z", "7z.exe");
            CreateExistingTool(existing);
            var stubConfig = new StubConfigService(new BackupConfig());
            using var httpClient = new HttpClient(new StubHttpMessageHandler(_ => throw new InvalidOperationException("no HTTP call expected")));
            var service = new ToolProvisioningService(stubConfig, httpClient, ToolsRoot);

            string result = await service.EnsureSevenZipAsync();

            Assert.Equal(existing, result);
            Assert.False(stubConfig.LoadConfigCalled);
        }

        [Fact]
        public async Task EnsureSevenZipAsync_Throws_WhenDownloadedHashDoesNotMatchPinnedChecksum()
        {
            byte[] installerBytes = { 0x07, 0x08, 0x09 };
            var handler = new StubHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new ByteArrayContent(installerBytes)
            });
            var stubConfig = new StubConfigService(new BackupConfig { SevenZipInstallerUrl = SevenZipInstallerUrl });
            using var httpClient = new HttpClient(handler);
            var service = new ToolProvisioningService(stubConfig, httpClient, ToolsRoot);

            var exception = await Assert.ThrowsAsync<InvalidOperationException>(
                () => service.EnsureSevenZipAsync());

            Assert.Contains("SHA-256 verification failed for 7-Zip", exception.Message);
            Assert.Contains(PinnedToolChecksums.SevenZipSha256, exception.Message);
            Assert.False(File.Exists(Path.Join(ToolsRoot, "7z", "7z_installer.exe")));
            Assert.Single(handler.Requests);
            Assert.Equal(SevenZipInstallerUrl, handler.Requests[0].RequestUri!.ToString());
        }

        [Fact]
        public void PublicConstructor_DefaultsToolsRootToProgramData()
        {
            var stubConfig = new StubConfigService(new BackupConfig());

            var service = new ToolProvisioningService(stubConfig);

            Assert.EndsWith(
                Path.Join("Orih Tech", "HyperVBackup", "tools"),
                service.ToolsRootDirectory);
        }

        [Fact]
        public void TryDeleteFile_DeletesExistingFile()
        {
            string path = Path.Join(_root.Path, "temp-file.txt");
            File.WriteAllText(path, "data");

            ToolProvisioningService.TryDeleteFile(path);

            Assert.False(File.Exists(path));
        }

        [Fact]
        public void TryDeleteFile_DoesNotThrow_WhenFileIsMissing()
        {
            string path = Path.Join(_root.Path, "missing.txt");

            ToolProvisioningService.TryDeleteFile(path);

            Assert.False(File.Exists(path));
        }

        [Fact]
        public void TryDeleteFile_DoesNotThrow_WhenFileIsLocked()
        {
            string path = Path.Join(_root.Path, "locked.txt");
            File.WriteAllText(path, "data");

            using (new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
            {
                ToolProvisioningService.TryDeleteFile(path);
            }

            Assert.True(File.Exists(path));
        }
    }
}
