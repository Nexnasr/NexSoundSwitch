using System.Drawing;
using System.Windows.Forms;
using NexSoundSwitch.Core;
using NexSoundSwitch.Localization;
using NexSoundSwitch.UI;

namespace NexSoundSwitch;

/// <summary>
/// Owns the notification-area icon, the context menu, the global hotkeys and the settings.
/// There is no main window: the app lives only in the tray.
/// </summary>
internal sealed class TrayApplicationContext : ApplicationContext
{
    private const int TooltipMaxLength = 63;

    private readonly SettingsStore _settingsStore = new();
    private readonly AudioDeviceManager _audio = new();
    private readonly MultiOutputEngine _multiOutput = new();
    private readonly HotkeyWindow _hotkeyWindow = new();
    private readonly ContextMenuStrip _menu = new();
    private readonly AppSettings _settings;
    private readonly Icon _trayIconImage;

    private Strings _strings;

    private ToolStripMenuItem _nextDeviceItem = null!;
    private ToolStripMenuItem _devicesItem = null!;
    private ToolStripMenuItem _multiOutputItem = null!;
    private ToolStripMenuItem _multiOutputDevicesItem = null!;
    private ToolStripMenuItem _autoStartItem = null!;

    private NotifyIcon _trayIcon = null!;
    private Hotkey _hotkey;
    private Hotkey _multiOutputHotkey;

    public TrayApplicationContext()
    {
        _settings = _settingsStore.Load();
        _settings.MultiOutputDeviceIds ??= new List<string>();

        _strings = Strings.For(
            LanguageExtensions.ParseSettingValue(_settings.Language)
            ?? LanguageExtensions.DetectFromOperatingSystem());

        _hotkey = Hotkey.TryParse(_settings.Hotkey, out var parsedHotkey) ? parsedHotkey : Hotkey.Default;
        _settings.Hotkey = _hotkey.ToString();

        _multiOutputHotkey = Hotkey.TryParse(_settings.MultiOutputHotkey, out var parsedMultiOutputHotkey)
            ? parsedMultiOutputHotkey
            : Hotkey.MultiOutputDefault;
        _settings.MultiOutputHotkey = _multiOutputHotkey.ToString();

        try
        {
            AutoStart.SetEnabled(_settings.StartWithWindows);
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or System.Security.SecurityException or IOException)
        {
            // Autostart is optional; the app still works without it.
        }

        _trayIconImage = AppIcons.LoadIcon(SystemInformation.SmallIconSize);

        _menu.ShowImageMargin = false;
        _menu.Font = Theme.Regular(9.5f);
        _menu.BackColor = Theme.Background;
        _menu.ForeColor = Theme.Text;
        _menu.Renderer = new ToolStripProfessionalRenderer(new DarkColorTable());
        _menu.Opening += (_, _) => RefreshMenuState();

        BuildMenu();

        _trayIcon = new NotifyIcon
        {
            Icon = _trayIconImage,
            Text = AppInfo.Name,
            ContextMenuStrip = _menu,
            Visible = true,
        };
        _trayIcon.MouseClick += OnTrayIconMouseClick;

        _hotkeyWindow.HotkeyPressed += (_, _) => SwitchToNextDevice();
        _hotkeyWindow.MultiOutputHotkeyPressed += (_, _) => ToggleMultiOutput();
        _multiOutput.Interrupted += OnMultiOutputInterrupted;

        if (!_hotkeyWindow.Register(_hotkey))
        {
            ShowBalloon(string.Format(_strings.HotkeyUnavailableFormat, _hotkey), ToolTipIcon.Warning);
        }

        if (!_hotkeyWindow.RegisterMultiOutput(_multiOutputHotkey))
        {
            ShowBalloon(string.Format(_strings.HotkeyUnavailableFormat, _multiOutputHotkey), ToolTipIcon.Warning);
        }

        RefreshStatus();

        // Mirroring is restored once the message loop (and the WinForms synchronization
        // context) is running, so NAudio callbacks come back on the UI thread.
        Application.Idle += OnFirstIdle;
    }

    private void OnFirstIdle(object? sender, EventArgs e)
    {
        Application.Idle -= OnFirstIdle;
        RestoreMultiOutput();
    }

    private void BuildMenu()
    {
        var oldItems = _menu.Items.OfType<ToolStripItem>().ToArray();
        _menu.Items.Clear();
        foreach (var item in oldItems)
        {
            item.Dispose();
        }

        _menu.RightToLeft = _strings.IsRtl ? RightToLeft.Yes : RightToLeft.No;

        var header = new ToolStripMenuItem($"{AppInfo.Name} {AppInfo.Version}")
        {
            Enabled = false,
        };

        _nextDeviceItem = new ToolStripMenuItem(_strings.SwitchToNext, null, (_, _) => SwitchToNextDevice());
        _devicesItem = new ToolStripMenuItem(_strings.OutputDevices);
        _multiOutputItem = new ToolStripMenuItem(_strings.MultiOutputMenu, null, (_, _) => ToggleMultiOutput());
        _multiOutputDevicesItem = new ToolStripMenuItem(_strings.MultiOutputDevices);

        var languageItem = new ToolStripMenuItem(_strings.LanguageMenu);
        languageItem.DropDownItems.AddRange(new ToolStripItem[]
        {
            new ToolStripMenuItem(_strings.Arabic, null, (_, _) => SetLanguage(Language.Arabic))
            {
                Checked = _strings.CurrentLanguage == Language.Arabic,
            },
            new ToolStripMenuItem(_strings.English, null, (_, _) => SetLanguage(Language.English))
            {
                Checked = _strings.CurrentLanguage == Language.English,
            },
        });

        _autoStartItem = new ToolStripMenuItem(_strings.StartWithWindows, null, (_, _) => ToggleAutoStart())
        {
            CheckOnClick = false,
        };

        var settingsItem = new ToolStripMenuItem(_strings.Settings, null, (_, _) => ShowSettings());
        var aboutItem = new ToolStripMenuItem(string.Format(_strings.AboutMenuFormat, AppInfo.Name), null, (_, _) => ShowAbout());
        var exitItem = new ToolStripMenuItem(_strings.Exit, null, (_, _) => ExitApplication());

        _menu.Items.AddRange(new ToolStripItem[]
        {
            header,
            new ToolStripSeparator(),
            _nextDeviceItem,
            _devicesItem,
            new ToolStripSeparator(),
            _multiOutputItem,
            _multiOutputDevicesItem,
            new ToolStripSeparator(),
            languageItem,
            _autoStartItem,
            settingsItem,
            aboutItem,
            new ToolStripSeparator(),
            exitItem,
        });
    }

    private void SetLanguage(Language language)
    {
        if (_strings.CurrentLanguage == language)
        {
            return;
        }

        _strings = Strings.For(language);
        _settings.Language = language.ToSettingValue();
        _settingsStore.Save(_settings);

        BuildMenu();
        RefreshStatus();
    }

    private void OnTrayIconMouseClick(object? sender, MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left)
        {
            _menu.Show(Cursor.Position);
        }
    }

    private void RefreshMenuState()
    {
        _nextDeviceItem.ShortcutKeyDisplayString = _hotkey.ToString();
        _multiOutputItem.ShortcutKeyDisplayString = _multiOutputHotkey.ToString();
        _multiOutputItem.Checked = _multiOutput.IsRunning;
        _autoStartItem.Checked = _settings.StartWithWindows;
        RebuildDevicesMenu();
        RebuildMultiOutputMenu();
    }

    private void RebuildDevicesMenu()
    {
        _devicesItem.DropDownItems.Clear();

        IReadOnlyList<AudioOutputDevice> devices;
        try
        {
            devices = _audio.GetOutputDevices();
        }
        catch (Exception ex) when (ex is InvalidOperationException or System.Runtime.InteropServices.COMException)
        {
            devices = Array.Empty<AudioOutputDevice>();
        }

        if (devices.Count == 0)
        {
            _devicesItem.DropDownItems.Add(new ToolStripMenuItem(_strings.NoActiveDevices) { Enabled = false });
            return;
        }

        var defaultId = _audio.GetDefaultDevice()?.Id;

        foreach (var device in devices)
        {
            var item = new ToolStripMenuItem(device.Name, null, (_, _) => SelectDevice(device))
            {
                Checked = string.Equals(device.Id, defaultId, StringComparison.OrdinalIgnoreCase),
                CheckOnClick = false,
            };

            _devicesItem.DropDownItems.Add(item);
        }
    }

    private void RebuildMultiOutputMenu()
    {
        _multiOutputDevicesItem.DropDownItems.Clear();

        IReadOnlyList<AudioOutputDevice> devices;
        try
        {
            devices = _audio.GetOutputDevices();
        }
        catch (Exception ex) when (ex is InvalidOperationException or System.Runtime.InteropServices.COMException)
        {
            devices = Array.Empty<AudioOutputDevice>();
        }

        var currentId = _multiOutput.IsRunning
            ? _multiOutput.CaptureDeviceId
            : SafeDefaultDeviceId();

        var others = devices
            .Where(device => !string.Equals(device.Id, currentId, StringComparison.OrdinalIgnoreCase))
            .ToArray();

        if (others.Length == 0)
        {
            _multiOutputDevicesItem.DropDownItems.Add(new ToolStripMenuItem(_strings.MultiOutputNoOtherDevices) { Enabled = false });
            return;
        }

        var selected = _settings.MultiOutputDeviceIds;

        foreach (var device in others)
        {
            _multiOutputDevicesItem.DropDownItems.Add(new ToolStripMenuItem(device.Name, null, (_, _) => ToggleMultiOutputDevice(device.Id))
            {
                Checked = selected.Contains(device.Id, StringComparer.OrdinalIgnoreCase),
                CheckOnClick = false,
            });
        }
    }

    private string? SafeDefaultDeviceId()
    {
        try
        {
            return _audio.GetDefaultDevice()?.Id;
        }
        catch (Exception ex) when (ex is InvalidOperationException or System.Runtime.InteropServices.COMException)
        {
            return null;
        }
    }

    private void SwitchToNextDevice()
    {
        SwitchResult result;

        try
        {
            result = _audio.SwitchToNext();
        }
        catch (Exception ex)
        {
            ShowBalloon(string.Format(_strings.CouldNotSwitchErrorFormat, ex.Message), ToolTipIcon.Error);
            return;
        }

        switch (result.Outcome)
        {
            case SwitchOutcome.Switched:
                ShowBalloon(string.Format(_strings.OutputDeviceFormat, result.DeviceName), ToolTipIcon.Info);
                break;
            case SwitchOutcome.SingleDevice:
                ShowBalloon(_strings.OnlyOneDevice, ToolTipIcon.Info);
                break;
            case SwitchOutcome.NoDevices:
                ShowBalloon(_strings.NoDevices, ToolTipIcon.Warning);
                break;
            default:
                ShowBalloon(_strings.SwitchRefused, ToolTipIcon.Error);
                break;
        }

        RefreshStatus();
        FollowDefaultDeviceChange();
    }

    private void SelectDevice(AudioOutputDevice device)
    {
        try
        {
            if (_audio.SetDefault(device))
            {
                ShowBalloon(string.Format(_strings.OutputDeviceFormat, device.Name), ToolTipIcon.Info);
            }
            else
            {
                ShowBalloon(string.Format(_strings.CouldNotSwitchFormat, device.Name), ToolTipIcon.Error);
            }
        }
        catch (Exception ex)
        {
            ShowBalloon(string.Format(_strings.CouldNotSwitchErrorFormat, ex.Message), ToolTipIcon.Error);
        }

        RefreshStatus();
        FollowDefaultDeviceChange();
    }

    /// <summary>Mirroring captures the default device, so it has to restart when that device changes.</summary>
    private void FollowDefaultDeviceChange()
    {
        if (!_multiOutput.IsRunning)
        {
            return;
        }

        if (_multiOutput.Start(_settings.MultiOutputDeviceIds).Outcome == MultiOutputStartOutcome.Started)
        {
            _settings.MultiOutputDeviceIds = _multiOutput.TargetDeviceIds.ToList();
            _settingsStore.Save(_settings);
            return;
        }

        StopMultiOutput(notify: false);
    }

    private void ToggleMultiOutput()
    {
        if (_multiOutput.IsRunning)
        {
            StopMultiOutput(notify: true);
            return;
        }

        StartMultiOutput();
    }

    private void StartMultiOutput()
    {
        var targetIds = _settings.MultiOutputDeviceIds.Count > 0
            ? _settings.MultiOutputDeviceIds
            : GetDefaultTargetIds();

        if (targetIds.Count == 0)
        {
            ShowBalloon(_strings.MultiOutputNoSelection, ToolTipIcon.Warning);
            return;
        }

        if (_multiOutput.Start(targetIds).Outcome != MultiOutputStartOutcome.Started)
        {
            ShowBalloon(_strings.MultiOutputFailed, ToolTipIcon.Warning);
            return;
        }

        _settings.MultiOutputEnabled = true;
        _settings.MultiOutputDeviceIds = _multiOutput.TargetDeviceIds.ToList();
        _settingsStore.Save(_settings);
        ShowMultiOutputOn();
        RefreshStatus();
    }

    private void StopMultiOutput(bool notify)
    {
        var wasRunning = _multiOutput.IsRunning;
        _multiOutput.Stop();

        _settings.MultiOutputEnabled = false;
        _settingsStore.Save(_settings);

        if (notify && wasRunning)
        {
            ShowBalloon(_strings.MultiOutputOff, ToolTipIcon.Info);
        }

        RefreshStatus();
    }

    private void ToggleMultiOutputDevice(string deviceId)
    {
        var ids = new List<string>(_settings.MultiOutputDeviceIds);
        var index = ids.FindIndex(id => string.Equals(id, deviceId, StringComparison.OrdinalIgnoreCase));

        if (index >= 0)
        {
            ids.RemoveAt(index);
        }
        else
        {
            ids.Add(deviceId);
        }

        _settings.MultiOutputDeviceIds = ids;
        _settingsStore.Save(_settings);

        if (!_multiOutput.IsRunning)
        {
            return;
        }

        if (_multiOutput.Start(ids).Outcome != MultiOutputStartOutcome.Started)
        {
            StopMultiOutput(notify: false);
            return;
        }

        _settings.MultiOutputDeviceIds = _multiOutput.TargetDeviceIds.ToList();
        _settingsStore.Save(_settings);
        ShowMultiOutputOn();
    }

    private List<string> GetDefaultTargetIds()
    {
        try
        {
            var defaultId = _audio.GetDefaultDevice()?.Id;
            return _audio.GetOutputDevices()
                .Where(device => !string.Equals(device.Id, defaultId, StringComparison.OrdinalIgnoreCase))
                .Select(device => device.Id)
                .ToList();
        }
        catch (Exception ex) when (ex is InvalidOperationException or System.Runtime.InteropServices.COMException)
        {
            return new List<string>();
        }
    }

    private void OnMultiOutputInterrupted(object? sender, string deviceName)
    {
        _multiOutput.Stop();

        _settings.MultiOutputEnabled = false;
        _settingsStore.Save(_settings);

        ShowBalloon(string.Format(_strings.MultiOutputInterruptedFormat, deviceName), ToolTipIcon.Warning);
        RefreshStatus();
    }

    private void ShowMultiOutputOn()
    {
        var names = _multiOutput.TargetDeviceNames;
        ShowBalloon(string.Format(_strings.MultiOutputOnFormat, string.Join(" + ", names)), ToolTipIcon.Info);
    }

    private void RestoreMultiOutput()
    {
        if (!_settings.MultiOutputEnabled)
        {
            return;
        }

        if (_settings.MultiOutputDeviceIds.Count == 0 ||
            _multiOutput.Start(_settings.MultiOutputDeviceIds).Outcome != MultiOutputStartOutcome.Started)
        {
            _settings.MultiOutputEnabled = false;
            _settingsStore.Save(_settings);
        }
    }

    private void ToggleAutoStart()
    {
        var enabled = !_settings.StartWithWindows;

        try
        {
            AutoStart.SetEnabled(enabled);
            _settings.StartWithWindows = enabled;
            _settingsStore.Save(_settings);
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or System.Security.SecurityException or IOException)
        {
            ShowBalloon(string.Format(_strings.AutoStartErrorFormat, ex.Message), ToolTipIcon.Error);
            return;
        }

        ShowBalloon(enabled ? _strings.AutoStartEnabled : _strings.AutoStartDisabled, ToolTipIcon.Info);
    }

    private bool ApplyHotkeys(Hotkey hotkey, Hotkey multiOutputHotkey)
    {
        if (!_hotkeyWindow.Register(hotkey))
        {
            _hotkeyWindow.Register(_hotkey);
            return false;
        }

        if (!_hotkeyWindow.RegisterMultiOutput(multiOutputHotkey))
        {
            _hotkeyWindow.Register(_hotkey);
            _hotkeyWindow.RegisterMultiOutput(_multiOutputHotkey);
            return false;
        }

        _hotkey = hotkey;
        _multiOutputHotkey = multiOutputHotkey;
        _settings.Hotkey = hotkey.ToString();
        _settings.MultiOutputHotkey = multiOutputHotkey.ToString();
        _settingsStore.Save(_settings);
        return true;
    }

    private void ShowSettings()
    {
        using var form = new SettingsForm(
            _strings,
            _hotkey,
            _multiOutputHotkey,
            _settings.StartWithWindows,
            ApplyHotkeys);

        if (form.ShowDialog() != DialogResult.OK)
        {
            return;
        }

        if (_settings.StartWithWindows != form.StartWithWindows)
        {
            try
            {
                AutoStart.SetEnabled(form.StartWithWindows);
                _settings.StartWithWindows = form.StartWithWindows;
            }
            catch (Exception ex) when (ex is UnauthorizedAccessException or System.Security.SecurityException or IOException)
            {
                ShowBalloon(string.Format(_strings.AutoStartErrorFormat, ex.Message), ToolTipIcon.Error);
            }
        }

        _settingsStore.Save(_settings);
        RefreshStatus();
    }

    private void ShowAbout()
    {
        using var form = new AboutForm(_strings);
        form.ShowDialog();
    }

    private void RefreshStatus()
    {
        AudioOutputDevice? current;

        try
        {
            current = _audio.GetDefaultDevice();
        }
        catch (Exception)
        {
            current = null;
        }

        var text = current is null
            ? AppInfo.Name
            : $"{AppInfo.Name} — {current.Name}";

        _trayIcon.Text = text.Length > TooltipMaxLength
            ? text[..(TooltipMaxLength - 3)] + "..."
            : text;
    }

    private void ShowBalloon(string message, ToolTipIcon icon)
    {
        try
        {
            _trayIcon.ShowBalloonTip(2500, AppInfo.Name, message, icon);
        }
        catch (Exception ex) when (ex is InvalidOperationException or System.ComponentModel.Win32Exception)
        {
            // Notifications can fail (for example in a full screen session); ignore.
        }
    }

    private void ExitApplication()
    {
        _multiOutput.Dispose();
        _trayIcon.Visible = false;
        _trayIcon.Dispose();
        _hotkeyWindow.Dispose();
        _trayIconImage.Dispose();
        _menu.Dispose();
        ExitThread();
    }

    /// <summary>Keeps the tray menu readable on the dark theme.</summary>
    private sealed class DarkColorTable : ProfessionalColorTable
    {
        public override Color MenuItemSelected => Color.FromArgb(45, 35, 62);
        public override Color MenuItemSelectedGradientBegin => Color.FromArgb(45, 35, 62);
        public override Color MenuItemSelectedGradientEnd => Color.FromArgb(45, 35, 62);
        public override Color MenuItemBorder => Theme.Accent;
        public override Color MenuBorder => Theme.Border;
        public override Color ToolStripDropDownBackground => Theme.Background;
        public override Color ImageMarginGradientBegin => Theme.Background;
        public override Color ImageMarginGradientMiddle => Theme.Background;
        public override Color ImageMarginGradientEnd => Theme.Background;
        public override Color SeparatorDark => Theme.Border;
        public override Color SeparatorLight => Theme.Border;
        public override Color CheckBackground => Theme.Accent;
        public override Color CheckSelectedBackground => Theme.Accent;
        public override Color CheckPressedBackground => Theme.Accent;
    }
}
