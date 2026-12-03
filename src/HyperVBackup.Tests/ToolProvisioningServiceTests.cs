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
        private const string RcloneSumsUrl = "https://stub.local/SHA256SUMS";
        private const string SevenZipInstallerUrl = "https://stub.local/7z2602-x64.exe";

        private readonly TempDirectory _root = new TempDirectory();

        private string ToolsRoot => Path.Combine(_root.Path, "tools");

        public void Dispose()
        {
            _root.Dispose();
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
            string existing = Path.Combine(ToolsRoot, "rclone", "rclone.exe");
            CreateExistingTool(existing);
            var stubConfig = new StubConfigService(new BackupConfig());
            using var httpClient = new HttpClient(new StubHttpMessageHandler(_ => throw new InvalidOperationException("no HTTP call expected")));
            var service = new ToolProvisioningService(stubConfig, httpClient, ToolsRoot);

            string result = await service.EnsureRcloneAsync();

            Assert.Equal(existing, result);
            Assert.False(stubConfig.LoadConfigCalled);
        }

        [Fact]
        public async Task EnsureRcloneAsync_DownloadsVerifiesAndExtracts_WhenManifestContainsComputedHash()
        {
            byte[] rcloneBinary = { 0x01, 0x02, 0x03 };
            byte[] zipBytes = CreateZipBytes(("rclone-v1.75.0-windows-amd64/rclone.exe", rcloneBinary));
            string zipHash = Sha256Hex(zipBytes);
            var handler = new StubHttpMessageHandler(request =>
                request.RequestUri!.AbsolutePath.EndsWith("SHA256SUMS", StringComparison.OrdinalIgnoreCase)
                    ? new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent($"{zipHash}  rclone-v1.75.0-windows-amd64.zip") }
                    : new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(zipBytes) });
            var stubConfig = new StubConfigService(new BackupConfig
            {
                RcloneZipUrl = RcloneZipUrl,
                RcloneSha256SumsUrl = RcloneSumsUrl
            });
            using var httpClient = new HttpClient(handler);
            var service = new ToolProvisioningService(stubConfig, httpClient, ToolsRoot);
            var logs = new List<string>();

            string result = await service.EnsureRcloneAsync(logs.Add);

            Assert.Equal(Path.Combine(ToolsRoot, "rclone", "rclone.exe"), result);
            Assert.True(File.Exists(result));
            Assert.Equal(rcloneBinary, await File.ReadAllBytesAsync(result));
            Assert.False(File.Exists(Path.Combine(ToolsRoot, "rclone", "rclone_download.zip")));
            Assert.Contains(logs, line => line.Contains("SHA-256 verified successfully via official SHA256SUMS manifest", StringComparison.OrdinalIgnoreCase));
            Assert.Equal(2, handler.Requests.Count);
        }

        [Fact]
        public async Task EnsureRcloneAsync_Throws_WhenHashMatchesNeitherPinNorManifest()
        {
            byte[] zipBytes = CreateZipBytes(("rclone-v1.75.0-windows-amd64/rclone.exe", new byte[] { 0x04 }));
            var handler = new StubHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("0000000000000000000000000000000000000000000000000000000000000000  unrelated.zip")
            });
            var stubConfig = new StubConfigService(new BackupConfig
            {
                RcloneZipUrl = RcloneZipUrl,
                RcloneSha256SumsUrl = RcloneSumsUrl
            });
            using var httpClient = new HttpClient(handler);
            var service = new ToolProvisioningService(stubConfig, httpClient, ToolsRoot);

            var exception = await Assert.ThrowsAsync<InvalidOperationException>(
                () => service.EnsureRcloneAsync());

            Assert.Contains("SHA-256 verification failed for Rclone", exception.Message);
            Assert.Contains(PinnedToolChecksums.RcloneSha256, exception.Message);
            Assert.False(File.Exists(Path.Combine(ToolsRoot, "rclone", "rclone_download.zip")));
        }

        [Fact]
        public async Task EnsureRcloneAsync_Throws_WhenManifestEndpointIsUnreachable()
        {
            byte[] zipBytes = CreateZipBytes(("rclone-v1.75.0-windows-amd64/rclone.exe", new byte[] { 0x05 }));
            var handler = new StubHttpMessageHandler(request =>
                request.RequestUri!.AbsolutePath.EndsWith("SHA256SUMS", StringComparison.OrdinalIgnoreCase)
                    ? throw new HttpRequestException("stub network failure")
                    : new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(zipBytes) });
            var stubConfig = new StubConfigService(new BackupConfig
            {
                RcloneZipUrl = RcloneZipUrl,
                RcloneSha256SumsUrl = RcloneSumsUrl
            });
            using var httpClient = new HttpClient(handler);
            var service = new ToolProvisioningService(stubConfig, httpClient, ToolsRoot);
            var logs = new List<string>();

            var exception = await Assert.ThrowsAsync<InvalidOperationException>(
                () => service.EnsureRcloneAsync(logs.Add));

            Assert.Contains("SHA-256 verification failed for Rclone", exception.Message);
            Assert.Contains(logs, line => line.Contains("stub network failure", StringComparison.OrdinalIgnoreCase));
        }

        [Fact]
        public async Task EnsureRcloneAsync_Throws_WhenArchiveDoesNotContainRcloneExe()
        {
            byte[] zipBytes = CreateZipBytes(("rclone-v1.75.0-windows-amd64/README.txt", new byte[] { 0x06 }));
            string zipHash = Sha256Hex(zipBytes);
            var handler = new StubHttpMessageHandler(request =>
                request.RequestUri!.AbsolutePath.EndsWith("SHA256SUMS", StringComparison.OrdinalIgnoreCase)
                    ? new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent($"{zipHash}  rclone-v1.75.0-windows-amd64.zip") }
                    : new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(zipBytes) });
            var stubConfig = new StubConfigService(new BackupConfig
            {
                RcloneZipUrl = RcloneZipUrl,
                RcloneSha256SumsUrl = RcloneSumsUrl
            });
            using var httpClient = new HttpClient(handler);
            var service = new ToolProvisioningService(stubConfig, httpClient, ToolsRoot);

            var exception = await Assert.ThrowsAsync<FileNotFoundException>(
                () => service.EnsureRcloneAsync());

            Assert.Contains("rclone.exe was not found inside the downloaded archive", exception.Message);
        }

        [Fact]
        public async Task EnsureSevenZipAsync_ReturnsExistingPath_WithoutNetworkOrConfigAccess()
        {
            string existing = Path.Combine(ToolsRoot, "7z", "7z.exe");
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
            Assert.False(File.Exists(Path.Combine(ToolsRoot, "7z", "7z_installer.exe")));
            Assert.Single(handler.Requests);
            Assert.Equal(SevenZipInstallerUrl, handler.Requests[0].RequestUri!.ToString());
        }

        [Fact]
        public void PublicConstructor_DefaultsToolsRootToProgramData()
        {
            var stubConfig = new StubConfigService(new BackupConfig());

            var service = new ToolProvisioningService(stubConfig);

            Assert.EndsWith(
                Path.Combine("Orih Tech", "HyperVBackup", "tools"),
                service.ToolsRootDirectory);
        }
    }
}
