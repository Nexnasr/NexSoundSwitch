![NexSoundSwitch](Assets/logo.png)

# NexSoundSwitch

A tiny Windows tray utility that switches between your **active audio output devices** with a single global hotkey — or plays the same sound on several devices at once. No main window, no taskbar button — just one neon headphone icon in the notification area.

## Features

- **One global hotkey** — `Ctrl + Alt + S` by default, configurable — cycles through the active playback devices.
- **Multi-output** — `Ctrl + Alt + M` by default, configurable — copies the sound from the current output device to any number of other devices, so speakers, headphones and HDMI play together. The sound is copied, not moved: the default device keeps playing.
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
3. Press `Ctrl + Alt + M` to play on several devices at once; the same shortcut switches the copy off again.
4. Left- or right-click the icon for the menu:

   | Item | Action |
   | --- | --- |
   | Switch to next output device | Same as the hotkey |
   | Output devices | Pick a device directly; the current default is checked |
   | Play on multiple devices | Start or stop copying the sound to the selected devices (same as `Ctrl + Alt + M`) |
   | Multi-output devices | Check every device that should play a copy of the sound |
   | Language | العربية / English |
   | Start with Windows | Toggle autostart |
   | Settings… | Record a new hotkey, toggle autostart |
   | About NexSoundSwitch… | Version, developer and project link |
   | Exit | Quit the app |

Settings are stored in `%APPDATA%\NexSoundSwitch\settings.json`.

## How it works

Device enumeration and the current default device come from [NAudio](https://github.com/naudio/NAudio) (`MMDeviceEnumerator`, WASAPI). Windows exposes no public API for *setting* the default playback device, so the app calls the undocumented `IPolicyConfig::SetDefaultEndpoint` interface — the same one the Sound control panel uses — for the Console, Multimedia and Communications roles at once.

Multi-output is built on the same NAudio stack: `WasapiLoopbackCapture` records whatever the default device is playing, and one `WasapiOut` per selected device renders that same buffer. WASAPI's shared mode resamples automatically, so devices with different formats can be mixed. The current default device is skipped because it already plays that sound, which also prevents feedback. Switching the default device while mirroring restarts the copy on the new device, and if a mirrored device is unplugged mirroring stops with a notification instead of failing silently.

## Notes

- Only devices in the **Active** state are cycled or mirrored; disabled or unplugged devices are skipped.
- Mirroring adds about 150 ms of latency on the copied devices and keeps the volume control of each device independent.
- If another application already owns the hotkey, registration fails gracefully with a notification.

## العربية

**NexSoundSwitch** أداة صغيرة في شريط مهام ويندوز تبدّل بين أجهزة إخراج الصوت النشطة باختصار لوحة مفاتيح عالمي، دون أي نافذة رئيسية.

- الاختصار الافتراضي `Ctrl + Alt + S` وقابل للتغيير من «الإعدادات».
- **التشغيل على عدة أجهزة (Multi-Output):** ينسخ صوت الجهاز الحالي إلى أجهزة أخرى في الوقت نفسه باختصار `Ctrl + Alt + M` أو من قائمة الأيقونة؛ الصوت يُنسخ ولا يُنقل فيبقى الجهاز الافتراضي يعمل. اختر الأجهزة من «أجهزة التشغيل المتعدد»، ويُعاد التشغيل تلقائياً عند تغيير الجهاز الافتراضي.
- قائمة الأيقونة تعرض كل الأجهزة النشطة وتضع علامة على الجهاز الحالي، ويمكن اختيار جهاز مباشرة.
- الواجهة بالعربية والإنجليزية (مع اتجاه RTL للعربية) وتُختار من قائمة **اللغة**.
- الإعدادات محفوظة في `%APPDATA%\NexSoundSwitch\settings.json`، والتشغيل التلقائي اختياري.

```bash
dotnet build -c Release
```

## Developer

NASR — https://github.com/Nexnasr
