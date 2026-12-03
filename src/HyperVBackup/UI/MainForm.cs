using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using HyperVBackup.Models;
using HyperVBackup.Services;

namespace HyperVBackup.UI
{
    public partial class MainForm : Form
    {
        private readonly IConfigService _configService;
        private readonly IToolDetectorService _detectorService;
        private readonly IToolProvisioningService _provisioningService;
        private readonly IVmService _vmService;
        private readonly IBackupEngine _backupEngine;
        private readonly ILoggerService _loggerService;
        private readonly IPathValidationService _pathValidationService;
        private readonly ICompressionService _compressionService;
        private readonly ICloudUploadService _uploadService;

        private BackupConfig _config = new();
        private CancellationTokenSource? _backupCts;
        private bool _isBusy = false;

        public MainForm()
        {
            InitializeComponent();

            _configService = new ConfigService();
            _detectorService = new ToolDetectorService();
            _provisioningService = new ToolProvisioningService(_configService);
            _vmService = new HyperVVmService();
            _loggerService = new LoggerService();
            _pathValidationService = new PathValidationService();
            _compressionService = new CompressionService();
            _uploadService = new RcloneUploadService();

            _backupEngine = new BackupEngine(
                _vmService,
                _compressionService,
                _uploadService,
                _loggerService,
                _configService,
                _pathValidationService
            );

            // Subscribe to events
            _loggerService.LogEntryAdded += OnLogEntryAdded;
            _backupEngine.ProgressChanged += OnBackupProgressChanged;

            // Wire UI Event Handlers
            Load += MainForm_Load;
            FormClosing += MainForm_FormClosing;

            btnSelectAllVms.Click += (s, e) => SetAllVmChecks(true);
            btnDeselectAllVms.Click += (s, e) => SetAllVmChecks(false);
            btnRefreshVms.Click += async (s, e) => await RefreshVmListAsync();

            btnBrowseDrive.Click += BtnBrowseDrive_Click;
            btnBrowseSevenZip.Click += BtnBrowseSevenZip_Click;
            btnBrowseRclone.Click += BtnBrowseRclone_Click;

            btnDetectSevenZip.Click += async (s, e) => await DetectOrProvisionSevenZipAsync();
            btnDetectRclone.Click += async (s, e) => await DetectOrProvisionRcloneAsync();

            btnSaveConfig.Click += (s, e) => SaveCurrentConfig();

            btnStartBackup.Click += async (s, e) => await StartBackupAsync();
            btnCancelBackup.Click += BtnCancelBackup_Click;

            btnOpenLog.Click += BtnOpenLog_Click;
            btnOpenFolder.Click += BtnOpenFolder_Click;
            btnClearLog.Click += (s, e) => txtLogOutput.Clear();
        }

        private async void MainForm_Load(object? sender, EventArgs e)
        {
            LoadConfigAndPopulateFields();
            await RefreshVmListAsync();
        }

        private void MainForm_FormClosing(object? sender, FormClosingEventArgs e)
        {
            if (_isBusy)
            {
                var result = MessageBox.Show(
                    "A backup operation is currently running. Do you want to cancel the backup and exit?",
                    "Confirmation",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Warning);

                if (result == DialogResult.Yes)
                {
                    _backupCts?.Cancel();
                }
                else
                {
                    e.Cancel = true;
                    return;
                }
            }

            SaveCurrentConfig(silent: true);
        }

        private void LoadConfigAndPopulateFields()
        {
            _config = _configService.LoadConfig();

            txtBackupDrive.Text = !string.IsNullOrWhiteSpace(_config.BackupDestination)
                ? _config.BackupDestination
                : _configService.DefaultBackupFolderPath;

            txtSevenZipPath.Text = _config.SevenZipPath;
            txtRclonePath.Text = _config.RclonePath;
            txtRcloneRemote.Text = _config.RcloneRemote;
            chkBackupAllIfEmpty.Checked = _config.BackupAllIfEmpty;

            _loggerService.LogInfo($"Configuration loaded from: {_configService.ConfigFilePath}");
            _loggerService.LogInfo($"Backup Target: {txtBackupDrive.Text}");
            _loggerService.LogInfo($"Rclone Remote: {_config.RcloneRemote}");

            // Auto-detect missing external binaries on launch only if they were not specified in config.json
            if (string.IsNullOrWhiteSpace(txtSevenZipPath.Text))
            {
                string? detected7z = _detectorService.DetectSevenZip();
                if (!string.IsNullOrEmpty(detected7z))
                {
                    txtSevenZipPath.Text = detected7z;
                }
            }

            if (string.IsNullOrWhiteSpace(txtRclonePath.Text))
            {
                string? detectedRclone = _detectorService.DetectRclone();
                if (!string.IsNullOrEmpty(detectedRclone))
                {
                    txtRclonePath.Text = detectedRclone;
                }
            }
        }

        private void SaveCurrentConfig(bool silent = false)
        {
            try
            {
                _config.BackupDestination = txtBackupDrive.Text.Trim();
                _config.SevenZipPath = txtSevenZipPath.Text.Trim();
                _config.RclonePath = txtRclonePath.Text.Trim();
                _config.RcloneRemote = txtRcloneRemote.Text.Trim();
                _config.BackupAllIfEmpty = chkBackupAllIfEmpty.Checked;

                // Save selected VMs
                var selected = chkListVms.CheckedItems.Cast<string>().ToList();
                _config.PredefinedVms = selected;

                _configService.SaveConfig(_config);

                if (!silent)
                {
                    MessageBox.Show(
                        $"Configuration saved successfully!\nLocation: {_configService.ConfigFilePath}",
                        "Configuration Saved",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information);
                }
            }
            catch (Exception ex)
            {
                if (!silent)
                {
                    MessageBox.Show($"Failed to save configuration: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private async Task RefreshVmListAsync()
        {
            btnRefreshVms.Enabled = false;
            lblStatus.Text = "Status: Refreshing virtual machine list...";

            try
            {
                var vms = await _vmService.GetAllVirtualMachinesAsync(CancellationToken.None);
                
                chkListVms.Items.Clear();
                foreach (var vm in vms)
                {
                    bool shouldCheck = _config.PredefinedVms.Contains(vm) || 
                                       (_config.PredefinedVms.Count == 0 && _config.BackupAllIfEmpty);
                    chkListVms.Items.Add(vm, shouldCheck);
                }

                _loggerService.LogInfo($"Retrieved {vms.Count} virtual machines from Hyper-V.");
                lblStatus.Text = $"Status: {vms.Count} VMs found.";
            }
            catch (Exception ex)
            {
                _loggerService.LogWarning($"Failed to enumerate Hyper-V VMs: {ex.Message}");
                lblStatus.Text = "Status: Failed to retrieve VMs (ensure Hyper-V PowerShell module is available).";
            }
            finally
            {
                btnRefreshVms.Enabled = !_isBusy;
            }
        }

        private void SetAllVmChecks(bool isChecked)
        {
            for (int i = 0; i < chkListVms.Items.Count; i++)
            {
                chkListVms.SetItemChecked(i, isChecked);
            }
        }

        private async Task DetectOrProvisionSevenZipAsync(bool silent = false)
        {
            string? found = _detectorService.DetectSevenZip();
            if (!string.IsNullOrEmpty(found))
            {
                txtSevenZipPath.Text = found;
                if (!silent)
                {
                    MessageBox.Show($"Found 7-Zip at:\n{found}", "Detection Succeeded", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                return;
            }

            if (!silent)
            {
                var prompt = MessageBox.Show(
                    "7-Zip was not found in Program Files or ProgramData.\n\nWould you like to automatically download and verify 7-Zip from the official website (https://www.7-zip.org)?",
                    "7-Zip Not Found",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question);

                if (prompt == DialogResult.Yes)
                {
                    try
                    {
                        lblStatus.Text = "Status: Downloading and verifying 7-Zip...";
                        _loggerService.LogInfo("[Setup] Starting 7-Zip download and integrity check...");
                        string path = await _provisioningService.EnsureSevenZipAsync(line => _loggerService.LogInfo($"[Setup] {line}"), CancellationToken.None);
                        txtSevenZipPath.Text = path;
                        SaveCurrentConfig(silent: true);
                        MessageBox.Show($"7-Zip was successfully downloaded and verified at:\n{path}", "Setup Completed", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        lblStatus.Text = "Status: 7-Zip ready.";
                    }
                    catch (Exception ex)
                    {
                        _loggerService.LogError($"[Setup] Failed to download 7-Zip: {ex.Message}");
                        MessageBox.Show($"Failed to download 7-Zip: {ex.Message}", "Download Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        lblStatus.Text = "Status: 7-Zip setup failed.";
                    }
                }
            }
        }

        private async Task DetectOrProvisionRcloneAsync(bool silent = false)
        {
            string? found = _detectorService.DetectRclone();
            if (!string.IsNullOrEmpty(found))
            {
                txtRclonePath.Text = found;
                if (!silent)
                {
                    MessageBox.Show($"Found Rclone at:\n{found}", "Detection Succeeded", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                return;
            }

            if (!silent)
            {
                var prompt = MessageBox.Show(
                    "Rclone was not found in Program Files or ProgramData.\n\nWould you like to automatically download and verify Rclone from the official site (https://downloads.rclone.org)?",
                    "Rclone Not Found",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question);

                if (prompt == DialogResult.Yes)
                {
                    try
                    {
                        lblStatus.Text = "Status: Downloading and verifying Rclone...";
                        _loggerService.LogInfo("[Setup] Starting Rclone download and SHA-256 integrity check...");
                        string path = await _provisioningService.EnsureRcloneAsync(line => _loggerService.LogInfo($"[Setup] {line}"), CancellationToken.None);
                        txtRclonePath.Text = path;
                        SaveCurrentConfig(silent: true);
                        MessageBox.Show($"Rclone was successfully downloaded and verified at:\n{path}", "Setup Completed", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        lblStatus.Text = "Status: Rclone ready.";
                    }
                    catch (Exception ex)
                    {
                        _loggerService.LogError($"[Setup] Failed to download Rclone: {ex.Message}");
                        MessageBox.Show($"Failed to download Rclone: {ex.Message}", "Download Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        lblStatus.Text = "Status: Rclone setup failed.";
                    }
                }
            }
        }

        private void BtnBrowseDrive_Click(object? sender, EventArgs e)
        {
            using var dialog = new FolderBrowserDialog
            {
                Description = "Select Local Backup Destination Folder or Drive (Default: %ProgramData%\\Orih Tech\\HyperVBackup\\backups)",
                UseDescriptionForTitle = true,
                SelectedPath = Directory.Exists(txtBackupDrive.Text.Trim()) ? txtBackupDrive.Text.Trim() : _configService.DefaultBackupFolderPath
            };

            if (dialog.ShowDialog(this) == DialogResult.OK)
            {
                string path = dialog.SelectedPath;
                txtBackupDrive.Text = path;
            }
        }

        private void BtnBrowseSevenZip_Click(object? sender, EventArgs e)
        {
            using var dialog = new OpenFileDialog
            {
                Title = "Select 7-Zip or PeaZip 7z.exe Binary",
                Filter = "Executable Files (*.exe)|*.exe|All Files (*.*)|*.*",
                FileName = "7z.exe"
            };

            if (dialog.ShowDialog(this) == DialogResult.OK)
            {
                string? reason = _pathValidationService.GetUnsafePathReason(dialog.FileName);
                if (reason != null)
                {
                    var result = MessageBox.Show(
                        $"Security Notice:\n\n{reason}\n\nSelected path:\n{dialog.FileName}\n\nDo you want to use this binary anyway?",
                        "Security Warning",
                        MessageBoxButtons.YesNo,
                        MessageBoxIcon.Warning);

                    if (result != DialogResult.Yes)
                    {
                        return;
                    }
                }

                txtSevenZipPath.Text = dialog.FileName;
            }
        }

        private void BtnBrowseRclone_Click(object? sender, EventArgs e)
        {
            using var dialog = new OpenFileDialog
            {
                Title = "Select Rclone Binary (rclone.exe)",
                Filter = "Executable Files (rclone.exe;*.exe)|rclone.exe;*.exe|All Files (*.*)|*.*",
                FileName = "rclone.exe"
            };

            if (dialog.ShowDialog(this) == DialogResult.OK)
            {
                string? reason = _pathValidationService.GetUnsafePathReason(dialog.FileName);
                if (reason != null)
                {
                    var result = MessageBox.Show(
                        $"Security Notice:\n\n{reason}\n\nSelected path:\n{dialog.FileName}\n\nDo you want to use this binary anyway?",
                        "Security Warning",
                        MessageBoxButtons.YesNo,
                        MessageBoxIcon.Warning);

                    if (result != DialogResult.Yes)
                    {
                        return;
                    }
                }

                txtRclonePath.Text = dialog.FileName;
            }
        }

        private async Task StartBackupAsync()
        {
            if (_isBusy) return;

            // 1. Validate destination path
            string backupDestination = txtBackupDrive.Text.Trim();
            if (string.IsNullOrWhiteSpace(backupDestination))
            {
                backupDestination = _configService.DefaultBackupFolderPath;
                txtBackupDrive.Text = backupDestination;
            }

            if (!_pathValidationService.IsBackupDestinationValid(backupDestination))
            {
                MessageBox.Show(
                    $"Invalid backup destination path: '{backupDestination}'.\nPlease provide a valid folder path or drive root (e.g. 'F:' or '{_configService.DefaultBackupFolderPath}').",
                    "Validation Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                return;
            }

            // 2. Validate Rclone Path (or offer auto-download)
            string rclonePath = txtRclonePath.Text.Trim();
            if (string.IsNullOrWhiteSpace(rclonePath) || !File.Exists(rclonePath))
            {
                var prompt = MessageBox.Show(
                    "Rclone executable was not found.\n\nWould you like to automatically download and verify Rclone from official release sources before starting the backup?",
                    "Rclone Missing",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question);

                if (prompt == DialogResult.Yes)
                {
                    try
                    {
                        lblStatus.Text = "Status: Downloading Rclone...";
                        rclonePath = await _provisioningService.EnsureRcloneAsync(line => _loggerService.LogInfo($"[Setup] {line}"), CancellationToken.None);
                        txtRclonePath.Text = rclonePath;
                        _config.RclonePath = rclonePath;
                        SaveCurrentConfig(silent: true);
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"Failed to download Rclone: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        return;
                    }
                }
                else
                {
                    return;
                }
            }

            // 3. Validate Rclone Remote Name
            string rcloneRemote = txtRcloneRemote.Text.Trim();
            if (string.IsNullOrWhiteSpace(rcloneRemote))
            {
                MessageBox.Show(
                    "Please specify a valid Rclone remote destination (e.g. 'onedrive-backup:Backups_HyperV').",
                    "Validation Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                return;
            }

            // Collect selected VMs
            var selectedVms = chkListVms.CheckedItems.Cast<string>().ToList();
            if (selectedVms.Count == 0 && !chkBackupAllIfEmpty.Checked)
            {
                MessageBox.Show("No virtual machines selected for backup. Please select at least one VM or check 'Backup all VMs if none are selected'.", "No VMs Selected", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            SaveCurrentConfig(silent: true);

            SetBusyState(true);
            _backupCts = new CancellationTokenSource();
            prgOverall.Value = 0;
            lblStatus.Text = "Status: Performing pre-flight checks...";

            try
            {
                await _backupEngine.RunBackupAsync(_config, selectedVms, _backupCts.Token);
                lblStatus.Text = "Status: Backup completed successfully!";
                prgOverall.Value = 100;
                MessageBox.Show("Backup process completed successfully!", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (OperationCanceledException)
            {
                _loggerService.LogWarning("Backup process was cancelled by the user.");
                lblStatus.Text = "Status: Backup cancelled.";
            }
            catch (Exception ex)
            {
                _loggerService.LogError($"Backup process failed: {ex.Message}");
                lblStatus.Text = $"Status: Error - {ex.Message}";
                MessageBox.Show($"Backup process failed:\n{ex.Message}", "Backup Failed", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                SetBusyState(false);
                _backupCts?.Dispose();
                _backupCts = null;
            }
        }

        private void BtnCancelBackup_Click(object? sender, EventArgs e)
        {
            if (_isBusy && _backupCts != null && !_backupCts.IsCancellationRequested)
            {
                var result = MessageBox.Show("Are you sure you want to cancel the active backup operation?", "Cancel Backup", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                if (result == DialogResult.Yes)
                {
                    btnCancelBackup.Enabled = false;
                    lblStatus.Text = "Status: Cancelling backup...";
                    _backupCts.Cancel();
                }
            }
        }

        private void BtnOpenLog_Click(object? sender, EventArgs e)
        {
            string? logFile = _loggerService.CurrentLogFilePath;
            if (string.IsNullOrEmpty(logFile) || !File.Exists(logFile))
            {
                // Check ProgramData logs directory
                if (Directory.Exists(_configService.LogsFolderPath))
                {
                    var latestLog = Directory.GetFiles(_configService.LogsFolderPath, "*.log")
                        .OrderByDescending(f => File.GetLastWriteTime(f))
                        .FirstOrDefault();

                    if (!string.IsNullOrEmpty(latestLog))
                    {
                        logFile = latestLog;
                    }
                }

                // Check backup destination log directory if not found in ProgramData
                if (string.IsNullOrEmpty(logFile) || !File.Exists(logFile))
                {
                    string backupDest = txtBackupDrive.Text.Trim();
                    if (Directory.Exists(backupDest))
                    {
                        var latestLog = Directory.GetFiles(backupDest, "*.log", SearchOption.AllDirectories)
                            .OrderByDescending(f => File.GetLastWriteTime(f))
                            .FirstOrDefault();

                        if (!string.IsNullOrEmpty(latestLog))
                        {
                            logFile = latestLog;
                        }
                    }
                }
            }

            if (!string.IsNullOrEmpty(logFile) && File.Exists(logFile))
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = logFile,
                    UseShellExecute = true
                });
            }
            else
            {
                MessageBox.Show("No log file found yet.", "Information", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        private void BtnOpenFolder_Click(object? sender, EventArgs e)
        {
            string backupDest = txtBackupDrive.Text.Trim();
            if (string.IsNullOrWhiteSpace(backupDest))
            {
                backupDest = _configService.DefaultBackupFolderPath;
            }

            string targetFolder = backupDest;
            if (backupDest.Length == 2 && backupDest[1] == ':')
            {
                targetFolder = Path.Combine(backupDest + Path.DirectorySeparatorChar, "backup");
            }

            if (!Directory.Exists(targetFolder))
            {
                if (Directory.Exists(backupDest))
                {
                    targetFolder = backupDest;
                }
                else if (Directory.Exists(_configService.DefaultBackupFolderPath))
                {
                    targetFolder = _configService.DefaultBackupFolderPath;
                }
                else
                {
                    MessageBox.Show($"Backup destination folder '{targetFolder}' does not exist yet.", "Folder Not Found", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
            }

            Process.Start(new ProcessStartInfo
            {
                FileName = targetFolder,
                UseShellExecute = true
            });
        }

        private void SetBusyState(bool isBusy)
        {
            _isBusy = isBusy;
            btnStartBackup.Enabled = !isBusy;
            btnCancelBackup.Enabled = isBusy;
            btnRefreshVms.Enabled = !isBusy;
            btnSaveConfig.Enabled = !isBusy;
            btnBrowseDrive.Enabled = !isBusy;
            btnBrowseSevenZip.Enabled = !isBusy;
            btnBrowseRclone.Enabled = !isBusy;
            btnDetectSevenZip.Enabled = !isBusy;
            btnDetectRclone.Enabled = !isBusy;
            txtBackupDrive.ReadOnly = isBusy;
            txtSevenZipPath.ReadOnly = isBusy;
            txtRclonePath.ReadOnly = isBusy;
            txtRcloneRemote.ReadOnly = isBusy;
            chkListVms.Enabled = !isBusy;
            btnSelectAllVms.Enabled = !isBusy;
            btnDeselectAllVms.Enabled = !isBusy;
            chkBackupAllIfEmpty.Enabled = !isBusy;
        }

        private void OnBackupProgressChanged(BackupProgressReport report)
        {
            if (InvokeRequired)
            {
                BeginInvoke(new Action(() => OnBackupProgressChanged(report)));
                return;
            }

            prgOverall.Value = Math.Clamp(report.Percentage, 0, 100);
            lblStatus.Text = $"Status: [{report.Percentage}%] {report.CurrentStepDescription}";
        }

        private void OnLogEntryAdded(LogEntry entry)
        {
            if (InvokeRequired)
            {
                BeginInvoke(new Action(() => OnLogEntryAdded(entry)));
                return;
            }

            Color logColor = entry.Level switch
            {
                LogLevel.Success => Color.FromArgb(100, 255, 100),
                LogLevel.Warning => Color.FromArgb(255, 215, 0),
                LogLevel.Error => Color.FromArgb(255, 90, 90),
                _ => Color.FromArgb(220, 220, 220)
            };

            txtLogOutput.SelectionStart = txtLogOutput.TextLength;
            txtLogOutput.SelectionLength = 0;
            txtLogOutput.SelectionColor = Color.FromArgb(140, 160, 180);
            txtLogOutput.AppendText($"[{entry.Timestamp:HH:mm:ss}] ");

            txtLogOutput.SelectionColor = logColor;
            txtLogOutput.AppendText($"{entry.Message}\n");
            txtLogOutput.ScrollToCaret();
        }
    }
}
