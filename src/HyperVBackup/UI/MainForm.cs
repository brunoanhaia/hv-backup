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
        private readonly IVmService _vmService;
        private readonly IBackupEngine _backupEngine;
        private readonly ILoggerService _loggerService;
        private readonly IPathValidationService _pathValidationService;

        private BackupConfig _config = new();
        private CancellationTokenSource? _backupCts;
        private bool _isBusy = false;

        public MainForm()
        {
            InitializeComponent();

            _configService = new ConfigService();
            _detectorService = new ToolDetectorService();
            _vmService = new HyperVVmService();
            _loggerService = new LoggerService();
            _pathValidationService = new PathValidationService();

            var compressionService = new CompressionService();
            var uploadService = new RcloneUploadService();
            _backupEngine = new BackupEngine(
                _vmService,
                compressionService,
                uploadService,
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

            btnDetectSevenZip.Click += (s, e) => DetectSevenZip();
            btnDetectRclone.Click += (s, e) => DetectRclone();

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

            txtBackupDrive.Text = _config.BackupDrive;
            txtSevenZipPath.Text = _config.SevenZipPath;
            txtRclonePath.Text = _config.RclonePath;
            txtRcloneRemote.Text = _config.RcloneRemote;
            chkBackupAllIfEmpty.Checked = _config.BackupAllIfEmpty;

            // Auto-detect missing external binaries on first launch if empty
            if (string.IsNullOrWhiteSpace(txtSevenZipPath.Text))
            {
                DetectSevenZip(silent: true);
            }

            if (string.IsNullOrWhiteSpace(txtRclonePath.Text))
            {
                DetectRclone(silent: true);
            }
        }

        private void SaveCurrentConfig(bool silent = false)
        {
            try
            {
                _config.BackupDrive = txtBackupDrive.Text.Trim();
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
                var vms = await _vmService.GetAllVirtualMachinesAsync();
                
                chkListVms.Items.Clear();
                foreach (var vm in vms)
                {
                    bool shouldCheck = _config.PredefinedVms.Contains(vm) || _config.PredefinedVms.Count == 0;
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

        private void DetectSevenZip(bool silent = false)
        {
            string? found = _detectorService.DetectSevenZip();
            if (!string.IsNullOrEmpty(found))
            {
                txtSevenZipPath.Text = found;
                if (!silent)
                {
                    MessageBox.Show($"Found 7-Zip/PeaZip at:\n{found}", "Detection Succeeded", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            else if (!silent)
            {
                MessageBox.Show("Could not automatically locate 7-Zip or PeaZip in default installation directories. Please browse for the binary manually.", "Binary Not Found", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void DetectRclone(bool silent = false)
        {
            string? found = _detectorService.DetectRclone();
            if (!string.IsNullOrEmpty(found))
            {
                txtRclonePath.Text = found;
                if (!silent)
                {
                    MessageBox.Show($"Found Rclone at:\n{found}", "Detection Succeeded", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            else if (!silent)
            {
                MessageBox.Show("Could not automatically locate rclone.exe in default folders. Please browse for rclone.exe manually.", "Binary Not Found", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void BtnBrowseDrive_Click(object? sender, EventArgs e)
        {
            using var dialog = new FolderBrowserDialog
            {
                Description = "Select Local Backup Destination Drive Root (e.g. F:)",
                UseDescriptionForTitle = true
            };

            if (dialog.ShowDialog(this) == DialogResult.OK)
            {
                string path = dialog.SelectedPath;
                string root = Path.GetPathRoot(path) ?? path;
                string candidateDrive = root.TrimEnd('\\', '/');

                if (_pathValidationService.IsBackupDriveValid(candidateDrive))
                {
                    txtBackupDrive.Text = candidateDrive;
                }
                else
                {
                    txtBackupDrive.Text = candidateDrive;
                    MessageBox.Show(
                        $"The selected location '{path}' will be targeted as drive root '{candidateDrive}'. Ensure this is a valid drive letter (e.g. 'F:').",
                        "Drive Notice",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information);
                }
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

            // Validate configuration
            string backupDrive = txtBackupDrive.Text.Trim();
            if (string.IsNullOrWhiteSpace(backupDrive))
            {
                MessageBox.Show("Please specify a valid Backup Drive (e.g. 'F:').", "Validation Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (!_pathValidationService.IsBackupDriveValid(backupDrive))
            {
                MessageBox.Show(
                    $"Invalid backup drive format: '{backupDrive}'.\nPlease provide a single-letter drive root such as 'F:' or 'D:'.",
                    "Validation Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                return;
            }

            string rclonePath = txtRclonePath.Text.Trim();
            if (string.IsNullOrWhiteSpace(rclonePath) || !File.Exists(rclonePath))
            {
                var promptResult = MessageBox.Show(
                    $"Rclone binary was not found at '{rclonePath}'. Cloud upload will fail.\nDo you want to proceed anyway?",
                    "Rclone Missing",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Warning);

                if (promptResult != DialogResult.Yes)
                {
                    return;
                }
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
                _loggerService.LogError($"Backup process failed with error: {ex.Message}");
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
                // Check default ProgramData logs directory first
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

                // Check backup root log directory if not found in ProgramData
                if (string.IsNullOrEmpty(logFile) || !File.Exists(logFile))
                {
                    string backupDrive = txtBackupDrive.Text.Trim();
                    string backupRoot = Path.Combine(backupDrive + Path.DirectorySeparatorChar, "backup");
                    if (Directory.Exists(backupRoot))
                    {
                        var latestLog = Directory.GetFiles(backupRoot, "*.log")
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
            string backupDrive = txtBackupDrive.Text.Trim();
            string backupRoot = Path.Combine(backupDrive + Path.DirectorySeparatorChar, "backup");

            if (!Directory.Exists(backupRoot))
            {
                if (Directory.Exists(backupDrive))
                {
                    backupRoot = backupDrive;
                }
                else
                {
                    MessageBox.Show($"Backup path '{backupRoot}' does not exist yet.", "Folder Not Found", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
            }

            Process.Start(new ProcessStartInfo
            {
                FileName = backupRoot,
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
