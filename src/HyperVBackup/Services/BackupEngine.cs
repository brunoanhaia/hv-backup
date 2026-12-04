using System;
using System.Buffers;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using HyperVBackup.Models;

namespace HyperVBackup.Services
{
    public interface IBackupEngine
    {
        event Action<BackupProgressReport>? ProgressChanged;
        Task RunBackupAsync(BackupConfig config, List<string>? selectedVms = null, CancellationToken cancellationToken = default);
    }

    public class BackupEngine : IBackupEngine
    {
        private readonly IVmService _vmService;
        private readonly ICompressionService _compressionService;
        private readonly ICloudUploadService _uploadService;
        private readonly ILoggerService _logger;
        private readonly IConfigService _configService;
        private readonly IPathValidationService _pathValidationService;

        public event Action<BackupProgressReport>? ProgressChanged;

        public BackupEngine(
            IVmService vmService,
            ICompressionService compressionService,
            ICloudUploadService uploadService,
            ILoggerService logger,
            IConfigService configService,
            IPathValidationService pathValidationService)
        {
            _vmService = vmService;
            _compressionService = compressionService;
            _uploadService = uploadService;
            _logger = logger;
            _configService = configService;
            _pathValidationService = pathValidationService;
        }

        public async Task RunBackupAsync(BackupConfig config, List<string>? selectedVms = null, CancellationToken cancellationToken = default)
        {
            string currentDate = DateTime.Now.ToString("yyyy-MM-dd_HHmm");
            
            // Resolve backup root path
            string destination = string.IsNullOrWhiteSpace(config.BackupDestination)
                ? _configService.DefaultBackupFolderPath
                : config.BackupDestination.Trim();

            if (!_pathValidationService.IsBackupDestinationValid(destination))
            {
                throw new ArgumentException($"Invalid backup destination path: '{destination}'. Please provide a valid drive root (e.g. 'F:') or absolute directory path.");
            }

            // Normalize backupRoot
            string backupRoot = NormalizeBackupRoot(destination);
            var (currentBackupTempRoot, currentBackupCompressedRoot) = GetBackupRoots(backupRoot, currentDate);

            string logDir = !string.IsNullOrWhiteSpace(config.LogDirectory) && Directory.Exists(config.LogDirectory)
                ? config.LogDirectory
                : _configService.LogsFolderPath;

            string logFile = GetLogFilePath(logDir, currentDate);

            _logger.StartSession(logFile);

            try
            {
                _logger.LogInfo("=========================================================");
                _logger.LogInfo($"Starting Hyper-V backup process at: {DateTime.Now}");
                _logger.LogInfo("=========================================================");
                _logger.LogInfo($"Backup Destination Root: {backupRoot}");
                _logger.LogInfo($"Log File: {logFile}");

                // --- PRE-FLIGHT VALIDATIONS ---
                _logger.LogInfo("Running pre-flight system and tool validations...");

                // 1. Validate 7-Zip (if configured)
                if (!string.IsNullOrWhiteSpace(config.SevenZipPath))
                {
                    var (sevenZipValid, sevenZipMsg) = await _compressionService.ValidateSevenZipAsync(config.SevenZipPath, cancellationToken);
                    if (sevenZipValid)
                    {
                        _logger.LogSuccess($"[Pre-flight] 7-Zip binary verified at: {config.SevenZipPath}");
                    }
                    else
                    {
                        _logger.LogWarning($"[Pre-flight] 7-Zip verification warning: {sevenZipMsg}. Native Zip fallback will be used if compression fails.");
                    }
                }
                else
                {
                    _logger.LogInfo("[Pre-flight] 7-Zip path is not set; will use native PowerShell Compress-Archive fallback.");
                }

                // 2. Validate Rclone binary
                var (rcloneValid, rcloneMsg) = await _uploadService.ValidateRcloneAsync(config.RclonePath, cancellationToken);
                if (!rcloneValid)
                {
                    _logger.LogError($"[Pre-flight] Rclone executable validation failed: {rcloneMsg}");
                    throw new InvalidOperationException($"Rclone executable validation failed: {rcloneMsg}");
                }
                _logger.LogSuccess($"[Pre-flight] Rclone binary verified at: {config.RclonePath}");

                // 3. Validate Rclone Remote connectivity
                _logger.LogInfo($"[Pre-flight] Testing connectivity to Rclone remote '{config.RcloneRemote}'...");
                var (remoteValid, remoteMsg) = await _uploadService.ValidateRemoteAsync(config.RclonePath, config.RcloneRemote, cancellationToken);
                if (!remoteValid)
                {
                    _logger.LogError($"[Pre-flight] Rclone remote validation failed: {remoteMsg}");
                    throw new InvalidOperationException($"Rclone remote '{config.RcloneRemote}' is unreachable or invalid: {remoteMsg}");
                }
                _logger.LogSuccess($"[Pre-flight] Rclone remote verified: {remoteMsg}");

                // --- VM DISCOVERY & SELECTION ---
                List<string> targetVms = ResolveTargetVms(selectedVms, config.PredefinedVms);

                if (targetVms.Count == 0 && config.BackupAllIfEmpty)
                {
                    _logger.LogInfo("VM list is empty. Retrieving all available VMs...");
                    targetVms = await _vmService.GetAllVirtualMachinesAsync(cancellationToken);
                }

                if (targetVms.Count == 0)
                {
                    _logger.LogWarning("No virtual machines found or selected to backup.");
                    return;
                }

                _logger.LogInfo($"Total VMs to process: {targetVms.Count} ({string.Join(", ", targetVms)})");

                // Ensure local temp folder exists
                if (!Directory.Exists(currentBackupTempRoot))
                {
                    Directory.CreateDirectory(currentBackupTempRoot);
                }

                // Prepare remote target path with current date
                string rcloneRemote = config.RcloneRemote;
                if (!rcloneRemote.EndsWith(currentDate, StringComparison.OrdinalIgnoreCase))
                {
                    rcloneRemote = $"{rcloneRemote.TrimEnd('\\', '/')}/{currentDate}";
                }

                int completedCount = 0;

                for (int i = 0; i < targetVms.Count; i++)
                {
                    cancellationToken.ThrowIfCancellationRequested();

                    string vm = targetVms[i];
                    if (!TryGetVmPaths(currentBackupTempRoot, currentBackupCompressedRoot, vm, currentDate, out string vmExportPath, out string outputFile))
                    {
                        _logger.LogWarning($"Skipping VM with an unsafe or escaping name: '{vm}'.");
                        continue;
                    }

                    _logger.LogInfo($"\n[{DateTime.Now:HH:mm:ss}] Processing VM: {vm}");

                    ReportProgress(vm, $"Processing VM {i + 1} of {targetVms.Count}: {vm}", completedCount, targetVms.Count);

                    // 1. Live Export
                    _logger.LogInfo("-> Exporting VM (Online)...");
                    bool exportSuccess = false;
                    try
                    {
                        exportSuccess = await _vmService.ExportVmAsync(
                            vm,
                            vmExportPath,
                            line => _logger.LogInfo($"[Export] {line}"),
                            err => _logger.LogError($"[Export] {err}"),
                            cancellationToken
                        );
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning($"-> ERROR exporting VM {vm}. Skipping to next. Error: {ex.Message}");
                        continue;
                    }

                    if (!exportSuccess)
                    {
                        _logger.LogWarning($"-> ERROR exporting VM {vm}. Skipping to next.");
                        continue;
                    }

                    _logger.LogSuccess("-> Export completed successfully.");

                    // 2. Compression via 7-Zip/PeaZip or fallback
                    _logger.LogInfo("-> Compressing files...");
                    bool compressionSuccess = await _compressionService.CompressAsync(
                        vmExportPath,
                        outputFile,
                        config.SevenZipPath,
                        line => _logger.LogInfo($"[7z] {line}"),
                        err => _logger.LogWarning($"[7z] {err}"),
                        cancellationToken
                    );

                    if (compressionSuccess)
                    {
                        _logger.LogSuccess($"-> Compression completed: {outputFile}");
                    }
                    else
                    {
                        _logger.LogWarning($"-> Compression returned warnings or non-zero exit for VM {vm}. Proceeding to upload...");
                    }

                    // 3. Upload to OneDrive via Rclone
                    _logger.LogInfo("-> Starting upload to OneDrive via Rclone...");
                    try
                    {
                        await _uploadService.UploadFilesAsync(
                            outputFile,
                            config.RclonePath,
                            rcloneRemote,
                            line => _logger.LogInfo(line),
                            err => _logger.LogWarning(err),
                            cancellationToken
                        );
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError($"-> ERROR during cloud upload for VM {vm}: {ex.Message}");
                    }

                    // Clean up temp export directory if needed
                    try
                    {
                        if (Directory.Exists(vmExportPath))
                        {
                            Directory.Delete(vmExportPath, recursive: true);
                        }
                    }
                    catch
                    {
                        // Ignore cleanup errors
                    }

                    completedCount++;
                    ReportProgress(vm, $"Completed VM {i + 1} of {targetVms.Count}: {vm}", completedCount, targetVms.Count);
                }

                _logger.LogInfo("\n=========================================================");
                _logger.LogInfo($"Backup process finished at: {DateTime.Now}");
                _logger.LogInfo("=========================================================");
            }
            finally
            {
                _logger.EndSession();
            }
        }

        private void ReportProgress(string vmName, string step, int completed, int total)
        {
            ProgressChanged?.Invoke(new BackupProgressReport
            {
                CurrentVmName = vmName,
                CurrentStepDescription = step,
                CompletedVms = completed,
                TotalVms = total
            });
        }

        internal static List<string> ResolveTargetVms(List<string>? selectedVms, List<string>? predefinedVms)
        {
            if (selectedVms != null && selectedVms.Count > 0)
            {
                return selectedVms;
            }

            if (predefinedVms != null && predefinedVms.Count > 0)
            {
                return predefinedVms;
            }

            return new List<string>();
        }

        private static readonly SearchValues<char> InvalidFileNameChars = SearchValues.Create(Path.GetInvalidFileNameChars());
        private static readonly SearchValues<char> PathSpecifierChars = SearchValues.Create("/\\:");

        internal static string NormalizeBackupRoot(string destination)
        {
            string drivePart = destination.TrimEnd('\\', '/');
            if (drivePart.Length == 2 && drivePart[1] == ':')
            {
                return Path.Join(drivePart + Path.DirectorySeparatorChar, "backup");
            }

            return destination;
        }

        internal static (string TempRoot, string CompressedRoot) GetBackupRoots(string backupRoot, string currentDate)
        {
            return (Path.Join(backupRoot, "temp", currentDate), Path.Join(backupRoot, "compressed"));
        }

        internal static string GetLogFilePath(string logDirectory, string currentDate)
        {
            return Path.Join(logDirectory, $"{currentDate}.log");
        }

        internal static bool IsSafeVmName(string? vmName)
        {
            if (string.IsNullOrWhiteSpace(vmName) || vmName == "." || vmName == "..")
            {
                return false;
            }

            // A VM name is used as a single path segment. Reject invalid file-name
            // characters and anything that could act as a path separator or drive
            // specifier, so Path.Join can never escape the backup root.
            return !vmName.AsSpan().ContainsAny(InvalidFileNameChars)
                && !vmName.AsSpan().ContainsAny(PathSpecifierChars);
        }

        internal static bool IsContainedInDirectory(string candidatePath, string rootDirectory)
        {
            string root = Path.GetFullPath(rootDirectory)
                .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                + Path.DirectorySeparatorChar;
            string fullCandidate = Path.GetFullPath(candidatePath);
            return fullCandidate.StartsWith(root, StringComparison.OrdinalIgnoreCase);
        }

        internal static bool TryGetVmPaths(
            string tempRoot,
            string compressedRoot,
            string vmName,
            string currentDate,
            out string exportPath,
            out string outputFile)
        {
            exportPath = string.Empty;
            outputFile = string.Empty;

            if (!IsSafeVmName(vmName))
            {
                return false;
            }

            string candidateExportPath = Path.Join(tempRoot, vmName);
            string candidateOutputFile = Path.Join(compressedRoot, vmName, $"{vmName}-{currentDate}");

            // Defense in depth: even with a validated name, never operate outside the backup roots.
            if (!IsContainedInDirectory(candidateExportPath, tempRoot) ||
                !IsContainedInDirectory(candidateOutputFile, compressedRoot))
            {
                return false;
            }

            exportPath = candidateExportPath;
            outputFile = candidateOutputFile;
            return true;
        }
    }
}
