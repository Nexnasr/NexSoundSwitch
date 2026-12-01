![NexSoundSwitch](Assets/logo.png)

# NexSoundSwitch

A tiny Windows tray utility that switches between your **active audio output devices** with a single global hotkey. No main window, no taskbar button — just one neon headphone icon in the notification area.

## Features

- **One global hotkey** — `Ctrl + Alt + S` by default, configurable — cycles through the active playback devices.
- **Tray only** — no window and no taskbar button; the menu lists every active device and marks the current default.
- **Remembers your settings** — hotkey and preferences are stored in `%APPDATA%\NexSoundSwitch\settings.json`.
- **Start with Windows** — optional autostart through the per-user `Run` key.
- **Bilingual UI** — Arabic and English, with RTL layout for Arabic; switch at any time from the tray menu.
- **About dialog** — developer details and the project link.

## Requirements

- Windows 10 or later (x64)
- [.NET 9 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/9.0), or publish a self-contained executable (see below)

## Build and run

```bash
git clone https://github.com/Nexnasr/NexSoundSwitch.git
cd NexSoundSwitch
dotnet build -c Release
./bin/Release/net9.0-windows/NexSoundSwitch.exe
```

Self-contained single file, so the target PC needs no .NET runtime:

```bash
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true
```

## Usage

1. Start `NexSoundSwitch.exe` — the headphone icon appears in the notification area.
2. Press `Ctrl + Alt + S` to switch to the next output device.
3. Left- or right-click the icon for the menu:

   | Item | Action |
   | --- | --- |
   | Switch to next output device | Same as the hotkey |
   | Output devices | Pick a device directly; the current default is checked |
   | Language | العربية / English |
   | Start with Windows | Toggle autostart |
   | Settings… | Record a new hotkey, toggle autostart |
   | About NexSoundSwitch… | Version, developer and project link |
   | Exit | Quit the app |

Settings are stored in `%APPDATA%\NexSoundSwitch\settings.json`.

## How it works

Device enumeration and the current default device come from [NAudio](https://github.com/naudio/NAudio) (`MMDeviceEnumerator`, WASAPI). Windows exposes no public API for *setting* the default playback device, so the app calls the undocumented `IPolicyConfig::SetDefaultEndpoint` interface — the same one the Sound control panel uses — for the Console, Multimedia and Communications roles at once.

## Notes

- Only devices in the **Active** state are cycled; disabled or unplugged devices are skipped.
- If another application already owns the hotkey, registration fails gracefully with a notification.

## العربية

**NexSoundSwitch** أداة صغيرة في شريط مهام ويندوز تبدّل بين أجهزة إخراج الصوت النشطة باختصار لوحة مفاتيح عالمي، دون أي نافذة رئيسية.

- الاختصار الافتراضي `Ctrl + Alt + S` وقابل للتغيير من «الإعدادات».
- قائمة الأيقونة تعرض كل الأجهزة النشطة وتضع علامة على الجهاز الحالي، ويمكن اختيار جهاز مباشرة.
- الواجهة بالعربية والإنجليزية (مع اتجاه RTL للعربية) وتُختار من قائمة **اللغة**.
- الإعدادات محفوظة في `%APPDATA%\NexSoundSwitch\settings.json`، والتشغيل التلقائي اختياري.

```bash
dotnet build -c Release
```

## Developer

NASR — https://github.com/Nexnasr
