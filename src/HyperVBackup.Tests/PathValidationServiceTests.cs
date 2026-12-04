using System.IO;
using HyperVBackup.Services;

namespace HyperVBackup.Tests
{
    public class PathValidationServiceTests
    {
        private readonly PathValidationService _service = new();

        [Fact]
        public void GetUnsafePathReason_ReturnsReason_ForEmptyPath()
        {
            Assert.Equal("Path is empty.", _service.GetUnsafePathReason(" "));
        }

        [Fact]
        public void GetUnsafePathReason_ReturnsReason_ForUncPath()
        {
            string? reason = _service.GetUnsafePathReason(@"\\server\share\tool.exe");

            Assert.NotNull(reason);
            Assert.Contains("network share", reason);
        }

        [Fact]
        public void GetUnsafePathReason_ReturnsReason_ForTempDirectory()
        {
            string toolPath = Path.Join(Path.GetTempPath(), "tool.exe");

            string? reason = _service.GetUnsafePathReason(toolPath);

            Assert.NotNull(reason);
            Assert.Contains("temporary directory", reason);
        }

        [Fact]
        public void GetUnsafePathReason_ReturnsReason_ForAppData()
        {
            string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            string toolPath = Path.Join(appData, "tool.exe");

            string? reason = _service.GetUnsafePathReason(toolPath);

            Assert.NotNull(reason);
            Assert.Contains("AppData", reason);
        }

        [Fact]
        public void GetUnsafePathReason_ReturnsReason_ForDownloads()
        {
            string userProfile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            string toolPath = Path.Join(userProfile, "Downloads", "tool.exe");

            string? reason = _service.GetUnsafePathReason(toolPath);

            Assert.NotNull(reason);
            Assert.Contains("Downloads", reason);
        }

        [Fact]
        public void GetUnsafePathReason_ReturnsReason_ForDesktop()
        {
            string userProfile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            string toolPath = Path.Join(userProfile, "Desktop", "tool.exe");

            string? reason = _service.GetUnsafePathReason(toolPath);

            Assert.NotNull(reason);
            Assert.Contains("Desktop", reason);
        }

        [Fact]
        public void GetUnsafePathReason_ReturnsNull_ForProgramFilesPath()
        {
            string programFiles = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
            string toolPath = Path.Join(programFiles, "HyperVBackup", "7z.exe");

            Assert.Null(_service.GetUnsafePathReason(toolPath));
        }

        [Fact]
        public void GetUnsafePathReason_ReturnsReason_ForUnapprovedDirectory()
        {
            string? reason = _service.GetUnsafePathReason("C:\\SomeOtherPlace\\tool.exe");

            Assert.NotNull(reason);
            Assert.Contains("approved directories", reason);
        }

        [Fact]
        public void IsToolPathSafe_IsConsistentWithReason()
        {
            string programFiles = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
            string approved = Path.Join(programFiles, "HyperVBackup", "rclone.exe");

            Assert.True(_service.IsToolPathSafe(approved));
            Assert.False(_service.IsToolPathSafe(@"\\server\share\tool.exe"));
        }

        [Theory]
        [InlineData("F:", true)]
        [InlineData("F:\\", true)]
        [InlineData("E:\\Backups", true)]
        [InlineData("relative\\directory", false)]
        [InlineData(@"\\server\share", false)]
        [InlineData(" ", false)]
        public void IsBackupDestinationValid_HandlesDrivesAndPaths(string destination, bool expected)
        {
            Assert.Equal(expected, _service.IsBackupDestinationValid(destination));
        }

        [Theory]
        [InlineData("F:", true)]
        [InlineData("not-a-drive", false)]
        public void IsBackupDriveValid_DelegatesToDestinationValidation(string drive, bool expected)
        {
            Assert.Equal(expected, _service.IsBackupDriveValid(drive));
        }
    }
}
