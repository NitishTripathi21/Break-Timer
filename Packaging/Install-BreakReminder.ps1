# The Microsoft Store installs EXE apps unattended, so the install must be able
# to finish with no window of its own and without launching the app afterwards.
param([switch]$Silent)

$ErrorActionPreference = 'Stop'

# Standard Windows Installer codes, matched to Program.cs and published at
# https://github.com/NitishTripathi21/Break-Reminder-Releases/blob/main/INSTALLER-EXIT-CODES.md
$EXIT_SUCCESS   = 0
$EXIT_DISK_FULL = 112
$EXIT_FAILURE   = 1603
$EXIT_REJECTED  = 1625

$installRoot = Join-Path $env:LOCALAPPDATA 'Programs\BreakReminder'
$startMenuRoot = Join-Path ([Environment]::GetFolderPath('StartMenu')) 'Programs'
$shortcutPath = Join-Path $startMenuRoot 'Break Reminder.lnk'
$payload = Join-Path $PSScriptRoot 'BreakReminderPayload.zip'
$uninstallerSource = Join-Path $PSScriptRoot 'Uninstall-BreakReminder.ps1'

# The payload is around 170 MB unpacked. Checking first turns a confusing
# mid-extract failure into the disk-full code the Store asks for.
$requiredBytes = 260MB
try {
    $drive = (Get-Item $env:LOCALAPPDATA).PSDrive
    if ($drive.Free -and $drive.Free -lt $requiredBytes) {
        Write-Error "Not enough free disk space: $([math]::Round($drive.Free/1MB)) MB available, $([math]::Round($requiredBytes/1MB)) MB required."
        exit $EXIT_DISK_FULL
    }
}
catch { }

try {
    New-Item -ItemType Directory -Force -Path $installRoot, $startMenuRoot | Out-Null
    if (-not (Test-Path -LiteralPath $payload)) { throw "Missing installer payload: $payload" }

    Get-Process -Name BreakReminder -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue
    Expand-Archive -LiteralPath $payload -DestinationPath $installRoot -Force
    Copy-Item -LiteralPath $uninstallerSource -Destination (Join-Path $installRoot 'Uninstall-BreakReminder.ps1') -Force
}
catch [System.UnauthorizedAccessException] {
    Write-Error $_
    exit $EXIT_REJECTED
}
catch [System.IO.IOException] {
    # 0x70 ERROR_DISK_FULL, 0x27 ERROR_HANDLE_DISK_FULL
    $code = $_.Exception.HResult -band 0xFFFF
    Write-Error $_
    if ($code -eq 0x70 -or $code -eq 0x27) { exit $EXIT_DISK_FULL }
    exit $EXIT_FAILURE
}
catch {
    Write-Error $_
    exit $EXIT_FAILURE
}

$exe = Join-Path $installRoot 'BreakReminder.exe'
$shortcut = (New-Object -ComObject WScript.Shell).CreateShortcut($shortcutPath)
$shortcut.TargetPath = $exe
$shortcut.WorkingDirectory = $installRoot
$shortcut.IconLocation = "$exe,0"
$shortcut.Description = 'Windows work and break reminder'
$shortcut.Save()

try {
$uninstallKey = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\BreakReminder'
New-Item -Path $uninstallKey -Force | Out-Null
New-ItemProperty -Path $uninstallKey -Name DisplayName -Value 'Break Reminder' -PropertyType String -Force | Out-Null
New-ItemProperty -Path $uninstallKey -Name DisplayVersion -Value '1.0.0' -PropertyType String -Force | Out-Null
New-ItemProperty -Path $uninstallKey -Name Publisher -Value 'Break Reminder' -PropertyType String -Force | Out-Null
New-ItemProperty -Path $uninstallKey -Name InstallLocation -Value $installRoot -PropertyType String -Force | Out-Null
New-ItemProperty -Path $uninstallKey -Name DisplayIcon -Value $exe -PropertyType String -Force | Out-Null
$uninstallCommand = "powershell.exe -NoProfile -ExecutionPolicy Bypass -File `"$(Join-Path $installRoot 'Uninstall-BreakReminder.ps1')`""
New-ItemProperty -Path $uninstallKey -Name UninstallString -Value $uninstallCommand -PropertyType String -Force | Out-Null
}
catch {
    Write-Error $_
    exit $EXIT_FAILURE
}

if ($Silent) { exit $EXIT_SUCCESS }

Start-Process -FilePath $exe -WorkingDirectory $installRoot
Add-Type -AssemblyName PresentationFramework
[System.Windows.MessageBox]::Show('Break Reminder was installed and is now running in the notification area.', 'Break Reminder', 'OK', 'Information') | Out-Null
exit $EXIT_SUCCESS
