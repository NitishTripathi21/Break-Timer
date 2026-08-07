using System.Drawing;
using System.Windows;
using System.Windows.Forms;
using BreakReminder.Models;

namespace BreakReminder.Services;

public sealed class TrayIconService : IDisposable
{
    private readonly NotifyIcon _notifyIcon;
    private readonly Icon _workIcon;
    private readonly Icon _breakIcon;
    private readonly Icon _pausedIcon;
    private readonly Action _open;
    private readonly Action _openSettings;
    private readonly Action _pauseResume;
    private readonly Action _takeBreak;
    private readonly Action _reset;
    private readonly Action _restart;
    private readonly Action _stop;
    private readonly Action _togglePrivacy;
    private readonly Action _toggleStartup;
    private readonly Action _exit;
    private ToolStripMenuItem? _stateItem;
    private ToolStripMenuItem? _pauseItem;
    private ToolStripMenuItem? _takeBreakItem;
    private ToolStripMenuItem? _resetItem;
    private ToolStripMenuItem? _restartItem;
    private ToolStripMenuItem? _stopItem;
    private ToolStripMenuItem? _privacyItem;
    private ToolStripMenuItem? _startupItem;
    private string? _lastIconState;
    private int? _lastTooltipMinute;

    public TrayIconService(
        Action open,
        Action openSettings,
        Action pauseResume,
        Action takeBreak,
        Action reset,
        Action restart,
        Action stop,
        Action togglePrivacy,
        Action toggleStartup,
        Action exit)
    {
        _open = open;
        _openSettings = openSettings;
        _pauseResume = pauseResume;
        _takeBreak = takeBreak;
        _reset = reset;
        _restart = restart;
        _stop = stop;
        _togglePrivacy = togglePrivacy;
        _toggleStartup = toggleStartup;
        _exit = exit;
        _workIcon = LoadIcon("/BreakReminder;component/Assets/TrayWork.ico");
        _breakIcon = LoadIcon("/BreakReminder;component/Assets/TrayBreak.ico");
        _pausedIcon = LoadIcon("/BreakReminder;component/Assets/TrayPaused.ico");
        _notifyIcon = new NotifyIcon { Visible = true, Text = "Break Reminder", Icon = _workIcon };
        _notifyIcon.MouseClick += OnMouseClick;
        BuildMenu();
    }

    public bool Visible
    {
        get => _notifyIcon.Visible;
        set => _notifyIcon.Visible = value;
    }

    public void Update(RoutineSnapshot snapshot, bool privacyMode, bool startupEnabled)
    {
        var iconState = snapshot.Status is TimerStatus.Paused
            ? "paused"
            : snapshot.Phase is RoutinePhase.Break ? "break" : "work";
        var iconChanged = _lastIconState != iconState;
        if (iconChanged)
        {
            _lastIconState = iconState;
            _notifyIcon.Icon = iconState switch
            {
                "paused" => _pausedIcon,
                "break" => _breakIcon,
                _ => _workIcon
            };
        }
        var tooltip = BuildTooltip(snapshot);
        var tooltipMinute = (int)Math.Ceiling(snapshot.Remaining.TotalMinutes);
        if (iconChanged || _lastTooltipMinute != tooltipMinute)
        {
            _lastTooltipMinute = tooltipMinute;
            _notifyIcon.Text = tooltip;
        }
        if (_stateItem is not null) _stateItem.Text = tooltip;
        if (_pauseItem is not null)
        {
            _pauseItem.Text = snapshot.Status is TimerStatus.Paused ? "Resume Routine" : "Pause Routine";
            _pauseItem.Enabled = snapshot.Status is not TimerStatus.Stopped;
        }
        if (_takeBreakItem is not null)
            _takeBreakItem.Enabled = snapshot.Status is not TimerStatus.Stopped && snapshot.Phase is RoutinePhase.Work;
        if (_resetItem is not null) _resetItem.Enabled = snapshot.Status is not TimerStatus.Stopped;
        if (_restartItem is not null) _restartItem.Enabled = snapshot.Status is not TimerStatus.Stopped;
        if (_stopItem is not null) _stopItem.Enabled = snapshot.Status is not TimerStatus.Stopped;
        if (_privacyItem is not null) _privacyItem.Checked = privacyMode;
        if (_startupItem is not null) _startupItem.Checked = startupEnabled;
    }

    // Messages go through StatusWindow only. A balloon tip here would duplicate
    // every message as a second Windows notification.

    private void BuildMenu()
    {
        var menu = new ContextMenuStrip();
        _stateItem = new ToolStripMenuItem("Break Reminder") { Enabled = false };
        menu.Items.Add(_stateItem);
        menu.Items.Add(new ToolStripSeparator());
        AddMenuItem(menu, "Open", _open);
        _pauseItem = AddMenuItem(menu, "Pause Routine", _pauseResume);
        _takeBreakItem = AddMenuItem(menu, "Take Break Now", _takeBreak);
        _resetItem = AddMenuItem(menu, "Reset Current Timer", _reset);
        _restartItem = AddMenuItem(menu, "Restart Routine", _restart);
        menu.Items.Add(new ToolStripSeparator());
        _privacyItem = AddMenuItem(menu, "Presentation Privacy Mode", _togglePrivacy);
        _startupItem = AddMenuItem(menu, "Start with Windows", _toggleStartup);
        AddMenuItem(menu, "Settings", _openSettings);
        menu.Items.Add(new ToolStripSeparator());
        _stopItem = AddMenuItem(menu, "Stop Routine", _stop);
        AddMenuItem(menu, "Exit", _exit);
        _notifyIcon.ContextMenuStrip = menu;
    }

    private ToolStripMenuItem AddMenuItem(ContextMenuStrip menu, string text, Action action)
    {
        var item = new ToolStripMenuItem(text);
        item.Click += (_, _) => action();
        menu.Items.Add(item);
        return item;
    }

    private void OnMouseClick(object? sender, MouseEventArgs e)
    {
        if (e.Button is MouseButtons.Left) _open();
    }

    private static string BuildTooltip(RoutineSnapshot snapshot)
    {
        var phase = snapshot.Phase is RoutinePhase.Break ? "Break" : "Working";
        var status = snapshot.Status is TimerStatus.Paused ? "Paused" : phase;
        var remaining = snapshot.Remaining.ToString(@"mm\:ss");
        return snapshot.Status is TimerStatus.Stopped
            ? "Break Reminder · Stopped"
            : $"Break Reminder · {status} · {remaining} remaining";
    }

    private static Icon LoadIcon(string resourcePath)
    {
        var resource = System.Windows.Application.GetResourceStream(new Uri(resourcePath, UriKind.RelativeOrAbsolute));
        if (resource is null) throw new InvalidOperationException($"Missing tray icon resource: {resourcePath}");
        return new Icon(resource.Stream);
    }

    public void Dispose()
    {
        _notifyIcon.Visible = false;
        _notifyIcon.Dispose();
        _workIcon.Dispose();
        _breakIcon.Dispose();
        _pausedIcon.Dispose();
    }
}
