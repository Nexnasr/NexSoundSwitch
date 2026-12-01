using System.Drawing;
using System.Reflection;

namespace NexSoundSwitch.Core;

internal static class AppIcons
{
    private const string IconResourceName = "NexSoundSwitch.AppIcon.ico";
    private const string LogoResourceName = "NexSoundSwitch.Logo.png";

    private static readonly Lazy<Icon> WindowIconLazy = new(() => LoadIcon(new Size(32, 32)));

    private static Assembly Assembly => typeof(AppIcons).Assembly;

    /// <summary>Icon used in dialog title bars; shared for the lifetime of the process.</summary>
    public static Icon WindowIcon => WindowIconLazy.Value;

    public static Icon LoadIcon(Size size)
    {
        using var stream = Assembly.GetManifestResourceStream(IconResourceName);
        if (stream is null)
        {
            return SystemIcons.Application;
        }

        return new Icon(stream, size);
    }

    public static Image? LoadLogo()
    {
        using var stream = Assembly.GetManifestResourceStream(LogoResourceName);
        if (stream is null)
        {
            return null;
        }

        using var image = Image.FromStream(stream);
        return new Bitmap(image);
    }
}
