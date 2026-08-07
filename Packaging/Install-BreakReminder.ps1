# The Microsoft Store installs EXE apps unattended, so the install must be able
# to finish with no window of its own and without launching the app afterwards.
param([switch]$Silent)

$ErrorActionPreference = 'Stop'

$installRoot = Join-Path $env:LOCALAPPDATA 'Programs\BreakReminder'
$startMenuRoot = Join-Path ([Environment]::GetFolderPath('StartMenu')) 'Programs'
$shortcutPath = Join-Path $startMenuRoot 'Break Reminder.lnk'
$payload = Join-Path $PSScriptRoot 'BreakReminderPayload.zip'
$uninstallerSource = Join-Path $PSScriptRoot 'Uninstall-BreakReminder.ps1'

New-Item -ItemType Directory -Force -Path $installRoot, $startMenuRoot | Out-Null
if (-not (Test-Path -LiteralPath $payload)) { throw "Missing installer payload: $payload" }

Get-Process -Name BreakReminder -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue
Expand-Archive -LiteralPath $payload -DestinationPath $installRoot -Force
Copy-Item -LiteralPath $uninstallerSource -Destination (Join-Path $installRoot 'Uninstall-BreakReminder.ps1') -Force

$exe = Join-Path $installRoot 'BreakReminder.exe'
$shortcut = (New-Object -ComObject WScript.Shell).CreateShortcut($shortcutPath)
$shortcut.TargetPath = $exe
$shortcut.WorkingDirectory = $installRoot
$shortcut.IconLocation = "$exe,0"
$shortcut.Description = 'Windows work and break reminder'
$shortcut.Save()

$uninstallKey = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\BreakReminder'
New-Item -Path $uninstallKey -Force | Out-Null
New-ItemProperty -Path $uninstallKey -Name DisplayName -Value 'Break Reminder' -PropertyType String -Force | Out-Null
New-ItemProperty -Path $uninstallKey -Name DisplayVersion -Value '1.0.0' -PropertyType String -Force | Out-Null
New-ItemProperty -Path $uninstallKey -Name Publisher -Value 'Break Reminder' -PropertyType String -Force | Out-Null
New-ItemProperty -Path $uninstallKey -Name InstallLocation -Value $installRoot -PropertyType String -Force | Out-Null
New-ItemProperty -Path $uninstallKey -Name DisplayIcon -Value $exe -PropertyType String -Force | Out-Null
$uninstallCommand = "powershell.exe -NoProfile -ExecutionPolicy Bypass -File `"$(Join-Path $installRoot 'Uninstall-BreakReminder.ps1')`""
New-ItemProperty -Path $uninstallKey -Name UninstallString -Value $uninstallCommand -PropertyType String -Force | Out-Null

if ($Silent) { return }

Start-Process -FilePath $exe -WorkingDirectory $installRoot
Add-Type -AssemblyName PresentationFramework
[System.Windows.MessageBox]::Show('Break Reminder was installed and is now running in the notification area.', 'Break Reminder', 'OK', 'Information') | Out-Null
