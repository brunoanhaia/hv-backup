using System;
using System.IO;
using System.Linq;

namespace HyperVBackup.Services
{
    public interface IToolDetectorService
    {
        string? DetectSevenZip();
        string? DetectRclone();
    }

    public class ToolDetectorService : IToolDetectorService
    {
        private const string _sevenZipExe = "7z.exe";
        private const string _rcloneDir = "rclone";
        private const string _rcloneExe = "rclone.exe";

        private readonly string _programDataToolsDir;
        private readonly string _programFiles;
        private readonly string _programFilesX86;

        public ToolDetectorService()
            : this(
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "Orih Tech", "HyperVBackup"),
                Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
                Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86))
        {
        }

        internal ToolDetectorService(string programDataToolsDir, string programFiles, string programFilesX86)
        {
            _programDataToolsDir = programDataToolsDir;
            _programFiles = programFiles;
            _programFilesX86 = programFilesX86;
        }

        public string? DetectSevenZip()
        {
            string[] candidatePaths = new[]
            {
                Path.Combine(_programDataToolsDir, "tools", "7z", _sevenZipExe),
                Path.Combine(_programDataToolsDir, "bin", "7z", _sevenZipExe),
                Path.Combine(_programDataToolsDir, _sevenZipExe),
                Path.Combine(_programFiles, "7-Zip", _sevenZipExe),
                Path.Combine(_programFiles, "PeaZip", "res", "bin", "7z", _sevenZipExe),
                Path.Combine(_programFilesX86, "7-Zip", _sevenZipExe),
                Path.Combine(_programFilesX86, "PeaZip", "res", "bin", "7z", _sevenZipExe)
            };

            return candidatePaths.FirstOrDefault(File.Exists);
        }

        public string? DetectRclone()
        {
            string[] candidatePaths = new[]
            {
                Path.Combine(_programDataToolsDir, "tools", _rcloneDir, _rcloneExe),
                Path.Combine(_programDataToolsDir, "bin", _rcloneDir, _rcloneExe),
                Path.Combine(_programDataToolsDir, _rcloneExe),
                Path.Combine(_programFiles, _rcloneDir, _rcloneExe),
                Path.Combine(_programFilesX86, _rcloneDir, _rcloneExe)
            };

            return candidatePaths.FirstOrDefault(File.Exists);
        }
    }
}
