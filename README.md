# Orih Tech - Hyper-V Backup Tool

A modern Windows Forms application for automating Hyper-V virtual machine backups, high-ratio compression (via 7-Zip / PeaZip), and cloud synchronization (via Rclone to OneDrive or custom cloud remotes).

---

## Features

- **Hyper-V VM Discovery:** Automatically enumerates virtual machines in Hyper-V using PowerShell cmdlets.
- **Dynamic or Selective Backup:** Select specific VMs or automatically backup all VMs if none are selected.
- **Live VM Export:** Exports live VMs with online checkpoint capability (`Export-VM`).
- **High-Ratio Multi-Volume Compression:** Uses `7z.exe` (PeaZip / 7-Zip) with LZMA2 compression and 4GB split volumes (or falls back to native PowerShell `Compress-Archive`).
- **Cloud Synchronization:** Automates cloud upload using `rclone move` with exit code validation and automatic local file cleanup.
- **Audit Logging & Real-time Console:** Live colored log viewer in the GUI and persistent transcript log files saved in `$BackupRoot\<Date>.log`.
- **Persistent Configuration:** Stores configuration settings in `%ProgramData%\Orih Tech\HyperVBackup\config.json`.
- **Safe Tool Detection:** Automatically locates 7-Zip, PeaZip, and Rclone in secure, standard paths, while allowing custom user-provided paths.
- **Standalone Executable:** Portable, non-installable executable ready to run.

---

## Directory & Configuration Structure

- **Config Path:** `%ProgramData%\Orih Tech\HyperVBackup\config.json`
- **Output Executable:** `dist\HyperVBackup.exe`

### Sample `config.json`
```json
{
  "BackupDrive": "F:",
  "SevenZipPath": "C:\\Program Files\\PeaZip\\res\\bin\\7z\\7z.exe",
  "RclonePath": "C:\\utils\\rclone.exe",
  "RcloneRemote": "onedrive-backup:Backups_HyperV",
  "PredefinedVms": [],
  "BackupAllIfEmpty": true,
  "LogDirectory": ""
}
```

---

## How to Build and Run

### Run from Visual Studio / .NET CLI:
```powershell
dotnet run --project src\HyperVBackup\HyperVBackup.csproj
```

### Publish Standalone Executable:
```powershell
dotnet publish src\HyperVBackup\HyperVBackup.csproj -c Release -o dist
```
The resulting executable will be located at:
`dist\HyperVBackup.exe`

---

## Architecture for Future Extensions

The project follows a modular, service-oriented design:
- `IVmService`: Hyper-V VM discovery and export management.
- `ICompressionService`: Pluggable compression engines (7-Zip, PeaZip, Native Zip, Zstandard, etc.).
- `ICloudUploadService`: Cloud storage synchronization engine (Rclone, Azure Blob, AWS S3, etc.).
- `IConfigService`: JSON settings persistence in `%ProgramData%`.
- `ILoggerService`: Dual-destination real-time logging (UI + File transcript).
- `IBackupEngine`: Orchestrator coordinating all phases with `CancellationToken` support.
