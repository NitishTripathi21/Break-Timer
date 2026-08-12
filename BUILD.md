# Building and releasing Break Reminder

Everything goes through `build.bat`.

```
build              tests, EXE installer, MSIX
build test         tests only
build installer    EXE installer only
build msix         Store package only
build store        regenerate Store screenshots and logo
build clean        delete artifacts, bin and obj
```

Requires the .NET 10 SDK. The MSIX target also needs `makeappx.exe` from the Windows SDK; the script finds the newest installed copy rather than expecting it on PATH.

## What comes out

| Artifact | Purpose |
|---|---|
| `artifacts\installer\BreakReminderSetup.exe` | Direct download, ~122 MB |
| `artifacts\msix\BreakReminder.msix` | Microsoft Store, ~75 MB |
| `Store\screenshots\` | Listing images |

Both packages carry the same self-contained app, so no .NET runtime is needed on the target machine. That is why they are large.

## Layout

```
src\BreakReminder\        the app
  Models\                 settings and routine state
  Services\               timer, tray, persistence, display, startup
  ViewModels\             MainViewModel, BreakViewModel
  Views\                  four windows
  Themes\Glass.xaml       the whole design system
tests\BreakReminder.Tests\
Packaging\                installer and MSIX scripts
Signing\                  self-signed certificate
Store\                    listing text and screenshots
```

`RoutineTimerService` is the core. It is deadline-based rather than tick-accumulating, so a stalled timer cannot drift the routine, and it takes `ITimeProvider` and `IActiveUserService` so the whole state machine is testable without a clock or a desktop.

## Testing UI

These windows are layered (`AllowsTransparency="True"`). They cannot be captured from the screen: `PrintWindow` returns black and a screen grab picks up whatever is in front of them. Chasing that cost a lot of time once.

Render them from the visual tree instead:

```powershell
$env:BREAKREMINDER_RENDER_DIR = "C:\some\folder"
dotnet test tests\BreakReminder.Tests\BreakReminder.Tests.csproj
```

`WindowLoadTests` also loads every window against the real application resources, which is the only thing that catches a `StaticResource` that does not resolve — that is a runtime failure, not a compile error.

WPF allows one `Application` per process, so any test needing app resources goes through `WpfHost`.

## Signing

`Signing\BreakReminder-CodeSigning.pfx`, password `BreakReminder`, self-signed, expires August 2036. It is committed so it cannot be lost, which is acceptable only while this repository stays private.

**It will not satisfy the Store or SmartScreen.** Both need a certificate from a CA that Windows already trusts, with a subject matching the publisher name registered in Partner Center. Signing works without the Windows SDK: the build falls back to `Set-AuthenticodeSignature` when `signtool.exe` is absent.

The MSIX is deliberately left unsigned — Partner Center signs it with the Store certificate during ingestion, so a signature of your own is only discarded.

## Store submission

Product **9NLBJ8LQDWR0**, reserved name **Break Timer!**

Identity is baked into `Packaging\AppxManifest.xml` and must match Partner Center exactly:

```
Package/Identity/Name                    Nitsys.BreakTimer
Package/Identity/Publisher               CN=5FD74AF0-8EB8-452A-89C2-B52E103DEBCE
Package/Properties/PublisherDisplayName  Nitsys
Package/Properties/DisplayName           Break Timer!
```

`DisplayName` has to be a name reserved for the product, punctuation included. Partner Center reports these one at a time and each round trip is a 75 MB upload, so `package.ps1` checks all of them before packing.

`package.ps1` can override any value for a different product:

```powershell
.\Packaging\package.ps1 -IdentityName "..." -Publisher "CN=..." -AppDisplayName "..."
```

### runFullTrust

The upload warns that `runFullTrust` needs approval. This is expected: it is the capability that lets a Win32 desktop app run inside an MSIX container, every packaged desktop app declares it, and removing it stops the app working. It routes the submission through review rather than blocking it. Justification for **Notes for certification** is in `Store\LISTING.md`.

## Why MSIX rather than the EXE

The EXE route was tried first and hit two walls:

1. **The Store does not host EXE packages.** It downloads from a URL you provide, and that URL may not redirect. GitHub release links answer `302` and forward to a signed address that expires within the hour, so they are rejected outright. Direct hosting — Cloudflare R2 behind a custom domain — would have been needed.
2. **A CA code-signing certificate is required**, which costs money and identity validation.

MSIX removes both: the package is uploaded directly and signed by Partner Center. The EXE installer is still built, because it remains the right thing for downloads from your own site.

A Partner Center product is typed EXE/MSI or MSIX when it is created, and cannot be switched.

## Installer exit codes

`BreakReminderSetup.exe` accepts `/silent` (also `/S`, `/quiet`) and reports standard Windows Installer codes, documented publicly in the releases repository because the Store requires a URL for them.

| Code | Meaning |
|---:|---|
| 0 | Success |
| 112 | Disk full |
| 1602 | Cancelled by user |
| 1603 | Install failure |
| 1618 | Another setup already running |
| 1625 | Blocked by device policy |

Installing over an existing copy is a supported upgrade returning 0. No reboot is ever required, and nothing is downloaded during install.

## Known gaps

- **The app calls itself "Break Reminder"; the Store listing is "Break Timer!".** The window title, tray tooltip, toasts, executable name and uninstall entry all still say Break Reminder. Either rename the app throughout, or reserve "Break Reminder" as a second product name and use it as the manifest `DisplayName`.
- **The certificate is self-signed**, so the EXE installer trips SmartScreen and could not be used for a Store EXE submission.
- **Start with Windows is disabled in the packaged build.** A packaged app's registry writes are redirected, so the Run key would appear to work and do nothing at sign-in. The manifest declares a `startupTask` instead and the app shows the switch disabled, pointing at Settings, Apps, Startup. Enabling it from inside the app would need the WinRT `StartupTask` API, which means retargeting to `net10.0-windows10.0.19041.0`.
- **No CI.** Tests run locally only.
