using System;
using System.IO;
using System.Text;
using System.Threading;
using HyperVBackup.Models;

namespace HyperVBackup.Services
{
    public interface ILoggerService
    {
        event Action<LogEntry>? LogEntryAdded;
        string? CurrentLogFilePath { get; }
        void StartSession(string logFilePath);
        void EndSession();
        void Log(string message, LogLevel level = LogLevel.Info);
        void LogInfo(string message);
        void LogWarning(string message);
        void LogError(string message);
        void LogSuccess(string message);
    }

    public class LoggerService : ILoggerService
    {
        public event Action<LogEntry>? LogEntryAdded;
        private StreamWriter? _writer;
        private readonly Lock _lock = new();

        public string? CurrentLogFilePath { get; private set; }

        public void StartSession(string logFilePath)
        {
            lock (_lock)
            {
                EndSession();

                CurrentLogFilePath = logFilePath;
                string? dir = Path.GetDirectoryName(logFilePath);
                if (!string.IsNullOrWhiteSpace(dir) && !Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }

                _writer = new StreamWriter(logFilePath, append: true, Encoding.UTF8)
                {
                    AutoFlush = true
                };

                LogInfo($"Transcript started, output file is {logFilePath}");
            }
        }

        public void EndSession()
        {
            lock (_lock)
            {
                if (_writer != null)
                {
                    LogInfo($"Transcript stopped, output file was {CurrentLogFilePath}");
                    _writer.Dispose();
                    _writer = null;
                }
            }
        }

        public void Log(string message, LogLevel level = LogLevel.Info)
        {
            var entry = new LogEntry
            {
                Timestamp = DateTime.Now,
                Level = level,
                Message = message
            };

            lock (_lock)
            {
                _writer?.WriteLine($"[{entry.Timestamp:yyyy-MM-dd HH:mm:ss}] [{level.ToString().ToUpper()}] {message}");
            }

            LogEntryAdded?.Invoke(entry);
        }

        public void LogInfo(string message) => Log(message, LogLevel.Info);
        public void LogWarning(string message) => Log(message, LogLevel.Warning);
        public void LogError(string message) => Log(message, LogLevel.Error);
        public void LogSuccess(string message) => Log(message, LogLevel.Success);
    }
}
