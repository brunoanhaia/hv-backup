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
        public string? DetectSevenZip()
        {
            string[] candidatePaths = new[]
            {
                @"C:\Program Files\PeaZip\res\bin\7z\7z.exe",
                @"C:\Program Files\7-Zip\7z.exe",
                @"C:\Program Files (x86)\7-Zip\7z.exe",
                @"C:\Program Files (x86)\PeaZip\res\bin\7z\7z.exe"
            };

            foreach (var path in candidatePaths)
            {
                if (File.Exists(path))
                {
                    return path;
                }
            }

            return FindInPath("7z.exe");
        }

        public string? DetectRclone()
        {
            string[] candidatePaths = new[]
            {
                @"C:\utils\rclone.exe",
                @"C:\rclone\rclone.exe",
                @"C:\Program Files\rclone\rclone.exe",
                @"C:\Tools\rclone.exe"
            };

            foreach (var path in candidatePaths)
            {
                if (File.Exists(path))
                {
                    return path;
                }
            }

            return FindInPath("rclone.exe");
        }

        private static string? FindInPath(string fileName)
        {
            string? pathEnv = Environment.GetEnvironmentVariable("PATH");
            if (string.IsNullOrWhiteSpace(pathEnv))
            {
                return null;
            }

            var paths = pathEnv.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries);
            foreach (var dir in paths)
            {
                try
                {
                    string fullPath = Path.Combine(dir.Trim(), fileName);
                    if (File.Exists(fullPath))
                    {
                        return fullPath;
                    }
                }
                catch
                {
                    // Ignore path parsing errors
                }
            }

            return null;
        }
    }
}
