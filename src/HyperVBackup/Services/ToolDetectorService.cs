using System;
using System.IO;

namespace HyperVBackup.Services
{
    public interface IToolDetectorService
    {
        string? DetectSevenZip();
        string? DetectRclone();
    }

    public class ToolDetectorService : IToolDetectorService
    {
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
                Path.Combine(_programDataToolsDir, "tools", "7z", "7z.exe"),
                Path.Combine(_programDataToolsDir, "bin", "7z", "7z.exe"),
                Path.Combine(_programDataToolsDir, "7z.exe"),
                Path.Combine(programFiles, "7-Zip", "7z.exe"),
                Path.Combine(programFiles, "PeaZip", "res", "bin", "7z", "7z.exe"),
                Path.Combine(programFilesX86, "7-Zip", "7z.exe"),
                Path.Combine(programFilesX86, "PeaZip", "res", "bin", "7z", "7z.exe")
            };

            foreach (var path in candidatePaths)
            {
                if (File.Exists(path))
                {
                    return path;
                }
            }

            return null;
        }

        public string? DetectRclone()
        {
            string programFiles = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
            string programFilesX86 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);

            string[] candidatePaths = new[]
            {
                Path.Combine(_programDataToolsDir, "tools", "rclone", "rclone.exe"),
                Path.Combine(_programDataToolsDir, "bin", "rclone", "rclone.exe"),
                Path.Combine(_programDataToolsDir, "rclone.exe"),
                Path.Combine(programFiles, "rclone", "rclone.exe"),
                Path.Combine(programFilesX86, "rclone", "rclone.exe")
            };

            foreach (var path in candidatePaths)
            {
                if (File.Exists(path))
                {
                    return path;
                }
            }

            return null;
        }
    }
}
