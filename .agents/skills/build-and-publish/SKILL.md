---
name: build-and-publish
description: >-
  Provides build, publish, and release procedures for the Hyper-V Backup standalone executable.
  Use when building the project, publishing to the dist/ directory, or preparing a release.
---

# Build & Publish Procedures

## Quick Reference

| Action | Command |
|---|---|
| Build (Debug) | `dotnet build src\HyperVBackup\HyperVBackup.csproj` |
| Build (Release) | `dotnet build src\HyperVBackup\HyperVBackup.csproj -c Release` |
| Run (Dev) | `dotnet run --project src\HyperVBackup\HyperVBackup.csproj` |
| Publish (SingleFile) | `dotnet publish src\HyperVBackup\HyperVBackup.csproj -c Release -o dist` |

## Build Verification Checklist

Before committing code changes, verify:

1. **Clean build with zero warnings**:
   ```powershell
   dotnet build src\HyperVBackup\HyperVBackup.csproj -c Release --no-incremental
   ```
2. **No new NuGet dependencies** were accidentally introduced (check `.csproj` for `<PackageReference>`).
3. **All interfaces are updated** if public method signatures changed.

## Publish Details

The `.csproj` configures:
- `PublishSingleFile = true` — produces a single `.exe`
- `SelfContained = false` — requires .NET runtime on the target machine
- `IncludeNativeLibrariesForSelfExtract = true` — bundles native libs into the single file

Output goes to `dist/HyperVBackup.exe`.

## Conventional Commits

All commits must follow [Conventional Commits](https://www.conventionalcommits.org/):

```
feat(engine): add retry logic to rclone upload
fix(ui): prevent double-click on Start Backup button
refactor(services): extract path validation to helper
docs(readme): update build instructions
chore(project): bump version to 1.1.0
```

## Version Bumping

Version is defined in `HyperVBackup.csproj`:
```xml
<AssemblyVersion>1.0.0</AssemblyVersion>
<FileVersion>1.0.0</FileVersion>
```

Update both values when preparing a release.
