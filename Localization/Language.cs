using System.Globalization;

namespace NexSoundSwitch.Localization;

internal enum Language
{
    English,
    Arabic,
}

internal static class LanguageExtensions
{
    public static string ToSettingValue(this Language language) =>
        language == Language.Arabic ? "ar" : "en";

    public static Language? ParseSettingValue(string? value) =>
        value?.Trim().ToLowerInvariant() switch
        {
            "ar" or "arabic" => Language.Arabic,
            "en" or "english" => Language.English,
            _ => null,
        };

    public static Language DetectFromOperatingSystem() =>
        CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ar"
            ? Language.Arabic
            : Language.English;
}
