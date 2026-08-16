---
name: backup-workflow-debugging
description: >-
  Guides debugging of backup failures across all stages: VM export, compression, cloud upload,
  and cleanup. Use when investigating backup errors, analyzing log files, or adding diagnostic
  logging to the BackupEngine.
---

# Backup Workflow Debugging

Use this guide to diagnose and fix backup failures.

## Log File Locations

- **Primary**: `<BackupDrive>\backup\<yyyy-MM-dd_HHmm>.log`
- **Fallback**: `%ProgramData%\Orih Tech\HyperVBackup\logs\<timestamp>.log`
- **UI Console**: Live colored output in the `txtLogOutput` RichTextBox

Log format: `[yyyy-MM-dd HH:mm:ss] [LEVEL] Message`

## Common Failures by Stage

### Stage 1: VM Export
| Symptom | Cause | Fix |
|---|---|---|
| `Export-VM` returns error | App not running as Administrator | Launch as admin; `Export-VM` requires Hyper-V Administrator role |
| VM name not found | VM was renamed or deleted | Refresh VM list in the UI before starting |
| Export hangs indefinitely | VM has pending checkpoints | Merge or delete checkpoints before export |
| Disk full during export | Insufficient space on backup drive | Check free space on `BackupDrive`; exports can be as large as the VM's virtual disk |

### Stage 2: Compression
| Symptom | Cause | Fix |
|---|---|---|
| `7z.exe` not found | Path not configured and auto-detection failed | Install 7-Zip or PeaZip, or set path manually in the UI |
| Compression exits with code 2 | Fatal 7-Zip error (e.g., disk full, permissions) | Check free space; verify write permissions on compressed output directory |
| Falls back to `Compress-Archive` | `SevenZipPath` is empty or invalid | Expected behavior — but resulting zip files are larger and not multi-volume |

### Stage 3: Cloud Upload
| Symptom | Cause | Fix |
|---|---|---|
| `rclone.exe` not found | Path not configured and auto-detection failed | Install rclone, or set path manually in the UI |
| Upload fails with auth error | Rclone remote token expired | Run `rclone config reconnect <remote>:` to refresh OAuth tokens |
| Upload partially completes | Network interruption | Re-run backup; `rclone move` is idempotent for files not yet moved |
| Files not deleted locally after upload | `rclone move` returned non-zero exit code | Check rclone logs; the app only deletes via `rclone move` semantics |

### Stage 4: Cleanup
| Symptom | Cause | Fix |
|---|---|---|
| Temp folder not deleted | File lock by another process | Manually delete `<BackupDrive>\backup\temp\<date>\<vm>` |
| Cleanup error silently swallowed | By design (catch-all in BackupEngine) | Check logs for context; cleanup errors don't block subsequent VMs |

## Adding Diagnostic Logging

To add more detail to a specific stage, inject additional log calls:
```csharp
_logger.LogInfo($"[Debug] Variable value: {myVar}");
```

All logging is thread-safe and auto-flushed to both the UI and the log file.
