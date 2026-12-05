using System.Windows.Forms;

namespace NexSoundSwitch.Core;

[Flags]
internal enum HotkeyModifiers : uint
{
    None = 0x0000,
    Alt = 0x0001,
    Control = 0x0002,
    Shift = 0x0004,
    Win = 0x0008,

    /// <summary>MOD_NOREPEAT: do not produce repeated WM_HOTKEY messages while the keys are held.</summary>
    NoRepeat = 0x4000,
}

internal readonly record struct Hotkey(Keys Key, HotkeyModifiers Modifiers)
{
    public static Hotkey Default => new(Keys.S, HotkeyModifiers.Control | HotkeyModifiers.Alt);

    public static Hotkey MultiOutputDefault => new(Keys.M, HotkeyModifiers.Control | HotkeyModifiers.Alt);

    public bool IsValid => Key != Keys.None && (Modifiers & ~HotkeyModifiers.NoRepeat) != HotkeyModifiers.None;

    public override string ToString()
    {
        var parts = new List<string>(5);

        if (Modifiers.HasFlag(HotkeyModifiers.Control)) parts.Add("Ctrl");
        if (Modifiers.HasFlag(HotkeyModifiers.Alt)) parts.Add("Alt");
        if (Modifiers.HasFlag(HotkeyModifiers.Shift)) parts.Add("Shift");
        if (Modifiers.HasFlag(HotkeyModifiers.Win)) parts.Add("Win");
        parts.Add(KeyName(Key));

        return string.Join(" + ", parts);
    }

    public static bool TryParse(string? text, out Hotkey hotkey)
    {
        hotkey = Default;

        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        var parts = text.Split('+', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length < 2)
        {
            return false;
        }

        var modifiers = HotkeyModifiers.None;

        for (var i = 0; i < parts.Length - 1; i++)
        {
            switch (parts[i].ToLowerInvariant())
            {
                case "ctrl":
                case "control":
                    modifiers |= HotkeyModifiers.Control;
                    break;
                case "alt":
                    modifiers |= HotkeyModifiers.Alt;
                    break;
                case "shift":
                    modifiers |= HotkeyModifiers.Shift;
                    break;
                case "win":
                case "windows":
                    modifiers |= HotkeyModifiers.Win;
                    break;
                default:
                    return false;
            }
        }

        if (!TryParseKey(parts[^1], out var key))
        {
            return false;
        }

        hotkey = new Hotkey(key, modifiers);
        return hotkey.IsValid;
    }

    private static string KeyName(Keys key)
    {
        if (key is >= Keys.D0 and <= Keys.D9)
        {
            return ((char)('0' + (key - Keys.D0))).ToString();
        }

        if (key is >= Keys.NumPad0 and <= Keys.NumPad9)
        {
            return "Num " + (key - Keys.NumPad0);
        }

        return key.ToString();
    }

    private static bool TryParseKey(string token, out Keys key)
    {
        key = Keys.None;

        if (token.Length == 1 && char.IsDigit(token[0]))
        {
            key = Keys.D0 + (token[0] - '0');
            return true;
        }

        if (!Enum.TryParse(token, ignoreCase: true, out key))
        {
            return false;
        }

        // Single modifier keys cannot be used as the trigger key.
        return key is not (Keys.ControlKey or Keys.ShiftKey or Keys.Menu or Keys.LWin or Keys.RWin);
    }
}
