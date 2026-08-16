---
name: future-improvements
description: >-
  Catalog of planned and suggested improvements for the Hyper-V Backup application.
  Consult this skill when the user requests new features, enhancements, or architectural changes
  to understand priorities, dependencies, and implementation guidance.
---

# Future Improvements Catalog

This document catalogs improvements that have been identified for future development. When a user requests a feature listed here, use the guidance below as a starting point.

---

## Security Enhancements

### Tool Binary Verification
**Priority**: High | **Complexity**: Medium

Validate the Authenticode digital signature or SHA-256 hash of `7z.exe` and `rclone.exe` before execution. This prevents binary substitution attacks where a malicious executable is placed in a trusted path.

**Implementation approach**:
- Add a `VerifyToolSignature(string path)` method to `ToolDetectorService`.
- Use `System.Security.Cryptography.X509Certificates` to check Authenticode signatures.
- Log a warning (but don't block) if verification fails, letting the user decide.

### Path Allowlist Enforcement
**Priority**: Medium | **Complexity**: Low

`ToolDetectorService` auto-detects tools in hardcoded safe paths but does not validate user-provided paths. Add validation that warns if a user-specified path falls outside known-safe directories.

### Audit Trail
**Priority**: Medium | **Complexity**: Medium

Log every process execution (binary path, arguments, exit code, timestamp) to a dedicated audit log file separate from the operational log. This aids forensic analysis.

---

## Resilience

### Retry Logic with Exponential Backoff
**Priority**: High | **Complexity**: Low

`rclone move` can fail on transient network errors. Add configurable retry support (default: 3 attempts with 30s/60s/120s delays).

**Implementation approach**:
- Add `MaxRetries` and `RetryDelaySeconds` to `BackupConfig`.
- Wrap the upload call in `RcloneUploadService` with a retry loop.
- Log each retry attempt.

### Archive Integrity Verification
**Priority**: Medium | **Complexity**: Low

After compression, run `7z t <archive>` to verify the archive integrity before uploading. Catches disk corruption early.

---

## User Experience

### Scheduled Backups
**Priority**: High | **Complexity**: High

Allow users to register a recurring backup schedule from the UI, backed by Windows Task Scheduler.

**Considerations**:
- Requires the app to support a `--headless` or `--silent` CLI mode for scheduled runs.
- Must not self-elevate (security rule); the scheduled task must be created with appropriate permissions by the user.

### Email / Webhook Notifications
**Priority**: Low | **Complexity**: Medium

Send a summary notification on backup completion or failure via email (SMTP) or webhook (HTTP POST).

### Dark / Light Theme Toggle
**Priority**: Low | **Complexity**: Low

The UI currently uses a dark theme. Add a toggle for light theme preference, persisted in `BackupConfig`.

---

## Architecture

### Dependency Injection Container
**Priority**: Medium | **Complexity**: Medium

Replace manual `new Service()` wiring in `MainForm` with `Microsoft.Extensions.DependencyInjection`. This would be the first external NuGet dependency — requires explicit user approval per security rules.

### Unit Test Project
**Priority**: High | **Complexity**: Medium

Add `HyperVBackup.Tests` project with:
- Mocked `IVmService`, `ICompressionService`, `ICloudUploadService` via interfaces.
- Tests for `BackupEngine` orchestration logic (VM selection, error handling, progress reporting).
- Tests for `ConfigService` serialization/deserialization.

### Localization Framework
**Priority**: Low | **Complexity**: Medium

Prepare for multi-language support using `.resx` resource files. Currently all strings are hardcoded in English — extract them to resources.
