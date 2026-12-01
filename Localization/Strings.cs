namespace NexSoundSwitch.Localization;

/// <summary>All user facing text, in English and Arabic.</summary>
internal sealed class Strings
{
    public Language CurrentLanguage { get; init; }

    public bool IsRtl => CurrentLanguage == Language.Arabic;

    // Tray menu
    public string SwitchToNext { get; init; } = string.Empty;
    public string OutputDevices { get; init; } = string.Empty;
    public string NoActiveDevices { get; init; } = string.Empty;
    public string LanguageMenu { get; init; } = string.Empty;
    public string Arabic { get; init; } = string.Empty;
    public string English { get; init; } = string.Empty;
    public string StartWithWindows { get; init; } = string.Empty;
    public string Settings { get; init; } = string.Empty;
    public string AboutMenuFormat { get; init; } = string.Empty;
    public string Exit { get; init; } = string.Empty;

    // Notifications
    public string OutputDeviceFormat { get; init; } = string.Empty;
    public string OnlyOneDevice { get; init; } = string.Empty;
    public string NoDevices { get; init; } = string.Empty;
    public string SwitchRefused { get; init; } = string.Empty;
    public string CouldNotSwitchFormat { get; init; } = string.Empty;
    public string CouldNotSwitchErrorFormat { get; init; } = string.Empty;
    public string HotkeyUnavailableFormat { get; init; } = string.Empty;
    public string AutoStartEnabled { get; init; } = string.Empty;
    public string AutoStartDisabled { get; init; } = string.Empty;
    public string AutoStartErrorFormat { get; init; } = string.Empty;

    // About dialog
    public string AboutTitleFormat { get; init; } = string.Empty;
    public string VersionLineFormat { get; init; } = string.Empty;
    public string AboutDescription { get; init; } = string.Empty;
    public string Developer { get; init; } = string.Empty;
    public string Project { get; init; } = string.Empty;
    public string TechLine { get; init; } = string.Empty;
    public string Close { get; init; } = string.Empty;
    public string CouldNotOpenProjectFormat { get; init; } = string.Empty;

    // Settings dialog
    public string SettingsTitleFormat { get; init; } = string.Empty;
    public string SettingsHeading { get; init; } = string.Empty;
    public string GlobalHotkey { get; init; } = string.Empty;
    public string HotkeyHint { get; init; } = string.Empty;
    public string AddModifier { get; init; } = string.Empty;
    public string HotkeyTakenFormat { get; init; } = string.Empty;
    public string Save { get; init; } = string.Empty;
    public string Cancel { get; init; } = string.Empty;

    public static Strings For(Language language) =>
        language == Language.Arabic ? Ar : En;

    public static readonly Strings En = new()
    {
        CurrentLanguage = Language.English,

        SwitchToNext = "Switch to next output device",
        OutputDevices = "Output devices",
        NoActiveDevices = "No active output devices",
        LanguageMenu = "Language",
        Arabic = "العربية",
        English = "English",
        StartWithWindows = "Start with Windows",
        Settings = "Settings…",
        AboutMenuFormat = "About {0}…",
        Exit = "Exit",

        OutputDeviceFormat = "Output device: {0}",
        OnlyOneDevice = "Only one active output device is available.",
        NoDevices = "No active output devices were found.",
        SwitchRefused = "Windows refused to change the default output device.",
        CouldNotSwitchFormat = "Could not switch to \"{0}\".",
        CouldNotSwitchErrorFormat = "Could not switch the output device: {0}",
        HotkeyUnavailableFormat = "The shortcut {0} could not be registered. Another application may already be using it.",
        AutoStartEnabled = "NexSoundSwitch will start with Windows.",
        AutoStartDisabled = "NexSoundSwitch will no longer start with Windows.",
        AutoStartErrorFormat = "Could not update the Windows startup entry: {0}",

        AboutTitleFormat = "About {0}",
        VersionLineFormat = "{0}  ·  Windows tray utility",
        AboutDescription = "Switches between your active audio output devices with a global hotkey.\nRuns quietly in the notification area with no main window.",
        Developer = "Developer",
        Project = "Project",
        TechLine = "C#  ·  .NET  ·  NAudio",
        Close = "Close",
        CouldNotOpenProjectFormat = "Could not open the project page:\n{0}",

        SettingsTitleFormat = "{0} settings",
        SettingsHeading = "Settings",
        GlobalHotkey = "Global hotkey",
        HotkeyHint = "Click the field, then press the key combination you want.",
        AddModifier = "Add at least one modifier key (Ctrl, Alt, Shift or Win).",
        HotkeyTakenFormat = "\"{0}\" is already used by another application. Try another combination.",
        Save = "Save",
        Cancel = "Cancel",
    };

    public static readonly Strings Ar = new()
    {
        CurrentLanguage = Language.Arabic,

        SwitchToNext = "التبديل إلى جهاز الإخراج التالي",
        OutputDevices = "أجهزة الإخراج",
        NoActiveDevices = "لا توجد أجهزة إخراج نشطة",
        LanguageMenu = "اللغة",
        Arabic = "العربية",
        English = "English",
        StartWithWindows = "التشغيل مع بدء تشغيل Windows",
        Settings = "الإعدادات…",
        AboutMenuFormat = "حول {0}…",
        Exit = "خروج",

        OutputDeviceFormat = "جهاز الإخراج: {0}",
        OnlyOneDevice = "يوجد جهاز إخراج نشط واحد فقط.",
        NoDevices = "لم يتم العثور على أي جهاز إخراج نشط.",
        SwitchRefused = "رفضت Windows تغيير جهاز الإخراج الافتراضي.",
        CouldNotSwitchFormat = "تعذّر التبديل إلى \"{0}\".",
        CouldNotSwitchErrorFormat = "تعذّر تبديل جهاز الإخراج: {0}",
        HotkeyUnavailableFormat = "تعذّر تسجيل الاختصار {0}. قد يكون تطبيق آخر يستخدمه بالفعل.",
        AutoStartEnabled = "سيبدأ NexSoundSwitch مع تشغيل Windows.",
        AutoStartDisabled = "لن يبدأ NexSoundSwitch مع تشغيل Windows بعد الآن.",
        AutoStartErrorFormat = "تعذّر تحديث إعداد بدء التشغيل: {0}",

        AboutTitleFormat = "حول {0}",
        VersionLineFormat = "{0}  ·  أداة في شريط المهام",
        AboutDescription = "يبدّل بين أجهزة إخراج الصوت النشطة عبر اختصار لوحة مفاتيح عالمي.\nيعمل بهدوء في منطقة الإشعارات دون نافذة رئيسية.",
        Developer = "المطوّر",
        Project = "المشروع",
        TechLine = "C#  ·  .NET  ·  NAudio",
        Close = "إغلاق",
        CouldNotOpenProjectFormat = "تعذّر فتح صفحة المشروع:\n{0}",

        SettingsTitleFormat = "إعدادات {0}",
        SettingsHeading = "الإعدادات",
        GlobalHotkey = "اختصار لوحة المفاتيح العالمي",
        HotkeyHint = "اضغط على الحقل ثم اضغط تركيبة المفاتيح التي تريدها.",
        AddModifier = "أضف مفتاحاً مساعداً واحداً على الأقل (Ctrl أو Alt أو Shift أو Win).",
        HotkeyTakenFormat = "\"{0}\" مستخدم بالفعل بواسطة تطبيق آخر. جرّب تركيبة أخرى.",
        Save = "حفظ",
        Cancel = "إلغاء",
    };
}
