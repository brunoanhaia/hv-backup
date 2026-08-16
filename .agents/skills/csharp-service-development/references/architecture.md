# Architecture Reference

Deep reference for the Hyper-V Backup application architecture. Only read this file when you need detailed understanding of service interactions and lifecycle.

---

## Dependency Graph

```mermaid
graph TD
    MainForm -->|creates & owns| BackupEngine
    MainForm -->|creates| ConfigService
    MainForm -->|creates| LoggerService
    MainForm -->|creates| ToolDetectorService
    MainForm -->|creates| HyperVVmService
    MainForm -->|creates| CompressionService
    MainForm -->|creates| RcloneUploadService

    BackupEngine -->|uses| HyperVVmService
    BackupEngine -->|uses| CompressionService
    BackupEngine -->|uses| RcloneUploadService
    BackupEngine -->|uses| LoggerService

    HyperVVmService -->|calls| ProcessRunner
    CompressionService -->|calls| ProcessRunner
    RcloneUploadService -->|calls| ProcessRunner
```

## BackupEngine Orchestration Flow

The `BackupEngine.RunBackupAsync()` method coordinates the full lifecycle:

```
1. Generate timestamp (yyyy-MM-dd_HHmm)
2. Compute paths:
   - Temp root:       <BackupDrive>\backup\temp\<date>
   - Compressed root: <BackupDrive>\backup\compressed
   - Log file:        <LogDir|BackupRoot>\<date>.log
3. Start logger session
4. Resolve VM list:
   - Use selectedVms if provided and non-empty
   - Else use config.PredefinedVms if non-empty
   - Else query all VMs via IVmService (if BackupAllIfEmpty is true)
5. For each VM (with cancellation checks):
   a. Export VM → <temp_root>\<vm_name>
   b. Compress  → <compressed_root>\<vm_name>\<vm_name>-<date>.7z
   c. Upload    → rclone move to <remote>/<date>
   d. Cleanup   → delete temp export folder
   e. Report progress via ProgressChanged event
6. End logger session (in finally block)
```

## ProcessRunner API

```csharp
public static async Task<ProcessResult> RunAsync(
    string fileName,              // Executable path (e.g., "powershell.exe")
    string arguments,             // Command-line arguments
    string? workingDirectory,     // Defaults to Environment.CurrentDirectory
    Action<string>? onOutputLine, // Called per stdout line (real-time)
    Action<string>? onErrorLine,  // Called per stderr line (real-time)
    CancellationToken cancellationToken
)
```

**Behavior:**
- `UseShellExecute = false`, `CreateNoWindow = true`
- UTF-8 encoding on both stdout and stderr
- On cancellation: kills the entire process tree (`process.Kill(entireProcessTree: true)`)
- Returns `ProcessResult` with `ExitCode`, `StandardOutput`, `StandardError`, and `Success` (ExitCode == 0)

## Thread Safety Patterns

- **LoggerService**: Uses `lock (_lock)` around file writes. Fires `LogEntryAdded` event outside the lock to prevent UI deadlocks.
- **MainForm**: Uses `InvokeRequired` / `BeginInvoke` for all UI updates from async callbacks (`OnBackupProgressChanged`, `OnLogEntryAdded`).
- **BackupEngine**: Single-threaded execution per `RunBackupAsync` call. Cancellation is cooperative via `CancellationToken`.

## Configuration Schema (BackupConfig)

| Property | Type | Default | Description |
|---|---|---|---|
| `BackupDrive` | `string` | `"F:"` | Root drive for backup storage |
| `SevenZipPath` | `string` | `""` | Path to 7z.exe (auto-detected if empty) |
| `RclonePath` | `string` | `""` | Path to rclone.exe (auto-detected if empty) |
| `RcloneRemote` | `string` | `"onedrive-backup:Backups_HyperV"` | Rclone remote target |
| `PredefinedVms` | `List<string>` | `[]` | VM whitelist (empty = all VMs) |
| `BackupAllIfEmpty` | `bool` | `true` | Backup all VMs when list is empty |
| `LogDirectory` | `string` | `""` | Custom log directory (falls back to backup root) |
