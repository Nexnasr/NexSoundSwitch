using System.Drawing;
using System.Windows.Forms;
using NexSoundSwitch.Core;
using NexSoundSwitch.Localization;

namespace NexSoundSwitch.UI;

internal sealed class SettingsForm : Form
{
    private readonly Strings _strings;
    private readonly Func<Hotkey, bool> _applyHotkey;
    private readonly TextBox _hotkeyBox;
    private readonly Label _errorLabel;
    private readonly CheckBox _autoStartCheck;

    private Hotkey _selectedHotkey;

    public SettingsForm(Strings strings, Hotkey current, bool startWithWindows, Func<Hotkey, bool> applyHotkey)
    {
        _strings = strings;
        _applyHotkey = applyHotkey;
        _selectedHotkey = current;

        Text = string.Format(strings.SettingsTitleFormat, AppInfo.Name);
        ClientSize = new Size(420, 300);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Theme.Background;
        ForeColor = Theme.Text;
        AutoScaleMode = AutoScaleMode.Dpi;
        Icon = AppIcons.WindowIcon;
        KeyPreview = true;

        RightToLeft = strings.IsRtl ? System.Windows.Forms.RightToLeft.Yes : System.Windows.Forms.RightToLeft.No;
        RightToLeftLayout = strings.IsRtl;

        var title = Theme.CreateLabel(strings.SettingsHeading, 15f, Theme.AccentSoft, semibold: true);
        title.Location = new Point(24, 18);
        Controls.Add(title);

        var hotkeyCaption = Theme.CreateLabel(strings.GlobalHotkey, 9f, Theme.Muted);
        hotkeyCaption.Location = new Point(24, 62);
        Controls.Add(hotkeyCaption);

        _hotkeyBox = new TextBox
        {
            Location = new Point(24, 84),
            Size = new Size(250, 30),
            Font = Theme.Semibold(11f),
            Text = current.ToString(),
            ReadOnly = true,
            ShortcutsEnabled = false,
            BackColor = Theme.Surface,
            ForeColor = Theme.Text,
            BorderStyle = BorderStyle.FixedSingle,
            TextAlign = HorizontalAlignment.Center,
            // Kept LTR so the key order does not reverse in the Arabic UI.
            RightToLeft = System.Windows.Forms.RightToLeft.No,
        };
        Controls.Add(_hotkeyBox);

        var hint = Theme.CreateLabel(strings.HotkeyHint, 8.5f, Theme.Muted);
        hint.Location = new Point(24, 122);
        Controls.Add(hint);

        _errorLabel = Theme.CreateLabel(string.Empty, 8.5f, Theme.Error);
        _errorLabel.AutoSize = false;
        _errorLabel.Location = new Point(24, 146);
        _errorLabel.Size = new Size(372, 46);
        Controls.Add(_errorLabel);

        _autoStartCheck = new CheckBox
        {
            Text = strings.StartWithWindows,
            Checked = startWithWindows,
            AutoSize = true,
            Location = new Point(24, 202),
            Font = Theme.Regular(9.5f),
            ForeColor = Theme.Text,
            BackColor = Color.Transparent,
            FlatStyle = FlatStyle.Flat,
        };
        Controls.Add(_autoStartCheck);

        var save = Theme.CreateButton(strings.Save, primary: true);
        save.Location = new Point(24, 250);
        save.Size = new Size(110, 32);
        save.Click += OnSaveClick;
        Controls.Add(save);

        var cancel = Theme.CreateButton(strings.Cancel, primary: false);
        cancel.Location = new Point(146, 250);
        cancel.Size = new Size(110, 32);
        cancel.Click += (_, _) => { DialogResult = DialogResult.Cancel; Close(); };
        Controls.Add(cancel);

        AcceptButton = save;
        CancelButton = cancel;

        KeyDown += OnFormKeyDown;
    }

    public bool StartWithWindows => _autoStartCheck.Checked;

    private void OnFormKeyDown(object? sender, KeyEventArgs e)
    {
        if (!_hotkeyBox.Focused)
        {
            return;
        }

        e.SuppressKeyPress = true;
        e.Handled = true;
        CaptureHotkey(e);
    }

    private void CaptureHotkey(KeyEventArgs e)
    {
        if (e.KeyCode is Keys.None or Keys.ControlKey or Keys.ShiftKey or Keys.Menu or Keys.LWin or Keys.RWin)
        {
            return;
        }

        var modifiers = HotkeyModifiers.None;
        if (e.Control) modifiers |= HotkeyModifiers.Control;
        if (e.Alt) modifiers |= HotkeyModifiers.Alt;
        if (e.Shift) modifiers |= HotkeyModifiers.Shift;

        var candidate = new Hotkey(e.KeyCode, modifiers);
        if (!candidate.IsValid)
        {
            _errorLabel.Text = _strings.AddModifier;
            return;
        }

        _selectedHotkey = candidate;
        _hotkeyBox.Text = candidate.ToString();
        _errorLabel.Text = string.Empty;
    }

    private void OnSaveClick(object? sender, EventArgs e)
    {
        if (!_selectedHotkey.IsValid)
        {
            _errorLabel.Text = _strings.AddModifier;
            return;
        }

        if (!_applyHotkey(_selectedHotkey))
        {
            _errorLabel.Text = string.Format(_strings.HotkeyTakenFormat, _selectedHotkey);
            return;
        }

        DialogResult = DialogResult.OK;
        Close();
    }
}
