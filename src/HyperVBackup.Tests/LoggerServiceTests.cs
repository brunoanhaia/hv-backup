using System.IO;
using HyperVBackup.Models;
using HyperVBackup.Services;

namespace HyperVBackup.Tests
{
    public class LoggerServiceTests : IDisposable
    {
        private readonly TempDirectory _root = new();
        private readonly LoggerService _service = new();

        public void Dispose()
        {
            _root.Dispose();
            GC.SuppressFinalize(this);
        }

        [Fact]
        public void StartSession_Log_AndEndSession_WritesEntriesToFile()
        {
            string logFile = Path.Join(_root.Path, "logs", "session.log");
            var entries = new List<LogEntry>();
            _service.LogEntryAdded += entries.Add;

            _service.StartSession(logFile);
            _service.LogWarning("warning-message");
            _service.LogError("error-message");
            _service.LogSuccess("success-message");
            _service.EndSession();

            Assert.Equal(logFile, _service.CurrentLogFilePath);
            Assert.Contains(entries, e => e.Message == "warning-message");
            Assert.Contains(entries, e => e.Message == "error-message");
            Assert.Contains(entries, e => e.Message == "success-message");

            string content = File.ReadAllText(logFile);
            Assert.Contains("warning-message", content);
            Assert.Contains("error-message", content);
            Assert.Contains("success-message", content);
        }

        [Fact]
        public void Log_WithoutActiveSession_StillRaisesEvent()
        {
            var entries = new List<LogEntry>();
            _service.LogEntryAdded += entries.Add;

            _service.LogInfo("no-session");

            LogEntry entry = Assert.Single(entries);
            Assert.Equal("no-session", entry.Message);
            Assert.Equal(LogLevel.Info, entry.Level);
        }
    }
}
