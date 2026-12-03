# Hyper-V Backup Agent Guidelines

This repository hosts a C# Windows Forms (.NET 10) desktop application for automated Hyper-V virtual machine backups, compression, and cloud synchronization.

## Primary Directives for Agents

- **Active Codebase**: All development, refactoring, and bug fixes must be performed in the C# application located in [`src/HyperVBackup/`](file:///c:/workspace/hyperv-backup/src/HyperVBackup/).
- **Legacy Script (`hv-backup.ps1`)**: The PowerShell script in the root directory is strictly for **reference purposes**. Do **not** modify or run it as the primary solution.
- **Language**: All code, comments, UI text, logs, and commit messages must be in **US English**.

---

## Architecture & File Map

- **Entry Point & UI**:
  - [`Program.cs`](file:///c:/workspace/hyperv-backup/src/HyperVBackup/Program.cs): Application bootstrapper.
  - [`UI/MainForm.cs`](file:///c:/workspace/hyperv-backup/src/HyperVBackup/UI/MainForm.cs): Graphical interface controlling VM selection, settings, live logs, and backup execution.
  - [`app.manifest`](file:///c:/workspace/hyperv-backup/src/HyperVBackup/app.manifest): UAC manifest requesting `requireAdministrator` on launch.
- **Models**:
  - [`Models/BackupConfig.cs`](file:///c:/workspace/hyperv-backup/src/HyperVBackup/Models/BackupConfig.cs): Configuration schema matching JSON persistence.
  - [`Models/BackupProgress.cs`](file:///c:/workspace/hyperv-backup/src/HyperVBackup/Models/BackupProgress.cs): Progress notifications and log structures.
- **Services**:
  - [`Services/BackupEngine.cs`](file:///c:/workspace/hyperv-backup/src/HyperVBackup/Services/BackupEngine.cs): Main orchestrator coordinating pre-flight validation, export, compression, upload, and cleanup.
  - [`Services/HyperVVmService.cs`](file:///c:/workspace/hyperv-backup/src/HyperVBackup/Services/HyperVVmService.cs): Discovers Hyper-V VMs and executes live `Export-VM`.
  - [`Services/CompressionService.cs`](file:///c:/workspace/hyperv-backup/src/HyperVBackup/Services/CompressionService.cs): Wraps 7-Zip/PeaZip LZMA2 multi-volume compression with fallback to `Compress-Archive` and pre-flight validation.
  - [`Services/RcloneUploadService.cs`](file:///c:/workspace/hyperv-backup/src/HyperVBackup/Services/RcloneUploadService.cs): Wraps `rclone move` for cloud transfer, remote connectivity pre-flight checks, and local cleanup.
  - [`Services/ConfigService.cs`](file:///c:/workspace/hyperv-backup/src/HyperVBackup/Services/ConfigService.cs): Manages JSON settings persistence under `%ProgramData%\Orih Tech\HyperVBackup\config.json`.
  - [`Services/LoggerService.cs`](file:///c:/workspace/hyperv-backup/src/HyperVBackup/Services/LoggerService.cs): Handles concurrent file logging and UI event notifications.
  - [`Services/PathValidationService.cs`](file:///c:/workspace/hyperv-backup/src/HyperVBackup/Services/PathValidationService.cs): Security path allowlist, backup destination, and drive validation.
  - [`Services/ToolDetectorService.cs`](file:///c:/workspace/hyperv-backup/src/HyperVBackup/Services/ToolDetectorService.cs): Detection restricted to `%ProgramData%\Orih Tech\HyperVBackup\` and `Program Files`.
  - [`Services/ToolProvisioningService.cs`](file:///c:/workspace/hyperv-backup/src/HyperVBackup/Services/ToolProvisioningService.cs): Automated download of 7-Zip/Rclone from official sites with SHA-256 integrity verification.
  - [`Services/ProcessRunner.cs`](file:///c:/workspace/hyperv-backup/src/HyperVBackup/Services/ProcessRunner.cs): Process execution helper supporting asynchronous stdout streaming and cancellation tokens.

---

## Configuration & Storage Conventions

- **Persistence Path**: `%ProgramData%\Orih Tech\HyperVBackup\config.json`
- **Default Backup Target**: `%ProgramData%\Orih Tech\HyperVBackup\backups\` (with internal subdirectories `temp/` and `compressed/`)
- **Tools Location**: `%ProgramData%\Orih Tech\HyperVBackup\tools\`
- **Logs Directory**: `%ProgramData%\Orih Tech\HyperVBackup\logs\` (and `<BackupRoot>\<Date>.log`)
- **Empty VM List Behavior**: If no VMs are selected / list is empty, the application backs up **all** discovered Hyper-V virtual machines.
- **Pre-flight Checks**: Before running export, the application validates executable existence/integrity (7-Zip, Rclone) and tests Rclone remote connectivity.

---

## Coding Standards & Naming Conventions

- **Private Variables**: Regardless of whether a private variable is an instance field, `static`, or `[ThreadStatic]`, **always** use the `_camelCase` naming convention (e.g., `_httpClient`, `_configService`). Do not use the `s_` or `t_` prefixes from standard CoreFX guidelines.
- **Do NOT Bypass SonarQube**: Address SonarQube alerts with structural and architectural fixes. Never use `#pragma warning disable` or write code to trick the static analyzer.

---

## Security Posture & Least Privilege

- **UAC Elevation on Launch**: The application embeds `app.manifest` specifying `requireAdministrator` because accessing Hyper-V WMI / `Export-VM` requires administrative privileges.
- **Principle of Least Privilege**:
  - Never execute unneeded operations as elevated. Subprocesses (`powershell.exe`, `7z.exe`, `rclone.exe`) run directly via `ProcessRunner` without spawning unconstrained secondary elevated shells (no `runas`).
  - See [`.agents/rules/security.md`](file:///c:/workspace/hyperv-backup/.agents/rules/security.md) for mandatory security constraints.
  - Never introduce code that modifies the registry, tampers with Windows services, or adds external NuGet dependencies without explicit user approval.

---

## Agent Skills & Rules

Detailed development procedures, debugging workflows, and architectural references are available as on-demand skills in [`.agents/`](file:///c:/workspace/hyperv-backup/.agents/). Consult them when performing related tasks.
