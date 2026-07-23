# Installer and MSIX packaging

## Self-contained installer

Build the native per-user installer without requiring administrator privileges or a separate installer framework:

```powershell
powershell -ExecutionPolicy Bypass -File .\Packaging\Build-Installer.ps1
```

The output is `artifacts\installer\BreakReminderSetup.exe`. It embeds the self-contained application, installs under `%LocalAppData%\Programs\BreakReminder`, creates a Start Menu shortcut and an uninstall entry, and preserves user settings when uninstalled. Development builds are unsigned and may trigger a Windows SmartScreen warning.

`Build-IExpressInstaller.ps1` is retained as a compatibility wrapper and delegates to the native installer build.

## MSIX packaging

Run from the repository root after installing the Windows SDK:

```powershell
powershell -ExecutionPolicy Bypass -File .\Packaging\package.ps1
```

The script publishes a self-contained `win-x64` build, creates an MSIX package, and optionally signs it when a certificate thumbprint is supplied:

```powershell
powershell -ExecutionPolicy Bypass -File .\Packaging\package.ps1 -CertificateThumbprint YOUR_THUMBPRINT
```

The package manifest declares a Windows startup task. The current development build also keeps the HKCU startup fallback so unpackaged runs can be tested before MSIX installation.
