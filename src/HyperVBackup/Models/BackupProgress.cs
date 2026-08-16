using System;

namespace HyperVBackup.Models
{
    public enum LogLevel
    {
        Info,
        Warning,
        Error,
        Success
    }

    public class LogEntry
    {
        public DateTime Timestamp { get; set; } = DateTime.Now;
        public LogLevel Level { get; set; } = LogLevel.Info;
        public string Message { get; set; } = string.Empty;

        public override string ToString()
        {
            return $"[{Timestamp:HH:mm:ss}] {Message}";
        }
    }

    public class BackupProgressReport
    {
        public string CurrentVmName { get; set; } = string.Empty;
        public string CurrentStepDescription { get; set; } = string.Empty;
        public int CompletedVms { get; set; }
        public int TotalVms { get; set; }
        public int Percentage => TotalVms > 0 ? (int)((CompletedVms / (double)TotalVms) * 100) : 0;
        public LogEntry? NewLogEntry { get; set; }
    }
}
