# Break Reminder

Windows tray application that alternates configurable work and break intervals.

## Build and run

```powershell
dotnet build .\src\BreakReminder\BreakReminder.csproj
dotnet run --project .\src\BreakReminder\BreakReminder.csproj
```

Run focused tests:

```powershell
dotnet test .\tests\BreakReminder.Tests\BreakReminder.Tests.csproj
```

The application stores settings, runtime checkpoints, and logs under `%LocalAppData%\BreakReminder`. It has no network or account dependency.

## Packaging

Build the self-contained, no-admin per-user installer:

```powershell
powershell -ExecutionPolicy Bypass -File .\Packaging\Build-Installer.ps1
```

The installer is written to `artifacts\installer\BreakReminderSetup.exe`. Double-click it to install to `%LocalAppData%\Programs\BreakReminder`; it creates a Start Menu shortcut, an uninstall entry, and launches the app. The installer is unsigned, so Windows SmartScreen may display a warning for development builds. `Build-IExpressInstaller.ps1` remains as a compatibility wrapper for the old command name.

MSIX packaging requires the Windows SDK `MakeAppx.exe`; see [Packaging/README.md](Packaging/README.md).

## Artwork

`Images/GPH.png` is the unchanged source artwork sheet. `tools/ExtractArtwork.ps1` derives the tray icons and reusable transparent artwork crops used by the app.
