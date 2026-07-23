param([string]$Configuration = 'Release')

& (Join-Path $PSScriptRoot 'Build-Installer.ps1') -Configuration $Configuration
exit $LASTEXITCODE
