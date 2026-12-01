namespace NexSoundSwitch.Core;

internal static class AppInfo
{
    public const string Name = "NexSoundSwitch";
    public const string Developer = "NASR";
    public const string RepositoryUrl = "https://github.com/Nexnasr/NexSoundSwitch";

    public static string Version =>
        typeof(AppInfo).Assembly.GetName().Version is { } version
            ? version.ToString(3)
            : "1.0.0";
}
