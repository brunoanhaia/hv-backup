# ==============================================================================
# AUTOMATED BACKUP SCRIPT - HYPER-V TO ONEDRIVE
# ==============================================================================

# --- USER CONFIGURATION ---
$CurrentDate = Get-Date -Format "yyyy-MM-dd_HHmm"
$MachineList = @()
if ($MachineList.Count -eq 0) {
    Write-Output "VM list is empty. Retrieving all available VMs..."
    $MachineList = Get-VM | Select-Object -ExpandProperty Name
}

# Backup drive configuration is defined later (lines 14-15).

$BackupDrive = "F:"
$BackupRoot = "$BackupDrive\backup"
$CurrentBackupTempRoot  = "$BackupRoot\temp\$($CurrentDate)"                     # Local temporary folder with sufficient space
$CurrentBackupCompressedRoot = "$BackupRoot\compressed"
$7ZipPath   = "C:\Program Files\PeaZip\res\bin\7z\7z.exe"
$RclonePath   = "C:\utils\rclone.exe"         # Path to rclone.exe
$RcloneRemote = "onedrive-backup:Backups_HyperV\$CurrentDate"              # Name of the remote created in Rclone + cloud folder
$LogFile      = "$BackupRoot\$($CurrentDate).log"     # Log file for audit

# --- INITIALIZATION ---
Start-Transcript -Path $LogFile -Append

Write-Output "========================================================="
Write-Output "Starting backup process at: $(Get-Date)"
Write-Output "========================================================="

# Ensure the local temporary folder exists
if (-not (Test-Path $CurrentBackupTempRoot)) {
    New-Item -ItemType Directory -Force -Path $CurrentBackupTempRoot | Out-Null
}

# --- BACKUP LOOP PER VM ---
foreach ($VM in $MachineList) {
    Write-Output "`n[$(Get-Date -Format 'HH:mm:ss')] Processing VM: $VM"
    
    $VMExportPath = "$CurrentBackupTempRoot\$VM"
    $OutputFile      = "$CurrentBackupCompressedRoot\$VM\$VM-$CurrentDate"

    # 1. Live VM Export
    try {
        Write-Output "-> Exporting VM (Online)..."
        Export-VM -Name $VM -Path $VMExportPath -ErrorAction Stop
        Write-Output "-> Export completed successfully."
    } catch {
        Write-Warning "-> ERROR exporting VM $VM. Skipping to next. Error: $_"
        continue
    }

    # 2. Compression via PeaZip/7z CLI
    if (Test-Path $7ZipPath) {
        Write-Output "-> Compressing files..."
        # The 'a' argument adds to the archive, '-tzip' sets zip format
        & $7ZipPath a -t7z -m0=LZMA2 -mmt=4 -mmemuse=p30 -mx5 -md=32m -mfb=32 -ms=4g -mqs=on -sccUTF-8 -bb0 -bse0 -bsp2 -v4G $OutputFile "$VMExportPath" | Out-Null
        Write-Output "-> Compression completed: $OutputFile"
    } else {
        Write-Warning "-> PeaZip binary not found at $7ZipPath. Generating native zip (slower)..."
        Compress-Archive -Path "$VMExportPath" -DestinationPath $OutputFile -Force
    }

    # 3. Upload to OneDrive via Rclone
    $FilesToBeUploaded = (Get-ChildItem "$($OutputFile)*.7z.*" -File).FullName

    Write-Output "-> Starting upload to OneDrive via Rclone..."

    foreach ($File in $FilesToBeUploaded) {
        if (Test-Path $File) {
            Write-Output "-> File [$File]"
            # The 'move' command sends the file and deletes the local copy if the upload succeeds
            & $RclonePath move $File $RcloneRemote --log-level INFO
            
            if ($LASTEXITCODE -eq 0) {
                Write-Output "-> Upload completed successfully and local file removed."
            } else {
                Write-Warning "-> ERROR in Rclone upload for VM $VM. Exit code: $LASTEXITCODE"
            }
        }
    }
    
}

Write-Output "`n========================================================="
Write-Output "Backup process finished at: $(Get-Date)"
Write-Output "========================================================="

Stop-Transcript