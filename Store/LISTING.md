# Store listing — Break Timer!

Everything needed to fill in Partner Center. Product **9NLBJ8LQDWR0**.

## Assets in this folder

| File | Use |
|---|---|
| `screenshots\01-timer.png` | Screenshot, 1366×768 |
| `screenshots\02-break.png` | Screenshot, 1366×768 |
| `screenshots\03-settings.png` | Screenshot, 1366×768 |
| `screenshots\store-logo-300.png` | Store logo, 300×300 |

Regenerate with `build store`.

## Properties

| Field | Value |
|---|---|
| Category | Productivity |
| Secondary category | Health & fitness |
| Pricing | Free |
| Markets | All |
| Discoverability | Available and discoverable |
| Languages | English (United States) — **only**; every string is hardcoded English |
| Minimum system | Windows 10 version 2004 (build 19041), 64-bit |

Product declarations: leave all four unticked. In particular do **not** tick "tested to meet accessibility guidelines" — the windows use custom chrome with no screen-reader labelling, and claiming otherwise invites a rejection.

Hardware requirements: leave everything Not specified. The app uses no camera, microphone, NFC, Bluetooth or GPU features.

## Notes for certification

> Break Timer! is a classic Win32 desktop application (WPF) packaged with MSIX, so it declares the `runFullTrust` capability. It is required for the notification-area icon, the global hotkey, and the window APIs the app uses. The app makes no network connections, requires no account, and reads no user data.
>
> The app lives in the notification area. After install it can be launched from Start; left-click the tray icon to open the main window, right-click for the menu.
>
> **The app hides itself from screen capture by default.** It sets `SetWindowDisplayAffinity(WDA_EXCLUDEFROMCAPTURE)` on its windows so timer popups never appear during screen sharing. This is a deliberate privacy feature. **If you record the screen to test this app, its windows will not appear in the recording.** To make them visible, open the main window, click the gear icon, and untick "Hide in captures" under Privacy.
>
> Fast functional test: open the main window, set Work to 1 and Break to 1, click Start. After a minute a break card appears in the lower-right with a countdown and a "Skip this break" button. After a further minute it disappears and the work timer restarts.
>
> "Presentation privacy mode" (Settings → Privacy, or Ctrl+Alt+Shift+B) hides the tray icon while the timer keeps running. Press the shortcut again to bring it back.

## Privacy policy

Paste the text of `..\PRIVACY.md`, or link it if it is ever hosted. Contact address: **info@nitsys.in**

## Short description

> I built this after my back gave out from sitting at my desk too long. Break Timer is a quiet tray timer that alternates work and break periods, so you actually get up. Set it to 30/5, use it as a Pomodoro timer, or make it a water reminder — the intervals are yours. No account, no internet, no data collected.

## Description

> **I built this because my back gave out.**
>
> After months of long days at my desk, the pain got bad enough that I had to change how I worked. Every reminder app I tried either nagged me constantly, hid behind a login, or wanted to send my habits to somebody's server. So I wrote the one I actually wanted: a small, quiet timer that sits in the notification area and taps me on the shoulder when it's time to stand up.
>
> That's all it is. It alternates a work period and a break period, over and over, until you stop it.
>
> **Make it whatever kind of reminder you need**
>
> The two intervals are just numbers, so the app bends to whatever habit you're building:
> • **Posture and back breaks** — 30 minutes of work, 5 minutes to stand up and move.
> • **A Pomodoro timer** — 25 and 5, the classic.
> • **Eye strain** — a short break every 20 minutes to look at something far away.
> • **Drink water** — a one-minute break every hour is all the nudge most people need.
> • **Deep work** — up to 8 hours of work and 2 hours of break for long, uninterrupted stretches.
>
> **It counts the time you're actually working**
>
> In active-use mode the countdown pauses when you stop touching the keyboard and mouse, so stepping away for a call doesn't burn through your work period. It keeps counting while Windows is locked, because you're often still at your desk working on something that isn't a screen. It stops entirely while the computer sleeps. Prefer plain wall-clock timing? Switch to continuous mode.
>
> **Built for people who share their screen**
>
> Nothing is more distracting than a timer popping up mid-presentation. The windows are hidden from screen capture by default, so they won't appear in a shared screen or a screenshot. Presentation privacy mode goes further and hides the tray icon too while the timer keeps running underneath. One shortcut, Ctrl+Alt+Shift+B, toggles it.
>
> **Quiet by design**
>
> • Lives in the notification area, never in the way
> • The break card appears in the corner and never steals your keyboard focus
> • One gentle notification per event, not two
> • Turn off the sound, turn off the confetti, or turn off motion entirely
> • Skip a break with one click when you're mid-thought
> • Optionally starts with Windows and picks up where it left off
>
> **Your data stays yours**
>
> No account. No sign-in. No internet connection, ever. Break Timer stores your settings and timer state in a folder on your own computer, and that is the end of the story. There is no analytics, no telemetry, and no advertising in this app.

## Key features

1. Alternates work and break periods on intervals you choose — 1 to 480 minutes of work, 1 to 120 of break
2. Works as a Pomodoro timer, a posture and back-break reminder, an eye-strain timer, or a drink-water nudge
3. Active-use timing pauses the countdown when you stop typing, so idle time isn't counted as work
4. Keeps counting while Windows is locked, because time away from the screen at your desk is still work
5. Stops counting entirely while your computer is asleep
6. Hidden from screen sharing and screenshots by default, so timers never interrupt a presentation
7. Presentation privacy mode hides even the tray icon, toggled with Ctrl+Alt+Shift+B
8. Break card appears in the corner without stealing keyboard focus from what you're doing
9. Skip any break with a single click and start a fresh work period
10. Optional sound and confetti, both switchable, plus a reduce-motion setting
11. Optionally starts with Windows and resumes the routine it was running
12. No account, no sign-in, and no internet connection — the app has no network features at all
13. Collects no data whatsoever. Settings stay in a folder on your own PC

## Search terms

`break reminder` · `pomodoro timer` · `posture reminder` · `stretch reminder` · `water reminder` · `eye strain 20 20 20` · `work timer`

## What's new

> First release.
>
> • Choose your own work and break lengths, from 1 minute up to 8 hours
> • Active-use timing that pauses when you step away, or plain continuous timing
> • Windows hidden from screen capture, plus a one-key presentation privacy mode
> • Optional sound, confetti and reduce-motion settings
> • Optionally start with Windows and resume an interrupted routine
