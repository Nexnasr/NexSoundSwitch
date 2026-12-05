using System.Windows.Forms;

namespace NexSoundSwitch.Core;

/// <summary>
/// A hidden window whose only purpose is to receive WM_HOTKEY messages.
/// </summary>
internal sealed class HotkeyWindow : NativeWindow, IDisposable
{
    private const int SwitchHotkeyId = 0x4E53; // "NS"
    private const int MultiOutputHotkeyId = 0x4E54;

    private readonly HashSet<int> _registered = new();

    public HotkeyWindow()
    {
        CreateHandle(new CreateParams
        {
            Caption = "NexSoundSwitch.HotkeyWindow",
            X = 0,
            Y = 0,
            Width = 0,
            Height = 0,
            Style = 0,
            ExStyle = 0,
        });
    }

    /// <summary>Raised when the switch-to-next-device shortcut is pressed.</summary>
    public event EventHandler? HotkeyPressed;

    /// <summary>Raised when the multi-output shortcut is pressed.</summary>
    public event EventHandler? MultiOutputHotkeyPressed;

    public bool Register(Hotkey hotkey) => Register(SwitchHotkeyId, hotkey);

    public bool RegisterMultiOutput(Hotkey hotkey) => Register(MultiOutputHotkeyId, hotkey);

    public void Unregister()
    {
        Unregister(SwitchHotkeyId);
        Unregister(MultiOutputHotkeyId);
    }

    private bool Register(int id, Hotkey hotkey)
    {
        Unregister(id);

        if (!hotkey.IsValid || Handle == IntPtr.Zero)
        {
            return false;
        }

        var registered = NativeMethods.RegisterHotKey(
            Handle,
            id,
            hotkey.Modifiers | HotkeyModifiers.NoRepeat,
            hotkey.Key);

        if (registered)
        {
            _registered.Add(id);
        }

        return registered;
    }

    private void Unregister(int id)
    {
        if (!_registered.Remove(id) || Handle == IntPtr.Zero)
        {
            return;
        }

        NativeMethods.UnregisterHotKey(Handle, id);
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == NativeMethods.WmHotkey)
        {
            var id = m.WParam.ToInt32();

            if (id == SwitchHotkeyId)
            {
                HotkeyPressed?.Invoke(this, EventArgs.Empty);
                return;
            }

            if (id == MultiOutputHotkeyId)
            {
                MultiOutputHotkeyPressed?.Invoke(this, EventArgs.Empty);
                return;
            }
        }

        base.WndProc(ref m);
    }

    public void Dispose()
    {
        Unregister();

        if (Handle != IntPtr.Zero)
        {
            DestroyHandle();
        }
    }
}
