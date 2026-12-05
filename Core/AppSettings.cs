namespace NexSoundSwitch.Core;

internal sealed class AppSettings
{
    /// <summary>Global hotkey in a human readable form, for example "Ctrl + Alt + S".</summary>
    public string Hotkey { get; set; } = NexSoundSwitch.Core.Hotkey.Default.ToString();

    /// <summary>Global hotkey that turns multi-output on and off, for example "Ctrl + Alt + M".</summary>
    public string MultiOutputHotkey { get; set; } = NexSoundSwitch.Core.Hotkey.MultiOutputDefault.ToString();

    /// <summary>Whether audio was being mirrored when the app last ran.</summary>
    public bool MultiOutputEnabled { get; set; }

    /// <summary>Device ids that receive a copy of the sound while multi-output is on.</summary>
    public List<string> MultiOutputDeviceIds { get; set; } = new();

    /// <summary>Whether NexSoundSwitch is registered in the current user's Run key.</summary>
    public bool StartWithWindows { get; set; }

    /// <summary>"ar" or "en"; empty means follow the Windows display language.</summary>
    public string? Language { get; set; }
}
