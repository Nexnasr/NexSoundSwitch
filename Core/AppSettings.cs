namespace NexSoundSwitch.Core;

internal sealed class AppSettings
{
    /// <summary>Global hotkey in a human readable form, for example "Ctrl + Alt + S".</summary>
    public string Hotkey { get; set; } = NexSoundSwitch.Core.Hotkey.Default.ToString();

    /// <summary>Whether NexSoundSwitch is registered in the current user's Run key.</summary>
    public bool StartWithWindows { get; set; }

    /// <summary>"ar" or "en"; empty means follow the Windows display language.</summary>
    public string? Language { get; set; }
}
