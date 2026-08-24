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

        public ToolDetectorService()
        {
            string programData = Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData);
            _programDataToolsDir = Path.Combine(programData, "Orih Tech", "HyperVBackup");
        }

        public string? DetectSevenZip()
        {
            string programFiles = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
            string programFilesX86 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);

            string[] candidatePaths = new[]
            {
                Path.Combine(_programDataToolsDir, "tools", "7z", _sevenZipExe),
                Path.Combine(_programDataToolsDir, "bin", "7z", _sevenZipExe),
                Path.Combine(_programDataToolsDir, _sevenZipExe),
                Path.Combine(programFiles, "7-Zip", _sevenZipExe),
                Path.Combine(programFiles, "PeaZip", "res", "bin", "7z", _sevenZipExe),
                Path.Combine(programFilesX86, "7-Zip", _sevenZipExe),
                Path.Combine(programFilesX86, "PeaZip", "res", "bin", "7z", _sevenZipExe)
            };

            return candidatePaths.FirstOrDefault(File.Exists);
        }

        public string? DetectRclone()
        {
            string programFiles = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
            string programFilesX86 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);

            string[] candidatePaths = new[]
            {
                Path.Combine(_programDataToolsDir, "tools", _rcloneDir, _rcloneExe),
                Path.Combine(_programDataToolsDir, "bin", _rcloneDir, _rcloneExe),
                Path.Combine(_programDataToolsDir, _rcloneExe),
                Path.Combine(programFiles, _rcloneDir, _rcloneExe),
                Path.Combine(programFilesX86, _rcloneDir, _rcloneExe)
            };

            return candidatePaths.FirstOrDefault(File.Exists);
        }
    }
}
