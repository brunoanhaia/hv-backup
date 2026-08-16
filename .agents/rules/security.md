# Security Rules

These rules are **always active** across the entire repository. Every agent must follow them without exception.

---

## Application Elevation & Least Privilege

- **Application Startup Elevation**: The application requires administrator privileges to interact with Hyper-V management APIs, WMI, and run live `Export-VM` operations on sensitive virtual machine data. This is configured via `app.manifest` (`<requestedExecutionLevel level="requireAdministrator" uiAccess="false" />`), causing Windows to prompt for UAC upon application launch.
- **Principle of Least Privilege**:
  - Even though the parent application process runs elevated, **never** execute operations or launch child processes with unneeded privileges or broad elevation wrappers.
  - Subprocesses (`7z.exe`, `rclone.exe`, `powershell.exe`) must only be executed directly via `ProcessRunner` with precise arguments and no interactive shells.
  - **No `runas` / No secondary self-elevation**: Never invoke secondary processes using `runas` or dynamic UAC requests.
  - **No registry modifications**: Do not read or write Windows Registry keys.
  - **No service manipulation**: Do not start, stop, or modify Windows services.
  - **No unsanctioned background tasks**: Do not create Windows Task Scheduler tasks programmatically without explicit user request.

---

## Process Execution

- **Argument sanitization**: Never pass unsanitized user input to `ProcessRunner.RunAsync()`. All dynamic values interpolated into command arguments must be escaped or quoted.
- **PowerShell escaping**: Always escape single quotes by doubling them (`'` → `''`) when interpolating values into PowerShell `-Command` strings. This is implemented in `HyperVVmService` and `CompressionService` — follow the same pattern.
- **No `cmd.exe /c`**: Never use `cmd.exe` with string-concatenated commands. Always invoke executables directly via `ProcessRunner`.
- **No `Invoke-Expression`**: Never use `Invoke-Expression` (or its alias `IEX`) in any PowerShell command string.
- **PowerShell flags**: Always include `-NoProfile -NonInteractive` when invoking `powershell.exe`.

---

## Tool Discovery, Validation & Provisioning

- **Tool path allowlist**: Executable paths for `7z.exe` and `rclone.exe` are strictly restricted to:
  - `%ProgramData%\Orih Tech\HyperVBackup\` (including `tools\`, `bin\`)
  - `C:\Program Files\` and `C:\Program Files (x86)\`
  - The user's explicitly configured path (set via the UI)
- **Automated Provisioning & Cryptographic Integrity**:
  - When tools are missing, they may only be downloaded from official release sources (`downloads.rclone.org` and `7-zip.org`) via HTTPS.
  - **Mandatory SHA-256 Checksum Verification**: Downloaded packages must have their SHA-256 hash verified before extraction or execution.
- **Reject unsafe locations**: Warn the user (do not silently accept) if a tool path resolves to `%TEMP%`, `%APPDATA%`, `Downloads`, `Desktop`, or a network share (UNC path `\\...`).
- **Backup destination validation**: The `BackupDestination` config value must be a valid local drive root (e.g. `F:`) or an absolute directory path.

---

## File I/O Boundaries

- **Write boundaries**: The application must only write files to:
  - `%ProgramData%\Orih Tech\HyperVBackup\` (config, logs, tools, backups)
  - The user-configured backup destination and its subtrees
- **No writes outside boundaries**: Never add code that writes to `%USERPROFILE%`, `%APPDATA%`, `C:\Windows\`, or the application's own source directory at runtime.

---

## Dependency Policy

- **No external NuGet packages** without explicit user approval. The application currently has zero external dependencies beyond the .NET BCL and Windows Forms — maintain this posture.
- If a NuGet package is genuinely needed, document the justification and wait for user approval before adding it.
