[Bahasa Indonesia](README.md)

<p align="center">
  <img src="https://odlaver.github.io/tepi/assets/img/readme-banner.jpg" alt="Tepi, a dynamic island for Windows and Android">
</p>

<p align="center">
  <a href="https://github.com/odlaver/tepi/releases/latest/download/Tepi.exe"><b>Download for Windows</b></a>
  ·
  <a href="https://github.com/odlaver/tepi-android/releases/latest"><b>Download for Android</b></a>
  ·
  <a href="https://odlaver.github.io/tepi/">Website</a>
  ·
  <a href="https://github.com/odlaver/tepi/releases">All releases</a>
</p>

# Tepi

Tepi sits quietly at the top edge of the screen and grows when something happens: a song and its lyrics, a coding agent asking for permission, an assignment nearing its deadline, an incoming message, a timer, even prayer time. Its look is Liquid Glass with spring motion. The exe is about 2.5 MB, native C# with no browser engine, available in Indonesian and English, with other languages through [translation files](docs/terjemahan.md).

There is also [Tepi Android](https://github.com/odlaver/tepi-android): an island around the front camera of the phone, which connects to the laptop by scanning a QR code.

## New in 2.6.5

- **Clear liquid glass**: clear glass with a thin rim light along its edges. The island, Dock, cards, lyric window, top bar, and right-click menus all use it. There are options for **Clarity** (Dense, Balanced, Clear), Rim light follows the pointer, Liquid shapes, and Follow Windows, plus five backgrounds for the lyric window.
- **Full clipboard history**: images and files are recorded too, can be searched and pinned, and 1 to 9 pastes right away. Passwords and tokens are never stored. **Save history** and **Paste as plain text** are optional.
- **Screen capture**: **Record screen** to MP4 or GIF through the ffmpeg you already have installed, **Delayed screenshot**, and **Pin screenshot**. Turn them on in Settings › Shelf and files.
- **Receive files by QR**: a phone on the same Wi-Fi scans the QR on the island and sends files from its browser, with no app. The port is open only while the QR is shown.
- **Windows and desktops**: **Tile window** (halves, thirds, quarters) from the top bar menu or shortcuts, **End task** in the Dock, and a virtual desktop marker in the top bar.
- **A fuller Dock**: folders in the Dock as a list or a grid, arranged tray icons, icon groups, icons of your choice, the Dock on the left or right, and it follows the Windows taskbar position. **Hot corners** run an action when the pointer is pushed into a screen corner.
- **Search capsule and profiles**: the capsule finds apps, files, and Settings pages. Once **More results in the search capsule** is turned on in Settings › Dock › Behavior, it also understands calculations, conversions, and offline commands, and finds open windows, settings rows, paths the way Win+R does, and clipboard items. Four ready-made **profiles** are in Settings › Basics › Profiles.
- **Agents and scripts**: Cursor and Factory Droid (monitoring only), agents in WSL and over SSH, a 7-day agent history, an **MCP server**, and `--activity` and `--item` for activities and items from scripts. See the [protocol](docs/protokol.md) (in Indonesian).
- **Tidier Settings**: each page starts with its feature's main switch, rarely used options move to a page inside, and Dock is split by concern. The 12-step **Settings tour** introduces the main shortcuts.
- **The smaller ones**: automatic Windows dark mode, a lyric line and app menus in the top bar, lyric translation, dropping .lrc files on the lyric window, eyes that follow the beat, an idle screen, rounded screen corners, power saving on battery, other languages through translation files, and the **Load** and **Health check** pages in Settings › About.

Features that keep running in the background stay off until you turn them on in Settings.

Since 2.6.4: the **search capsule** (Win+Alt+Space), **point and ask**, **chosen lyrics and Latin letters**, an **exam countdown**, and more complete Windows shortcuts.

Since 2.6.3: the **top bar view** with the island as a notch, the **lyric window**, and Downloads and Recycle Bin in the Dock.

Since 2.6.2: **Always listening** without pressing a key, **device and song commands** by voice, and the **Set up voice and AI** page.

Since 2.6.1: **the island anywhere**, a **Dock** that can replace the taskbar, **chatting with Tepi**, and **fix and translate** text.

Since 2.6: hands-free **Dictation**, **Ask Tepi** that works without internet, and **Call transcripts** without a bot.

The full notes are on the [release page](https://github.com/odlaver/tepi/releases/latest).

## What it does

| | |
|---|---|
| **Music and lyrics** | Spotify, YouTube, Apple Music, and other players. Synced lyrics sweep word by word, or show in a lyric window of their own with a translation under each line; the visualizer reads the sound that is actually playing. |
| **Coding agents** | Claude Code, Codex, Antigravity, Copilot CLI, Cursor, and Factory Droid, including ones running in WSL or over SSH; each session is labeled with its agent. Session status, work plan, quota for each agent, a 7-day history, and permission requests from Claude Code and Codex that you can answer from the island. Other agents that support MCP can use the island through `Tepi.exe --mcp`. [More](docs/agen.md) |
| **Classes** | Assignments and schedule from [Kulia](https://kulia.live), Notion, Todoist, and iCal calendars. [More](docs/integrasi.md) |
| **Messages** | WhatsApp, Telegram, Discord, Teams, Slack, and email from the Windows notification center. One message, one banner: no duplicate with the Windows or phone banner. |
| **Dictation and calls** | Hold the right Ctrl, speak, release: the text is pasted into any app, in Indonesian mixed with English terms. A dictionary of terms and snippets; speech is turned into text by Groq, OpenAI, a custom server, or offline on this laptop. Record a call without a bot into a transcript with You and Other party, plus a summary and to-dos. Ask Tepi sets reminders, timers, and notes from ordinary sentences, and passes other commands to the text service you choose (Groq, OpenAI, Claude, Gemini, Ollama, and others). [More](docs/fitur.md) |
| **Phone** | OTP codes, notifications, battery, and two-way file transfer with Tepi Android. Any phone can also send files by QR without an app. [More](docs/hp.md) |
| **Shelf, clipboard, and Convert** | Drag files onto the island to hold them for a while, or convert them to JPG, PDF, MP3, DOCX, and more. Clipboard history holds text, images, and files, and can be searched and pinned. Tidy Downloads, with Undo. |
| **Controls** | Per-app volume, brightness, Wi-Fi, Bluetooth, microphone, dark mode, keep the laptop awake, and a timer. |
| **Reminders** | Prayer times (calculated on the laptop, no internet), weather and rain, drinking water, eye breaks, stretching. |
| **Mini** | A small click-through sliver with two eyes that blink and show expressions. |
| **Dock and top bar** | A glass Dock on the bottom edge that can replace the taskbar, and a top bar view with menus, status, and a clock, with the island as a notch. Folders, icon groups, window tiling, and hot corners are included. All of it is optional and does not turn on by itself when installed. |
| **More** | [Teleprompter](docs/teleprompter.md), camera mirror, quick notes, screenshot preview and screen recording, meeting mode, flash drives, [scripts](docs/skrip.md), and full keyboard navigation. |

The full feature list and how to use it is in [Features and usage](docs/fitur.md).

## Install

1. Download [**Tepi.exe**](https://github.com/odlaver/tepi/releases/latest/download/Tepi.exe) and run it.
2. If Windows SmartScreen warns you, choose **More info** then **Run anyway**. The exe is not signed yet; [how to check that the exe is genuine](docs/privasi-keamanan.md#tanda-tangan-kode).
3. The Tepi icon appears in the system tray. Point at the island on the top edge of the screen to open the panel.

Requirements: Windows 10 version 2004 or later, or Windows 11, 64-bit. Tepi tells you when a new version is out: right-click the Tepi icon, then **Update**.

For a phone: install the APK from [tepi-android](https://github.com/odlaver/tepi-android/releases/latest) (Android 10 or later), then follow the [pairing steps](docs/hp.md#menyambungkan).

## Documentation

The documents in `docs/` are written in Indonesian.

| Topic | Contents |
|---|---|
| [Features and usage](docs/fitur.md) | All features, gestures, menus, and keyboard navigation |
| [Settings](docs/pengaturan.md) | What each Settings page holds, and every `settings.ini` key |
| [Tepi Android and phone](docs/hp.md) | What goes over the phone link, and how to pair |
| [Coding agents](docs/agen.md) | Connecting agents, WSL and SSH, answering permissions, chat to a session, quota per agent, the MCP server |
| [Integrations](docs/integrasi.md) | Kulia, Notion, Todoist, iCal calendars, and message notifications |
| [Theme packs](docs/paket-tema.md) | Your own colors, emblems, mascots, greetings, and sounds |
| [Teleprompter](docs/teleprompter.md) | A script on the top edge of the screen, near the camera |
| [Scripts](docs/skrip.md) | `Tepi.exe --notify`, `--run`, `--activity`, `--item`, and `--mcp` from a terminal |
| [Protocol](docs/protokol.md) | The `Tepi.exe` contract and local address for scripts and plugins |
| [Script examples](docs/contoh-skrip.md) | Build, GitHub Actions, ffmpeg, and yt-dlp in the island |
| [Translations](docs/terjemahan.md) | Writing your own language file for Tepi |
| [Performance](docs/performa.md) | CPU and memory measurements |
| [Privacy and security](docs/privasi-keamanan.md) | Outside services contacted, the security model, code signing |

Theme packs can also be made in the [pack builder](https://odlaver.github.io/tepi/pack/) without touching files.

## Build it yourself

No SDK needed. The C# compiler for .NET Framework 4.8 is already in Windows:

```
build.cmd
```

The result is `Tepi.exe` in the same folder. Environment variables for development are listed in [Settings](docs/pengaturan.md#pengaturan-lanjutan).

## Security

Found a vulnerability? Report it privately through the **Security › Report a vulnerability** tab of this repo, not through a public issue.

## License

[MIT](LICENSE), made by R. Revaldo Vabiansyah ([@odlaver](https://github.com/odlaver)).
