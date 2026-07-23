param([switch]$RemoveUserData)

$ErrorActionPreference = 'SilentlyContinue'
$installRoot = Join-Path $env:LOCALAPPDATA 'Programs\BreakReminder'
$shortcutPath = Join-Path ([Environment]::GetFolderPath('StartMenu')) 'Programs\Break Reminder.lnk'
$uninstallKey = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\BreakReminder'

Get-Process -Name BreakReminder -ErrorAction SilentlyContinue | Stop-Process -Force
Remove-Item -LiteralPath $shortcutPath -Force
Remove-Item -Path $uninstallKey -Recurse -Force

if ($RemoveUserData) {
    Remove-Item -LiteralPath (Join-Path $env:LOCALAPPDATA 'BreakReminder') -Recurse -Force
}

$cleanup = "Start-Sleep -Seconds 1; Remove-Item -LiteralPath '$installRoot' -Recurse -Force"
Start-Process -FilePath 'powershell.exe' -WindowStyle Hidden -ArgumentList @('-NoProfile', '-ExecutionPolicy', 'Bypass', '-Command', $cleanup)
