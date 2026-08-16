namespace HyperVBackup.UI
{
    partial class MainForm
    {
        private System.ComponentModel.IContainer components = null;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        private void InitializeComponent()
        {
            tableLayoutPanelMain = new TableLayoutPanel();
            panelHeader = new Panel();
            lblHeaderSubtitle = new Label();
            lblHeaderTitle = new Label();
            splitContainerTop = new SplitContainer();
            grpVms = new GroupBox();
            chkListVms = new CheckedListBox();
            pnlVmButtons = new Panel();
            chkBackupAllIfEmpty = new CheckBox();
            btnRefreshVms = new Button();
            btnDeselectAllVms = new Button();
            btnSelectAllVms = new Button();
            grpSettings = new GroupBox();
            btnSaveConfig = new Button();
            txtRcloneRemote = new TextBox();
            lblRcloneRemote = new Label();
            btnDetectRclone = new Button();
            btnBrowseRclone = new Button();
            txtRclonePath = new TextBox();
            lblRclone = new Label();
            btnDetectSevenZip = new Button();
            btnBrowseSevenZip = new Button();
            txtSevenZipPath = new TextBox();
            lblSevenZip = new Label();
            btnBrowseDrive = new Button();
            txtBackupDrive = new TextBox();
            lblBackupDrive = new Label();
            grpExecution = new GroupBox();
            btnOpenFolder = new Button();
            btnOpenLog = new Button();
            btnCancelBackup = new Button();
            btnStartBackup = new Button();
            lblStatus = new Label();
            prgOverall = new ProgressBar();
            grpLog = new GroupBox();
            btnClearLog = new Button();
            txtLogOutput = new RichTextBox();
            tableLayoutPanelMain.SuspendLayout();
            panelHeader.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)splitContainerTop).BeginInit();
            splitContainerTop.Panel1.SuspendLayout();
            splitContainerTop.Panel2.SuspendLayout();
            splitContainerTop.SuspendLayout();
            grpVms.SuspendLayout();
            pnlVmButtons.SuspendLayout();
            grpSettings.SuspendLayout();
            grpExecution.SuspendLayout();
            grpLog.SuspendLayout();
            SuspendLayout();
            // 
            // tableLayoutPanelMain
            // 
            tableLayoutPanelMain.ColumnCount = 1;
            tableLayoutPanelMain.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            tableLayoutPanelMain.Controls.Add(panelHeader, 0, 0);
            tableLayoutPanelMain.Controls.Add(splitContainerTop, 0, 1);
            tableLayoutPanelMain.Controls.Add(grpExecution, 0, 2);
            tableLayoutPanelMain.Controls.Add(grpLog, 0, 3);
            tableLayoutPanelMain.Dock = DockStyle.Fill;
            tableLayoutPanelMain.Location = new Point(0, 0);
            tableLayoutPanelMain.Margin = new Padding(5, 5, 5, 5);
            tableLayoutPanelMain.Name = "tableLayoutPanelMain";
            tableLayoutPanelMain.Padding = new Padding(14, 16, 14, 16);
            tableLayoutPanelMain.RowCount = 4;
            tableLayoutPanelMain.RowStyles.Add(new RowStyle(SizeType.Absolute, 80F));
            tableLayoutPanelMain.RowStyles.Add(new RowStyle(SizeType.Absolute, 360F));
            tableLayoutPanelMain.RowStyles.Add(new RowStyle(SizeType.Absolute, 127F));
            tableLayoutPanelMain.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            tableLayoutPanelMain.Size = new Size(1097, 960);
            tableLayoutPanelMain.TabIndex = 0;
            // 
            // panelHeader
            // 
            panelHeader.BackColor = Color.FromArgb(28, 54, 84);
            panelHeader.Controls.Add(lblHeaderSubtitle);
            panelHeader.Controls.Add(lblHeaderTitle);
            panelHeader.Dock = DockStyle.Fill;
            panelHeader.Location = new Point(19, 21);
            panelHeader.Margin = new Padding(5, 5, 5, 5);
            panelHeader.Name = "panelHeader";
            panelHeader.Padding = new Padding(11, 11, 11, 11);
            panelHeader.Size = new Size(1059, 70);
            panelHeader.TabIndex = 0;
            // 
            // lblHeaderSubtitle
            // 
            lblHeaderSubtitle.AutoSize = true;
            lblHeaderSubtitle.Font = new Font("Segoe UI", 9F);
            lblHeaderSubtitle.ForeColor = Color.FromArgb(200, 220, 240);
            lblHeaderSubtitle.Location = new Point(16, 41);
            lblHeaderSubtitle.Name = "lblHeaderSubtitle";
            lblHeaderSubtitle.Size = new Size(487, 20);
            lblHeaderSubtitle.TabIndex = 1;
            lblHeaderSubtitle.Text = "Automated Live Export, High-Ratio Compression & Cloud Synchronization";
            // 
            // lblHeaderTitle
            // 
            lblHeaderTitle.AutoSize = true;
            lblHeaderTitle.Font = new Font("Segoe UI Semibold", 13F, FontStyle.Bold);
            lblHeaderTitle.ForeColor = Color.White;
            lblHeaderTitle.Location = new Point(14, 8);
            lblHeaderTitle.Name = "lblHeaderTitle";
            lblHeaderTitle.Size = new Size(337, 30);
            lblHeaderTitle.TabIndex = 0;
            lblHeaderTitle.Text = "Orih Tech - Hyper-V Backup Tool";
            // 
            // splitContainerTop
            // 
            splitContainerTop.Dock = DockStyle.Fill;
            splitContainerTop.FixedPanel = FixedPanel.Panel1;
            splitContainerTop.Location = new Point(19, 101);
            splitContainerTop.Margin = new Padding(5, 5, 5, 5);
            splitContainerTop.Name = "splitContainerTop";
            // 
            // splitContainerTop.Panel1
            // 
            splitContainerTop.Panel1.Controls.Add(grpVms);
            // 
            // splitContainerTop.Panel2
            // 
            splitContainerTop.Panel2.Controls.Add(grpSettings);
            splitContainerTop.Size = new Size(1059, 350);
            splitContainerTop.SplitterDistance = 423;
            splitContainerTop.SplitterWidth = 7;
            splitContainerTop.TabIndex = 1;
            // 
            // grpVms
            // 
            grpVms.Controls.Add(chkListVms);
            grpVms.Controls.Add(pnlVmButtons);
            grpVms.Dock = DockStyle.Fill;
            grpVms.Font = new Font("Segoe UI Semibold", 9.5F, FontStyle.Bold);
            grpVms.Location = new Point(0, 0);
            grpVms.Margin = new Padding(5, 5, 5, 5);
            grpVms.Name = "grpVms";
            grpVms.Padding = new Padding(9, 11, 9, 11);
            grpVms.Size = new Size(423, 350);
            grpVms.TabIndex = 0;
            grpVms.TabStop = false;
            grpVms.Text = "Virtual Machines to Backup";
            // 
            // chkListVms
            // 
            chkListVms.CheckOnClick = true;
            chkListVms.Dock = DockStyle.Fill;
            chkListVms.Font = new Font("Segoe UI", 9F);
            chkListVms.FormattingEnabled = true;
            chkListVms.IntegralHeight = false;
            chkListVms.Location = new Point(9, 33);
            chkListVms.Margin = new Padding(3, 4, 3, 4);
            chkListVms.Name = "chkListVms";
            chkListVms.Size = new Size(405, 215);
            chkListVms.TabIndex = 0;
            // 
            // pnlVmButtons
            // 
            pnlVmButtons.Controls.Add(chkBackupAllIfEmpty);
            pnlVmButtons.Controls.Add(btnRefreshVms);
            pnlVmButtons.Controls.Add(btnDeselectAllVms);
            pnlVmButtons.Controls.Add(btnSelectAllVms);
            pnlVmButtons.Dock = DockStyle.Bottom;
            pnlVmButtons.Location = new Point(9, 248);
            pnlVmButtons.Margin = new Padding(3, 4, 3, 4);
            pnlVmButtons.Name = "pnlVmButtons";
            pnlVmButtons.Size = new Size(405, 91);
            pnlVmButtons.TabIndex = 1;
            // 
            // chkBackupAllIfEmpty
            // 
            chkBackupAllIfEmpty.AutoSize = true;
            chkBackupAllIfEmpty.Checked = true;
            chkBackupAllIfEmpty.CheckState = CheckState.Checked;
            chkBackupAllIfEmpty.Font = new Font("Segoe UI", 8.5F);
            chkBackupAllIfEmpty.Location = new Point(6, 56);
            chkBackupAllIfEmpty.Margin = new Padding(3, 4, 3, 4);
            chkBackupAllIfEmpty.Name = "chkBackupAllIfEmpty";
            chkBackupAllIfEmpty.Size = new Size(265, 24);
            chkBackupAllIfEmpty.TabIndex = 3;
            chkBackupAllIfEmpty.Text = "Backup all VMs if none are selected";
            chkBackupAllIfEmpty.UseVisualStyleBackColor = true;
            // 
            // btnRefreshVms
            // 
            btnRefreshVms.Font = new Font("Segoe UI", 8.5F);
            btnRefreshVms.Location = new Point(234, 11);
            btnRefreshVms.Margin = new Padding(3, 4, 3, 4);
            btnRefreshVms.Name = "btnRefreshVms";
            btnRefreshVms.Size = new Size(109, 36);
            btnRefreshVms.TabIndex = 2;
            btnRefreshVms.Text = "Refresh";
            btnRefreshVms.UseVisualStyleBackColor = true;
            // 
            // btnDeselectAllVms
            // 
            btnDeselectAllVms.Font = new Font("Segoe UI", 8.5F);
            btnDeselectAllVms.Location = new Point(119, 11);
            btnDeselectAllVms.Margin = new Padding(3, 4, 3, 4);
            btnDeselectAllVms.Name = "btnDeselectAllVms";
            btnDeselectAllVms.Size = new Size(109, 36);
            btnDeselectAllVms.TabIndex = 1;
            btnDeselectAllVms.Text = "Deselect All";
            btnDeselectAllVms.UseVisualStyleBackColor = true;
            // 
            // btnSelectAllVms
            // 
            btnSelectAllVms.Font = new Font("Segoe UI", 8.5F);
            btnSelectAllVms.Location = new Point(3, 11);
            btnSelectAllVms.Margin = new Padding(3, 4, 3, 4);
            btnSelectAllVms.Name = "btnSelectAllVms";
            btnSelectAllVms.Size = new Size(109, 36);
            btnSelectAllVms.TabIndex = 0;
            btnSelectAllVms.Text = "Select All";
            btnSelectAllVms.UseVisualStyleBackColor = true;
            // 
            // grpSettings
            // 
            grpSettings.Controls.Add(btnSaveConfig);
            grpSettings.Controls.Add(txtRcloneRemote);
            grpSettings.Controls.Add(lblRcloneRemote);
            grpSettings.Controls.Add(btnDetectRclone);
            grpSettings.Controls.Add(btnBrowseRclone);
            grpSettings.Controls.Add(txtRclonePath);
            grpSettings.Controls.Add(lblRclone);
            grpSettings.Controls.Add(btnDetectSevenZip);
            grpSettings.Controls.Add(btnBrowseSevenZip);
            grpSettings.Controls.Add(txtSevenZipPath);
            grpSettings.Controls.Add(lblSevenZip);
            grpSettings.Controls.Add(btnBrowseDrive);
            grpSettings.Controls.Add(txtBackupDrive);
            grpSettings.Controls.Add(lblBackupDrive);
            grpSettings.Dock = DockStyle.Fill;
            grpSettings.Font = new Font("Segoe UI Semibold", 9.5F, FontStyle.Bold);
            grpSettings.Location = new Point(0, 0);
            grpSettings.Margin = new Padding(5, 5, 5, 5);
            grpSettings.Name = "grpSettings";
            grpSettings.Padding = new Padding(11, 13, 11, 13);
            grpSettings.Size = new Size(629, 350);
            grpSettings.TabIndex = 0;
            grpSettings.TabStop = false;
            grpSettings.Text = "Settings & External Tools";
            // 
            // btnSaveConfig
            // 
            btnSaveConfig.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            btnSaveConfig.Font = new Font("Segoe UI", 8.5F);
            btnSaveConfig.Location = new Point(458, 301);
            btnSaveConfig.Margin = new Padding(3, 4, 3, 4);
            btnSaveConfig.Name = "btnSaveConfig";
            btnSaveConfig.Size = new Size(160, 40);
            btnSaveConfig.TabIndex = 13;
            btnSaveConfig.Text = "Save Configuration";
            btnSaveConfig.UseVisualStyleBackColor = true;
            // 
            // txtRcloneRemote
            // 
            txtRcloneRemote.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            txtRcloneRemote.Font = new Font("Segoe UI", 9F);
            txtRcloneRemote.Location = new Point(126, 199);
            txtRcloneRemote.Margin = new Padding(3, 4, 3, 4);
            txtRcloneRemote.Name = "txtRcloneRemote";
            txtRcloneRemote.Size = new Size(491, 27);
            txtRcloneRemote.TabIndex = 12;
            txtRcloneRemote.Text = "onedrive-backup:Backups_HyperV";
            // 
            // lblRcloneRemote
            // 
            lblRcloneRemote.AutoSize = true;
            lblRcloneRemote.Font = new Font("Segoe UI", 9F);
            lblRcloneRemote.Location = new Point(11, 203);
            lblRcloneRemote.Name = "lblRcloneRemote";
            lblRcloneRemote.Size = new Size(113, 20);
            lblRcloneRemote.TabIndex = 11;
            lblRcloneRemote.Text = "Rclone Remote:";
            // 
            // btnDetectRclone
            // 
            btnDetectRclone.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnDetectRclone.Font = new Font("Segoe UI", 8.5F);
            btnDetectRclone.Location = new Point(533, 140);
            btnDetectRclone.Margin = new Padding(3, 4, 3, 4);
            btnDetectRclone.Name = "btnDetectRclone";
            btnDetectRclone.Size = new Size(85, 35);
            btnDetectRclone.TabIndex = 10;
            btnDetectRclone.Text = "Auto";
            btnDetectRclone.UseVisualStyleBackColor = true;
            // 
            // btnBrowseRclone
            // 
            btnBrowseRclone.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnBrowseRclone.Font = new Font("Segoe UI", 8.5F);
            btnBrowseRclone.Location = new Point(441, 140);
            btnBrowseRclone.Margin = new Padding(3, 4, 3, 4);
            btnBrowseRclone.Name = "btnBrowseRclone";
            btnBrowseRclone.Size = new Size(85, 35);
            btnBrowseRclone.TabIndex = 9;
            btnBrowseRclone.Text = "Browse...";
            btnBrowseRclone.UseVisualStyleBackColor = true;
            // 
            // txtRclonePath
            // 
            txtRclonePath.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            txtRclonePath.Font = new Font("Segoe UI", 9F);
            txtRclonePath.Location = new Point(126, 143);
            txtRclonePath.Margin = new Padding(3, 4, 3, 4);
            txtRclonePath.Name = "txtRclonePath";
            txtRclonePath.Size = new Size(306, 27);
            txtRclonePath.TabIndex = 8;
            // 
            // lblRclone
            // 
            lblRclone.AutoSize = true;
            lblRclone.Font = new Font("Segoe UI", 9F);
            lblRclone.Location = new Point(11, 147);
            lblRclone.Name = "lblRclone";
            lblRclone.Size = new Size(91, 20);
            lblRclone.TabIndex = 7;
            lblRclone.Text = "Rclone Exec:";
            // 
            // btnDetectSevenZip
            // 
            btnDetectSevenZip.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnDetectSevenZip.Font = new Font("Segoe UI", 8.5F);
            btnDetectSevenZip.Location = new Point(533, 84);
            btnDetectSevenZip.Margin = new Padding(3, 4, 3, 4);
            btnDetectSevenZip.Name = "btnDetectSevenZip";
            btnDetectSevenZip.Size = new Size(85, 35);
            btnDetectSevenZip.TabIndex = 6;
            btnDetectSevenZip.Text = "Auto";
            btnDetectSevenZip.UseVisualStyleBackColor = true;
            // 
            // btnBrowseSevenZip
            // 
            btnBrowseSevenZip.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnBrowseSevenZip.Font = new Font("Segoe UI", 8.5F);
            btnBrowseSevenZip.Location = new Point(441, 84);
            btnBrowseSevenZip.Margin = new Padding(3, 4, 3, 4);
            btnBrowseSevenZip.Name = "btnBrowseSevenZip";
            btnBrowseSevenZip.Size = new Size(85, 35);
            btnBrowseSevenZip.TabIndex = 5;
            btnBrowseSevenZip.Text = "Browse...";
            btnBrowseSevenZip.UseVisualStyleBackColor = true;
            // 
            // txtSevenZipPath
            // 
            txtSevenZipPath.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            txtSevenZipPath.Font = new Font("Segoe UI", 9F);
            txtSevenZipPath.Location = new Point(126, 87);
            txtSevenZipPath.Margin = new Padding(3, 4, 3, 4);
            txtSevenZipPath.Name = "txtSevenZipPath";
            txtSevenZipPath.Size = new Size(306, 27);
            txtSevenZipPath.TabIndex = 4;
            // 
            // lblSevenZip
            // 
            lblSevenZip.AutoSize = true;
            lblSevenZip.Font = new Font("Segoe UI", 9F);
            lblSevenZip.Location = new Point(11, 91);
            lblSevenZip.Name = "lblSevenZip";
            lblSevenZip.Size = new Size(107, 20);
            lblSevenZip.TabIndex = 3;
            lblSevenZip.Text = "7-Zip / PeaZip:";
            // 
            // btnBrowseDrive
            // 
            btnBrowseDrive.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnBrowseDrive.Font = new Font("Segoe UI", 8.5F);
            btnBrowseDrive.Location = new Point(533, 28);
            btnBrowseDrive.Margin = new Padding(3, 4, 3, 4);
            btnBrowseDrive.Name = "btnBrowseDrive";
            btnBrowseDrive.Size = new Size(85, 35);
            btnBrowseDrive.TabIndex = 2;
            btnBrowseDrive.Text = "Browse...";
            btnBrowseDrive.UseVisualStyleBackColor = true;
            // 
            // txtBackupDrive
            // 
            txtBackupDrive.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            txtBackupDrive.Font = new Font("Segoe UI", 9F);
            txtBackupDrive.Location = new Point(126, 31);
            txtBackupDrive.Margin = new Padding(3, 4, 3, 4);
            txtBackupDrive.Name = "txtBackupDrive";
            txtBackupDrive.Size = new Size(397, 27);
            txtBackupDrive.TabIndex = 1;
            txtBackupDrive.Text = "F:";
            // 
            // lblBackupDrive
            // 
            lblBackupDrive.AutoSize = true;
            lblBackupDrive.Font = new Font("Segoe UI", 9F);
            lblBackupDrive.Location = new Point(11, 35);
            lblBackupDrive.Name = "lblBackupDrive";
            lblBackupDrive.Size = new Size(99, 20);
            lblBackupDrive.TabIndex = 0;
            lblBackupDrive.Text = "Backup Target:";
            // 
            // grpExecution
            // 
            grpExecution.Controls.Add(btnOpenFolder);
            grpExecution.Controls.Add(btnOpenLog);
            grpExecution.Controls.Add(btnCancelBackup);
            grpExecution.Controls.Add(btnStartBackup);
            grpExecution.Controls.Add(lblStatus);
            grpExecution.Controls.Add(prgOverall);
            grpExecution.Dock = DockStyle.Fill;
            grpExecution.Font = new Font("Segoe UI Semibold", 9.5F, FontStyle.Bold);
            grpExecution.Location = new Point(19, 461);
            grpExecution.Margin = new Padding(5, 5, 5, 5);
            grpExecution.Name = "grpExecution";
            grpExecution.Padding = new Padding(11, 8, 11, 8);
            grpExecution.Size = new Size(1059, 117);
            grpExecution.TabIndex = 2;
            grpExecution.TabStop = false;
            grpExecution.Text = "Execution & Status";
            // 
            // btnOpenFolder
            // 
            btnOpenFolder.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnOpenFolder.Font = new Font("Segoe UI", 8.5F);
            btnOpenFolder.Location = new Point(936, 27);
            btnOpenFolder.Margin = new Padding(3, 4, 3, 4);
            btnOpenFolder.Name = "btnOpenFolder";
            btnOpenFolder.Size = new Size(112, 69);
            btnOpenFolder.TabIndex = 5;
            btnOpenFolder.Text = "Open Folder";
            btnOpenFolder.UseVisualStyleBackColor = true;
            // 
            // btnOpenLog
            // 
            btnOpenLog.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnOpenLog.Font = new Font("Segoe UI", 8.5F);
            btnOpenLog.Location = new Point(817, 27);
            btnOpenLog.Margin = new Padding(3, 4, 3, 4);
            btnOpenLog.Name = "btnOpenLog";
            btnOpenLog.Size = new Size(112, 69);
            btnOpenLog.TabIndex = 4;
            btnOpenLog.Text = "Open Log";
            btnOpenLog.UseVisualStyleBackColor = true;
            // 
            // btnCancelBackup
            // 
            btnCancelBackup.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnCancelBackup.Enabled = false;
            btnCancelBackup.Font = new Font("Segoe UI", 9F);
            btnCancelBackup.Location = new Point(702, 27);
            btnCancelBackup.Margin = new Padding(3, 4, 3, 4);
            btnCancelBackup.Name = "btnCancelBackup";
            btnCancelBackup.Size = new Size(109, 69);
            btnCancelBackup.TabIndex = 3;
            btnCancelBackup.Text = "Cancel";
            btnCancelBackup.UseVisualStyleBackColor = true;
            // 
            // btnStartBackup
            // 
            btnStartBackup.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnStartBackup.BackColor = Color.FromArgb(34, 139, 34);
            btnStartBackup.FlatAppearance.BorderSize = 0;
            btnStartBackup.FlatStyle = FlatStyle.Flat;
            btnStartBackup.Font = new Font("Segoe UI Semibold", 9.5F, FontStyle.Bold);
            btnStartBackup.ForeColor = Color.White;
            btnStartBackup.Location = new Point(552, 27);
            btnStartBackup.Margin = new Padding(3, 4, 3, 4);
            btnStartBackup.Name = "btnStartBackup";
            btnStartBackup.Size = new Size(143, 69);
            btnStartBackup.TabIndex = 2;
            btnStartBackup.Text = "Start Backup";
            btnStartBackup.UseVisualStyleBackColor = false;
            // 
            // lblStatus
            // 
            lblStatus.AutoSize = true;
            lblStatus.Font = new Font("Segoe UI", 9F);
            lblStatus.Location = new Point(14, 72);
            lblStatus.Name = "lblStatus";
            lblStatus.Size = new Size(81, 20);
            lblStatus.TabIndex = 1;
            lblStatus.Text = "Status: Idle";
            // 
            // prgOverall
            // 
            prgOverall.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            prgOverall.Location = new Point(15, 31);
            prgOverall.Margin = new Padding(3, 4, 3, 4);
            prgOverall.Name = "prgOverall";
            prgOverall.Size = new Size(524, 29);
            prgOverall.TabIndex = 0;
            // 
            // grpLog
            // 
            grpLog.Controls.Add(btnClearLog);
            grpLog.Controls.Add(txtLogOutput);
            grpLog.Dock = DockStyle.Fill;
            grpLog.Font = new Font("Segoe UI Semibold", 9.5F, FontStyle.Bold);
            grpLog.Location = new Point(19, 588);
            grpLog.Margin = new Padding(5, 5, 5, 5);
            grpLog.Name = "grpLog";
            grpLog.Padding = new Padding(11, 13, 11, 13);
            grpLog.Size = new Size(1059, 351);
            grpLog.TabIndex = 3;
            grpLog.TabStop = false;
            grpLog.Text = "Real-time Log Output";
            // 
            // btnClearLog
            // 
            btnClearLog.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnClearLog.Font = new Font("Segoe UI", 8F);
            btnClearLog.Location = new Point(944, 0);
            btnClearLog.Margin = new Padding(3, 4, 3, 4);
            btnClearLog.Name = "btnClearLog";
            btnClearLog.Size = new Size(91, 31);
            btnClearLog.TabIndex = 1;
            btnClearLog.Text = "Clear Log";
            btnClearLog.UseVisualStyleBackColor = true;
            // 
            // txtLogOutput
            // 
            txtLogOutput.BackColor = Color.FromArgb(20, 20, 20);
            txtLogOutput.BorderStyle = BorderStyle.None;
            txtLogOutput.Dock = DockStyle.Fill;
            txtLogOutput.Font = new Font("Consolas", 9.25F);
            txtLogOutput.ForeColor = Color.FromArgb(220, 220, 220);
            txtLogOutput.Location = new Point(11, 35);
            txtLogOutput.Margin = new Padding(3, 4, 3, 4);
            txtLogOutput.Name = "txtLogOutput";
            txtLogOutput.ReadOnly = true;
            txtLogOutput.Size = new Size(1037, 303);
            txtLogOutput.TabIndex = 0;
            txtLogOutput.Text = "";
            // 
            // MainForm
            // 
            AutoScaleDimensions = new SizeF(8F, 20F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(1097, 960);
            Controls.Add(tableLayoutPanelMain);
            Font = new Font("Segoe UI", 9F);
            Margin = new Padding(3, 4, 3, 4);
            MinimumSize = new Size(912, 784);
            Name = "MainForm";
            StartPosition = FormStartPosition.CenterScreen;
            Text = "Orih Tech - Hyper-V Backup Utility";
            tableLayoutPanelMain.ResumeLayout(false);
            panelHeader.ResumeLayout(false);
            panelHeader.PerformLayout();
            splitContainerTop.Panel1.ResumeLayout(false);
            splitContainerTop.Panel2.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)splitContainerTop).EndInit();
            splitContainerTop.ResumeLayout(false);
            grpVms.ResumeLayout(false);
            pnlVmButtons.ResumeLayout(false);
            pnlVmButtons.PerformLayout();
            grpSettings.ResumeLayout(false);
            grpSettings.PerformLayout();
            grpExecution.ResumeLayout(false);
            grpExecution.PerformLayout();
            grpLog.ResumeLayout(false);
            ResumeLayout(false);

        }

        #endregion

        private System.Windows.Forms.TableLayoutPanel tableLayoutPanelMain;
        private System.Windows.Forms.Panel panelHeader;
        private System.Windows.Forms.Label lblHeaderTitle;
        private System.Windows.Forms.Label lblHeaderSubtitle;
        private System.Windows.Forms.SplitContainer splitContainerTop;
        private System.Windows.Forms.GroupBox grpVms;
        private System.Windows.Forms.CheckedListBox chkListVms;
        private System.Windows.Forms.Panel pnlVmButtons;
        private System.Windows.Forms.Button btnSelectAllVms;
        private System.Windows.Forms.Button btnDeselectAllVms;
        private System.Windows.Forms.Button btnRefreshVms;
        private System.Windows.Forms.CheckBox chkBackupAllIfEmpty;
        private System.Windows.Forms.GroupBox grpSettings;
        private System.Windows.Forms.Label lblBackupDrive;
        private System.Windows.Forms.TextBox txtBackupDrive;
        private System.Windows.Forms.Button btnBrowseDrive;
        private System.Windows.Forms.Label lblSevenZip;
        private System.Windows.Forms.TextBox txtSevenZipPath;
        private System.Windows.Forms.Button btnBrowseSevenZip;
        private System.Windows.Forms.Button btnDetectSevenZip;
        private System.Windows.Forms.Label lblRclone;
        private System.Windows.Forms.TextBox txtRclonePath;
        private System.Windows.Forms.Button btnBrowseRclone;
        private System.Windows.Forms.Button btnDetectRclone;
        private System.Windows.Forms.Label lblRcloneRemote;
        private System.Windows.Forms.TextBox txtRcloneRemote;
        private System.Windows.Forms.Button btnSaveConfig;
        private System.Windows.Forms.GroupBox grpExecution;
        private System.Windows.Forms.ProgressBar prgOverall;
        private System.Windows.Forms.Label lblStatus;
        private System.Windows.Forms.Button btnStartBackup;
        private System.Windows.Forms.Button btnCancelBackup;
        private System.Windows.Forms.Button btnOpenLog;
        private System.Windows.Forms.Button btnOpenFolder;
        private System.Windows.Forms.GroupBox grpLog;
        private System.Windows.Forms.RichTextBox txtLogOutput;
        private System.Windows.Forms.Button btnClearLog;
    }
}
