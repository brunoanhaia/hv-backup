using System.IO;
using HyperVBackup.Services;

namespace HyperVBackup.Tests
{
    public class ToolDetectorServiceTests : IDisposable
    {
        private readonly TempDirectory _root = new TempDirectory();

        private string ProgramDataToolsDir => Path.Combine(_root.Path, "ProgramData", "Orih Tech", "HyperVBackup");

        private string ProgramFiles => Path.Combine(_root.Path, "ProgramFiles");

        private string ProgramFilesX86 => Path.Combine(_root.Path, "ProgramFilesX86");

        private ToolDetectorService CreateService()
        {
            return new ToolDetectorService(ProgramDataToolsDir, ProgramFiles, ProgramFilesX86);
        }

        private static string CreateFile(string path)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, "stub binary");
            return path;
        }

        [Fact]
        public void DetectSevenZip_ReturnsFirstExistingCandidate()
        {
            string expected = CreateFile(Path.Combine(ProgramDataToolsDir, "tools", "7z", "7z.exe"));
            CreateFile(Path.Combine(ProgramDataToolsDir, "bin", "7z", "7z.exe"));

            string? actual = CreateService().DetectSevenZip();

            Assert.Equal(expected, actual);
        }

        [Fact]
        public void DetectSevenZip_FindsCandidateInProgramFiles()
        {
            string expected = CreateFile(Path.Combine(ProgramFiles, "7-Zip", "7z.exe"));

            string? actual = CreateService().DetectSevenZip();

            Assert.Equal(expected, actual);
        }

        [Fact]
        public void DetectSevenZip_ReturnsNull_WhenNoCandidateExists()
        {
            Assert.Null(CreateService().DetectSevenZip());
        }

        [Fact]
        public void DetectRclone_ReturnsFirstExistingCandidate()
        {
            string expected = CreateFile(Path.Combine(ProgramDataToolsDir, "tools", "rclone", "rclone.exe"));

            string? actual = CreateService().DetectRclone();

            Assert.Equal(expected, actual);
        }

        [Fact]
        public void DetectRclone_FallsBackToLooseToolsDirectory()
        {
            string expected = CreateFile(Path.Combine(ProgramDataToolsDir, "rclone.exe"));

            string? actual = CreateService().DetectRclone();

            Assert.Equal(expected, actual);
        }

        [Fact]
        public void DetectRclone_ReturnsNull_WhenNoCandidateExists()
        {
            Assert.Null(CreateService().DetectRclone());
        }

        [Fact]
        public void PublicConstructor_ResolvesRealSystemPaths_WithoutThrowing()
        {
            var service = new ToolDetectorService();

            string? sevenZip = service.DetectSevenZip();
            string? rclone = service.DetectRclone();

            // Must not throw regardless of what is installed, and any reported path
            // must be an existing executable.
            Assert.True(sevenZip is null || File.Exists(sevenZip));
            Assert.True(rclone is null || File.Exists(rclone));
        }

        public void Dispose()
        {
            _root.Dispose();
            GC.SuppressFinalize(this);
        }
    }
}
