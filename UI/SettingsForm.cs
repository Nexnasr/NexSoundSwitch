using System.Drawing;
using System.Windows.Forms;
using NexSoundSwitch.Core;
using NexSoundSwitch.Localization;

namespace NexSoundSwitch.UI;

internal sealed class SettingsForm : Form
{
    private readonly Strings _strings;
    private readonly Func<Hotkey, Hotkey, bool> _applyHotkeys;
    private readonly TextBox _hotkeyBox;
    private readonly TextBox _multiOutputHotkeyBox;
    private readonly Label _errorLabel;
    private readonly CheckBox _autoStartCheck;

    private Hotkey _selectedHotkey;
    private Hotkey _selectedMultiOutputHotkey;

    public SettingsForm(
        Strings strings,
        Hotkey switchHotkey,
        Hotkey multiOutputHotkey,
        bool startWithWindows,
        Func<Hotkey, Hotkey, bool> applyHotkeys)
    {
        _strings = strings;
        _applyHotkeys = applyHotkeys;
        _selectedHotkey = switchHotkey;
        _selectedMultiOutputHotkey = multiOutputHotkey;

        Text = string.Format(strings.SettingsTitleFormat, AppInfo.Name);
        ClientSize = new Size(420, 356);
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

        _hotkeyBox = CreateHotkeyBox(switchHotkey, 84);
        Controls.Add(_hotkeyBox);

        var multiOutputCaption = Theme.CreateLabel(strings.MultiOutputHotkey, 9f, Theme.Muted);
        multiOutputCaption.Location = new Point(24, 126);
        Controls.Add(multiOutputCaption);

        _multiOutputHotkeyBox = CreateHotkeyBox(multiOutputHotkey, 148);
        Controls.Add(_multiOutputHotkeyBox);

        var hint = Theme.CreateLabel(strings.HotkeyHint, 8.5f, Theme.Muted);
        hint.Location = new Point(24, 188);
        Controls.Add(hint);

        _errorLabel = Theme.CreateLabel(string.Empty, 8.5f, Theme.Error);
        _errorLabel.AutoSize = false;
        _errorLabel.Location = new Point(24, 210);
        _errorLabel.Size = new Size(372, 46);
        Controls.Add(_errorLabel);

        _autoStartCheck = new CheckBox
        {
            Text = strings.StartWithWindows,
            Checked = startWithWindows,
            AutoSize = true,
            Location = new Point(24, 262),
            Font = Theme.Regular(9.5f),
            ForeColor = Theme.Text,
            BackColor = Color.Transparent,
            FlatStyle = FlatStyle.Flat,
        };
        Controls.Add(_autoStartCheck);

        var save = Theme.CreateButton(strings.Save, primary: true);
        save.Location = new Point(24, 306);
        save.Size = new Size(110, 32);
        save.Click += OnSaveClick;
        Controls.Add(save);

        var cancel = Theme.CreateButton(strings.Cancel, primary: false);
        cancel.Location = new Point(146, 306);
        cancel.Size = new Size(110, 32);
        cancel.Click += (_, _) => { DialogResult = DialogResult.Cancel; Close(); };
        Controls.Add(cancel);

        AcceptButton = save;
        CancelButton = cancel;

        KeyDown += OnFormKeyDown;
    }

    public bool StartWithWindows => _autoStartCheck.Checked;

    private TextBox CreateHotkeyBox(Hotkey hotkey, int y) => new()
    {
        Location = new Point(24, y),
        Size = new Size(250, 30),
        Font = Theme.Semibold(11f),
        Text = hotkey.ToString(),
        ReadOnly = true,
        ShortcutsEnabled = false,
        BackColor = Theme.Surface,
        ForeColor = Theme.Text,
        BorderStyle = BorderStyle.FixedSingle,
        TextAlign = HorizontalAlignment.Center,
        // Kept LTR so the key order does not reverse in the Arabic UI.
        RightToLeft = System.Windows.Forms.RightToLeft.No,
    };

    private void OnFormKeyDown(object? sender, KeyEventArgs e)
    {
        var box = _hotkeyBox.Focused
            ? _hotkeyBox
            : _multiOutputHotkeyBox.Focused
                ? _multiOutputHotkeyBox
                : null;

        if (box is null)
        {
            return;
        }

        e.SuppressKeyPress = true;
        e.Handled = true;

        var candidate = ReadHotkey(e);
        if (candidate is not { } hotkey || !hotkey.IsValid)
        {
            _errorLabel.Text = _strings.AddModifier;
            return;
        }

        if (box == _hotkeyBox)
        {
            _selectedHotkey = hotkey;
        }
        else
        {
            _selectedMultiOutputHotkey = hotkey;
        }

        box.Text = hotkey.ToString();
        _errorLabel.Text = string.Empty;
    }

    private static Hotkey? ReadHotkey(KeyEventArgs e)
    {
        if (e.KeyCode is Keys.None or Keys.ControlKey or Keys.ShiftKey or Keys.Menu or Keys.LWin or Keys.RWin)
        {
            return null;
        }

        var modifiers = HotkeyModifiers.None;
        if (e.Control) modifiers |= HotkeyModifiers.Control;
        if (e.Alt) modifiers |= HotkeyModifiers.Alt;
        if (e.Shift) modifiers |= HotkeyModifiers.Shift;

        return new Hotkey(e.KeyCode, modifiers);
    }

    private void OnSaveClick(object? sender, EventArgs e)
    {
        if (!_selectedHotkey.IsValid || !_selectedMultiOutputHotkey.IsValid)
        {
            _errorLabel.Text = _strings.AddModifier;
            return;
        }

        if (!_applyHotkeys(_selectedHotkey, _selectedMultiOutputHotkey))
        {
            _errorLabel.Text = _strings.HotkeyPairTaken;
            return;
        }

        DialogResult = DialogResult.OK;
        Close();
    }
}
