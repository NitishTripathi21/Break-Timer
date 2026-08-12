# Break Reminder

A Windows tray application that alternates configurable work and break periods, so you actually get up from your desk. Built after months of long days left me with back trouble.

Published on the Microsoft Store as **Break Timer!**

## What it does

Alternates a work period and a break period until you stop it. Both intervals are just numbers, so the same app serves as a posture reminder, a Pomodoro timer, an eye-strain nudge or a drink-water prompt.

- **Counts the time you are actually working.** Active-use mode pauses the countdown once you stop touching the keyboard and mouse. It keeps counting while Windows is locked, because you are often still at your desk. It stops entirely while the machine sleeps.
- **Stays out of screen shares.** Every window is excluded from screen capture by default, so a timer never appears mid-presentation. Presentation privacy mode hides the tray icon too, toggled with `Ctrl+Alt+Shift+B`.
- **Never steals focus.** The break card appears in the corner without taking your caret.
- **No network, no account, no telemetry.** Settings and timer state live in `%LocalAppData%\BreakReminder` and nowhere else. See [PRIVACY.md](PRIVACY.md).

Per-user install, no administrator rights. Windows 10 version 2004 or later, 64-bit.

## Build

```
build
```

That runs the tests and produces both packages. See [BUILD.md](BUILD.md) for targets, the Store submission details, and the known gaps.

## Layout

| Path | |
|---|---|
| `src\BreakReminder\` | The app. `Services\RoutineTimerService.cs` is the core. |
| `tests\BreakReminder.Tests\` | 32 tests, including window-load and render checks |
| `Packaging\` | Installer and MSIX scripts |
| `Store\` | Listing text and screenshots |
| `Signing\` | Self-signed certificate — see the caveat in `Signing\README.md` |
| `Images\` | Source artwork the app assets are derived from |

## Download

Installers are published in [Break-Reminder-Releases](https://github.com/NitishTripathi21/Break-Reminder-Releases).
