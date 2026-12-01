using System.Windows.Forms;

namespace NexSoundSwitch.Core;

/// <summary>
/// A hidden window whose only purpose is to receive WM_HOTKEY messages.
/// </summary>
internal sealed class HotkeyWindow : NativeWindow, IDisposable
{
    private const int HotkeyId = 0x4E53; // "NS"

    private bool _registered;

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

    public event EventHandler? HotkeyPressed;

    public bool Register(Hotkey hotkey)
    {
        Unregister();

        if (!hotkey.IsValid || Handle == IntPtr.Zero)
        {
            return false;
        }

        _registered = NativeMethods.RegisterHotKey(
            Handle,
            HotkeyId,
            hotkey.Modifiers | HotkeyModifiers.NoRepeat,
            hotkey.Key);

        return _registered;
    }

    public void Unregister()
    {
        if (!_registered || Handle == IntPtr.Zero)
        {
            return;
        }

        NativeMethods.UnregisterHotKey(Handle, HotkeyId);
        _registered = false;
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == NativeMethods.WmHotkey && m.WParam.ToInt32() == HotkeyId)
        {
            HotkeyPressed?.Invoke(this, EventArgs.Empty);
            return;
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
