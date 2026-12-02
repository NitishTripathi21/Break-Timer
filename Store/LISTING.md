# Store listing — Break Timer!

Product: 9NLBJ8LQDWR0. Update: 1.0.1.0. Submission: 1152921505702530972.

Submitted on 28 November 2026. Partner Center confirmed Update in certification (pre-processing in progress), with automatic publishing after approval. Not yet confirmed live.

## Short description

A quiet Windows break reminder and Pomodoro timer. Set custom work and break intervals, get gentle reminders, and keep your timer private during screen sharing. Works offline. No account needed.

## Description

Build a better work-and-break routine with Break Timer!, a quiet Windows break reminder and Pomodoro timer. Choose your intervals, start the timer, and let it remind you when it is time to step away. No account required. Your timer works offline.

YOUR SCHEDULE, YOUR BREAKS
• Try 25 minutes of work and a 5-minute break for a Pomodoro routine.
• Use 30/5 for regular standing and movement breaks.
• Set a short break every 20 minutes to look away from the screen.
• Use an hourly reminder to drink water.
• Choose work intervals from 1 to 480 minutes and breaks from 1 to 120 minutes.

QUIET WHILE YOU WORK
Break Timer! lives in the Windows notification area rather than the taskbar. Its corner break card does not take keyboard focus. Skip a break when you need to keep working, and choose whether to use sound, confetti or motion.

CHOOSE HOW TIME IS COUNTED
Active-use mode pauses the countdown when you stop using the keyboard and mouse. It continues while Windows is locked and stops while the computer sleeps. Choose continuous mode if you prefer wall-clock timing.

READY FOR PRESENTATIONS
Timer windows are hidden from screen capture by default. Presentation Privacy Mode also hides the tray icon while the timer keeps running. Toggle it with Ctrl+Alt+Shift+B.

Optionally start Break Timer! with Windows and resume where you left off. Simple reminders, adjustable timing, and no sign-in needed.

## Features

- Alternates work and break periods on intervals you choose — 1 to 480 minutes of work, 1 to 120 of break
- Pomodoro routines, standing breaks, screen breaks and water reminders with custom intervals.
- Hidden from screen sharing and screenshots by default, so timers never interrupt a presentation
- Use the timer offline with no account or sign-in required.

## Search terms

Pomodoro timer; posture timer; eye strain; productivity; stand up; break reminder; water reminder

## What's new in 1.0.1

- Optional rating reminder after five completed breaks across three days, shown only while the timer is paused or stopped and its main window is active.
- Choose Later to wait 90 days, or Don't ask again to turn reminders off.
- A Microsoft Store review link is always available in Settings.
- Consistent Break Timer! naming throughout the app.

## Screenshots

Actual WPF windows rendered by the existing StoreScreenshots test, with captions. Generate with `build store`.

- screenshots/01-timer.png — Work and break periods, on your schedule
- screenshots/02-break.png — A gentle nudge when it is time to stand up
- screenshots/03-settings.png — Your timing, notification and privacy preferences
- screenshots/04-pomodoro.png — A 25-minute focus session, then a 5-minute break

## Certification notes

Classic WPF desktop app packaged with MSIX; runFullTrust is required for the tray icon, global hotkey and window APIs. No account is required. The timer works offline; the optional review link opens Microsoft Store, which handles reviews and sign-in separately. The app never receives reviews or account details. Local rating counters and preferences are covered by PRIVACY.md.

Windows are excluded from screen capture by default. To record the app, open Settings and untick Hide in captures. Presentation privacy mode also hides the tray icon; Ctrl+Alt+Shift+B restores it.

Functional check: set Work and Break to 1 minute, Start, observe the corner break card after a minute, then the work period resuming after another minute. Skipping a break does not count toward the rating reminder. Settings contains Rate in Microsoft Store; this opens the review page for 9NLBJ8LQDWR0. Automatic reminders require five completed breaks across three distinct days, do not interrupt a running timer, and can be deferred or disabled.

## Package validation

Release tests: 35 passed. MakeAppx packaging validation passed. Windows App Certification Kit and installed-MSIX upgrade testing were not available on this machine.

Package SHA-256: 43B2E298C57506C92D4BB225A476B8BB4E849F592897DC4408E1BF3760C0D3BA

Existing free pricing, markets and age rating are retained.
