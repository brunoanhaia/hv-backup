---
name: csharp-service-development
description: >-
  Guides creation, modification, and testing of C# services in the Hyper-V Backup application.
  Use when adding new service classes, modifying existing service behavior, or extending the
  BackupEngine orchestrator with new stages.
---

# C# Service Development Guide

This skill provides patterns and procedures for developing services in the Hyper-V Backup application.

## Service Creation Checklist

1. **Define the interface** in `Services/I<ServiceName>.cs` (or co-locate in the implementation file):
   ```csharp
   public interface IMyService
   {
       Task DoWorkAsync(string input, CancellationToken cancellationToken = default);
   }
   ```

2. **Implement the class** in `Services/<ServiceName>.cs`:
   ```csharp
   public class MyService : IMyService
   {
       public async Task DoWorkAsync(string input, CancellationToken cancellationToken = default)
       {
           // Implementation
       }
   }
   ```

3. **Register in MainForm constructor** (`UI/MainForm.cs`):
   ```csharp
   private readonly IMyService _myService;

   public MainForm()
   {
       // ... existing services ...
       _myService = new MyService();
   }
   ```

4. **Inject into BackupEngine** if the service participates in the backup lifecycle:
   - Add the interface to the `BackupEngine` constructor parameters.
   - Update the `MainForm` instantiation of `BackupEngine` to pass the new service.

## ProcessRunner Usage

All external process execution goes through `ProcessRunner.RunAsync()`. Security checklist:

- [ ] Escape single quotes for PowerShell arguments: `input.Replace("'", "''")`
- [ ] Quote file paths with double-quotes in argument strings: `$"\"{path}\""`
- [ ] Pass `CancellationToken` through to enable process tree termination
- [ ] Provide `onOutputLine` and `onErrorLine` callbacks for real-time log streaming
- [ ] Check `result.Success` (i.e., `ExitCode == 0`) before proceeding

Example:
```csharp
var result = await ProcessRunner.RunAsync(
    "powershell.exe",
    $"-NoProfile -NonInteractive -Command \"Get-Date\"",
    onOutputLine: line => _logger.LogInfo(line),
    onErrorLine: err => _logger.LogError(err),
    cancellationToken: cancellationToken
);

if (!result.Success)
    _logger.LogError($"Command failed with exit code {result.ExitCode}");
```

## Thread Safety in UI Updates

When updating WinForms controls from async callbacks:
```csharp
if (InvokeRequired)
    BeginInvoke(() => UpdateControl(data));
else
    UpdateControl(data);
```

## Deep Reference

For the full dependency graph and orchestration flow, see [references/architecture.md](./references/architecture.md).
