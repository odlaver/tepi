(function () {
  "use strict";
  window.__desk = true;

  var html = document.documentElement;
  function $(s, r) { return (r || document).querySelector(s); }
  function $$(s, r) { return Array.prototype.slice.call((r || document).querySelectorAll(s)); }
  function on(el, ev, fn, o) { if (el) el.addEventListener(ev, fn, o); }
  function raf(fn) { return requestAnimationFrame(fn); }
  var osStill = window.matchMedia("(prefers-reduced-motion: reduce)");
  var phone = window.matchMedia("(max-width: 719px)");
  var finePtr = window.matchMedia("(hover: hover) and (pointer: fine)");
  function still() { return html.hasAttribute("data-still") || (osStill.matches && html.getAttribute("data-motion") !== "on"); }
  function ms(n) { return still() ? 0 : n; }

  // ---------- Language ----------
  var EN = {
    "skip": "Skip to download",
    "tb.label": "Top bar menus", "tb.tepi": "Tepi menu", "tb.file": "File", "tb.edit": "Edit", "tb.view": "View", "tb.win": "Window", "tb.help": "Help",
    "vd.label": "Virtual desktops", "vd.1": "Desktop 1", "vd.2": "Desktop 2", "vd.3": "Desktop 3",
    "nav.download": "Download",
    "q.title": "Quick settings", "alt.panel": "The Overview panel: song, Focus timer, class, messages, and agent", "shot.panel": "Overview panel", "alt.lirik": "The island playing a song with its lyric line", "shot.lirik": "Lyrics on the island", "alt.pesan": "An incoming message toast on the island", "shot.pesan": "Incoming message", "alt.start": "The Start card: pinned apps, recent files, all apps", "shot.start": "Start card", "alt.cepat": "The quick settings card with 15 tiles, brightness, and volume", "shot.cepat": "Quick settings", "alt.kalender": "The notifications and calendar card", "shot.kalender": "Notifications and calendar", "alt.cari": "The search capsule working out 15% of 240,000", "shot.cari": "Search capsule", "alt.tata": "The Window menu in the top bar with Tile window", "shot.tata": "Tile window", "alt.setelan": "Tepi settings, the Theme and color page", "shot.setelan": "Tepi settings", "alt.lirikjendela": "The lyrics window on the desktop", "shot.lirikjendela": "Lyrics window", "q.wifi": "Wi-Fi", "q.bt": "Bluetooth", "q.awake": "Awake", "q.mic": "Microphone", "q.plane": "Airplane mode", "q.saver": "Energy saver", "q.night": "Night light",
    "q.a11y": "Accessibility", "q.a11y.s": "Choose", "q.cast": "Cast", "q.cast.s": "To another screen", "q.proj": "Project", "q.proj.s": "Display mode", "q.hot": "Hotspot", "q.near": "Nearby sharing", "q.near.s": "Settings", "q.kb": "Keyboard",
    "q.on": "On", "q.off": "Off", "q.turnon": "Turning on…", "q.turnoff": "Turning off…", "q.mute": "Mute", "q.unmute": "Unmute", "q.tset": "Tepi settings", "q.wset": "Windows settings",
    "cal.nset": "Notification settings", "cal.none": "No new notifications", "cal.set": "Date and time", "fk.less": "Shorter", "fk.more": "Longer", "fk.stop": "Stop focus", "cap.open": "Search capsule (Ctrl+K)", "cap.short": "Search", "cap.title": "Search capsule", "cap.results": "Results",
    "cap.ph": "Search windows, settings, or work out 15% of 240,000",
    "isle.label": "Tepi island", "isle.panel": "Island panel", "isle.tabs": "Panel tabs",
    "pt.home": "Overview", "pt.music": "Music", "pt.agent": "Agents", "pt.rem": "Reminders",
    "m.play": "Play", "m.pause": "Pause", "m.lyrics": "Lyrics", "m.prev": "Previous song", "m.next": "Next song",
    "t.start": "Start", "t.pause": "Pause", "t.reset": "Reset", "st.wait": "Loading settings…", "ag.plan": "Plan", "agp.1": "Read the profile component", "agp.2": "Tidy the photo spacing and size", "agp.3": "Changing the contact button colour", "agp.4": "Rebuild and check for errors", "agp.5": "Write a summary of the changes", "pr.title": "Prayer times", "pr.pick": "Choose a city", "st.all": "All apps", "st.recent": "Recent", "st.me": "You", "st.power": "Power", "st.sleep": "Sleep", "st.restart": "Restart", "ago.now": "just now", "ago.m": "{0} min ago", "ago.h": "{0} h ago", "ago.d": "{0} d ago", "cap.best": "Best match", "cap.wins": "Open windows", "cap.rows": "Tepi settings", "cap.web": "Web", "cap.webd": "Search the web", "cap.run": "Enter runs it", "cap.shotdir": "Pictures › Screenshots", "cap.feat": "Tepi features", "cap.guide": "Guide", "cap.find": "Search apps, files, settings, and Tepi features",
    "ag.sum.done": "situs-tepi · 5 of 5 steps",
    "msg.text": "I uploaded the report draft to the group folder.",
    "ag.wait": "waiting for permission", "ag.fin": "done",
    "ag.always": "Always", "ag.deny": "Deny", "ag.allow": "Allow",
    "ag.ok": "Allowed. The agent carries on.", "ag.okall": "Allowed, and for identical requests in this session too.", "ag.no": "Denied. The agent stops here.", "ag.again": "Ask again",
    "r.drink": "Water", "r.set": "Set for 10 seconds",
    "r.eye": "Eye break", "r.stretch": "Stretch",
    "desk.icons": "Desktop icons",
    "ico.new": "What's new 2.6.8", "ico.feat": "Features", "ico.perf": "Performance", "ico.priv": "Privacy", "ico.shots": "Screenshots", "ico.pack": "Theme packs", "ico.set": "Tepi settings", "ico.ig": "Instagram",
    "hero.title": "A dynamic island for Windows and Android.",
    "hero.lead": "On a laptop, the island sits at the top edge for music, messages, timers, and coding agents, next to a top bar and a Dock that can replace the taskbar. On a phone, it sits around the front camera and connects to the laptop with a QR code.",
    "cta.download": "Download for Windows", "cta.android": "Download for Android",
    "meta.free": "Free", "meta.os": "Windows 10 and 11", "meta.dl": "downloads", "hero.source": "Source code",
    "note.platform": "Tepi is available for Windows 10 and 11, and Android 8 or later.", "note.kolab": "Linux, Mac, and iPhone versions are open for collaboration",
    "trio.isle": "Grows when something happens, then settles back. Rest the cursor on it for the panel.",
    "trio.bar": "Top bar", "trio.bar.d": "The front app's menus, the tray, and the clock, with the island in the middle.",
    "trio.dock": "Apps, folders, and the Start card, replacing the taskbar if you want.",
    "hero.hint": "This page is a desktop: the island, top bar, and Dock on it work.",
    "hero.new": "What's new in 2.6.8",
    "foot.by": "Made by R. Revaldo Vabiansyah", "foot.social": "odlaver on social media", "foot.project": "Tepi project",
    "foot.pack": "Theme packs", "foot.src": "Source code", "foot.rel": "Releases", "foot.mit": "MIT License",
    "new.title": "What's new in", "new.lead": "What changed since 2.6.7.",
    "news.count.a": "Downloaded", "news.count.b": "times, across every Windows release",
    "fi.off": "Without the island",
    "fi.off.d": "Use the Dock alone. Notifications and reminders appear as cards above it. The island only comes out when it is needed, for example for an agent approval or dictation. The switch is in Settings › Island.",
    "fd.widget": "Dock widgets",
    "fd.widget.d": "Small boxes on the Dock for the time, music, weather, calendar, timer, battery, and AI quota used.",
    "fd.desk": "Virtual desktops",
    "fd.desk.d": "An app opened on a new desktop stays there. Tray icons that never reach the Dock show up as stand-ins.",
    "ff.send": "Send to phone by QR",
    "ff.send.d": "Turn it on in Settings › Files and screen, right-click a file on the Shelf, then scan the QR. A phone on the same Wi-Fi downloads it in the browser with no app.",
    "ff.squeeze": "Compress to an upload limit",
    "ff.squeeze.d": "A photo or PDF is made smaller until it is under 200 KB, 500 KB, 1 MB, or 2 MB. If it cannot get that small, Tepi tells you the smallest size.",
    "fw.own": "Your own reminders and countdowns",
    "fw.own.d": "Medicine, check-in, rent, or a graduation date: you set the name, the time, and the days.",
    "fw.city": "Cities from all over the world",
    "fw.city.d": "Pick a country, then a city: 246 countries and territories, 10,777 cities, each with its time zone. Weather and prayer times follow.",
    "fw.sleep": "Sleep timer",
    "fw.sleep.d": "The music pauses or the laptop locks after 15, 30, 60, or 90 minutes. A card with a Cancel button appears one minute before.",
    "fl.clock": "Clock font",
    "fl.clock.d": "The clock on the island can use a bold font.",
    "fs.guide": "A guide to every feature",
    "fs.guide.d": "Settings › Help › Guide lists every feature, how to use it, and a demonstration on screen for the ones that can be shown. Every Settings page has an Explain this page button.",
    "fs.page": "Restore one page",
    "fs.page.d": "A single Settings page can go back to its defaults without touching the others.",
    "lk.mat": "Glass style",
    "lk.cair": "Liquid",
    "lk.buram": "Frosted",
    "alt.n.panduan": "The Island page in Settings, with an explanation card under the highlighted rows", "alt.n.pengaturan": "The Quick setup page in Tepi settings", "alt.n.kaca": "The Overview panel in Liquid glass over a wallpaper", "alt.n.dock": "The Dock with the Terminal icon grown in place and dots under the open apps", "alt.n.island": "A message card above the Dock", "alt.n.kota": "The city picker: Japan, then Tokyo, Yokohama, and Osaka", "alt.n.kirim": "The Send to phone card with a QR code and three files", "alt.n.kompres": "An application letter photo, 4.8 MB made 196 KB", "alt.n.ingat": "A 7 am reminder to take vitamins on the island", "alt.n.tidur": "A card saying the music will pause, with a Cancel button", "alt.n.kecil": "The bold clock on the island",
    "nx.cari": "Find Tepi features", "nx.cari.d": "Type in the search capsule or Tepi's Start menu, such as pick a color or sleep timer. Results marked Run work right away, and results marked Guide open the explanation. All 203 features are there.",
    "nx.pintas": "Shortcuts, explained", "nx.pintas.d": "Each row in Settings › Shortcuts says what it does, and nine of them have a Try button. The features work without setting a shortcut.",
    "nx.alttab": "Alt+Tab from an empty desktop", "nx.alttab.d": "Window previews also appear when every window is minimized.",
    "nx.teks": "Easier to read", "nx.teks.d": "Gray text is clearer. Text size, weight, and contrast, plus the opacity of the island and the Dock, are in Settings › Theme and color.",
    "nx.kalender": "Calendar with notes and holidays", "nx.kalender.d": "Click a date in the Dock calendar to write a note. Indonesian national holidays and joint leave for 2026 and 2027 are marked, and you can turn them off in Settings › Dock.",
    "nx.desktop": "Virtual desktops and full screen", "nx.desktop.d": "Click a desktop dot in the Dock to switch right away. Full screen is recognized in borderless games and on other monitors, and reminders wait until it ends.",
    "nx.baiki": "Fixes", "nx.baiki.d": "Tepi no longer opens the clipboard right after another app copies, which made DataLoad and Oracle fail to paste. The Wi-Fi list, tray icon menus, the Show desktop button, Start with Windows, and ZIP theme packs are more reliable. Copilot users get lower memory use.",
    "nx.sejak": "Since 2.6.7", "nx.sejak.d": "The Dock and windows follow the active desktop, USB drives eject from the Dock, tray icons and the player can be hidden, there are Win+S, A, N, X, and T shortcuts, and AIMP or VLC work in the island (AIMP 5 and VLC need a plugin).",
    "na.salin": "Copy VA and tracking numbers", "na.salin.d": "A message card with a virtual account or tracking number has a copy button. The phone recognizes the number itself, so check it before you pay.",
    "na.bank": "Bank mode", "na.bank.d": "When accessibility is turned off, Tepi sends a silent notification. A held island can come back without accessibility through the Show button on Tepi Home.",
    "na.otp": "OTP codes are not stored", "na.otp.d": "A message with a code goes into the history without its title or text.",
    "na.riwayat": "Cleaner history", "na.riwayat.d": "Progress, media, and group summaries are no longer logged. An old entry whose message cannot be reopened opens its app.",
    "na.suara": "Voice commands", "na.suara.d": "More words are recognized, including pause, play, resume, next, and previous.",
    "na.status": "Status bar", "na.status.d": "Without accessibility, the island no longer covers the status bar. The Show without accessibility toggle sets whether it stays visible or hides.",
    "na.sejak": "Since 2.6.2", "na.sejak.d": "Notch mode, notification history on Home, separate pill size and panel color, music by voice, and Check Tepi explaining what is blocking accessibility.",
    "nw.panduan": "A guide to every feature", "nw.panduan.d": "Settings › Help › Guide lists every Tepi feature: what it does, how to use it, and a demonstration on screen for the ones that can be shown. Every Settings page also has an Explain this page button.",
    "nw.pengaturan": "Settings, rearranged", "nw.pengaturan.d": "Every main page is in the sidebar. Quick setup holds the options people change most, rarely used ones are folded under Advanced, and a single page can go back to its defaults.",
    "nw.kaca": "New glass", "nw.kaca.d": "Liquid glass is now drawn by Windows itself, without capturing the screen, so what is behind the panel keeps moving. While a video or page moves underneath, the island pill, Dock, and top bar turn plain to keep the laptop light. No more black strips in screen recordings.",
    "nw.dock": "A Dock that stays put", "nw.dock.d": "The icon you point at grows in place without pushing the others, and open apps get one dot per window, up to three. The old way is still there in Settings › Dock › Appearance.",
    "nw.island": "The island can be turned off", "nw.island.d": "Use the Dock alone. Notifications and reminders appear as cards above it. The island only comes out when it is needed, for example for an agent approval or dictation. The switch is in Settings › Island.",
    "nw.kota": "Cities from all over the world", "nw.kota.d": "Pick a country, then a city: 246 countries and territories, 10,777 cities, each with its time zone. Weather and prayer times follow.",
    "nw.kirim": "Send to phone by QR", "nw.kirim.d": "Turn it on in Settings › Files and screen, right-click a file on the Shelf, then scan the QR. The phone downloads it in the browser with no app. The phone must be on the same Wi-Fi, and the way in is open only while the QR shows, except for downloads already running.",
    "nw.kompres": "Compress to an upload limit", "nw.kompres.d": "A photo or PDF is made smaller until it is under 200 KB, 500 KB, 1 MB, or 2 MB. If it cannot get that small, Tepi tells you the smallest size.",
    "nw.ingat": "Your own reminders and countdowns", "nw.ingat.d": "Medicine, check-in, rent, or a graduation date: you set the name, the time, and the days.",
    "nw.tidur": "Sleep timer", "nw.tidur.d": "The music pauses or the laptop locks after 15, 30, 60, or 90 minutes. A card with a Cancel button appears one minute before.",
    "nw.desktop": "Dock and virtual desktops", "nw.desktop.d": "An app opened on a new desktop stays there and no longer throws you back to the first one. Tray icons that never reach the Dock show up as stand-ins.",
    "nw.kecil": "Small additions", "nw.kecil.d": "A bold clock font, how long the PC has been on, a Calendar widget for the Dock, and a feature tour that always matches what the island shows.",
    "news.all": "Full release notes on GitHub",
    "f.label": "Feature groups",
    "fg.dock": "Dock and top bar", "fg.agent": "Coding agents", "fg.talk": "Voice and AI", "fg.files": "Files and clipboard", "fg.time": "Time and tasks", "fg.msg": "Messages and calls", "fg.look": "Appearance", "fg.sys": "System",
    "fi.live": "Live activities", "fi.live.d": "Lyrics that sweep word by word, new messages, finished agents, prayer times, volume, charging, Caps Lock, USB drives, and OTP codes from your phone. The island grows for a moment, then settles back.",
    "fi.panel.d": "Rest the cursor on the island and the panel opens. Scrolling on the tab row switches tabs: Overview, Music, Agents, Classes, Messages, Shelf, Controls, Reminders, Convert, and Voice, plus Phone while the phone link is on. You choose and order the Overview cards yourself.",
    "fi.place": "Placement", "fi.place.d": "Top center, the top left or right corner, or standing upright on the left or right side. At rest, the time, date, battery, or temperature can sit beside the eyes.",
    "fi.mini": "Mini and the eyes", "fi.mini.d": "The island shrinks to a small click-through sliver. Its two eyes blink, follow the cursor, react, and can move with the beat.",
    "fi.glow": "Edge light", "fi.glow.d": "Timer, download, agent plan, and charging progress glows along the island's edge.",
    "fd.dock.d": "Pinned and open apps with one dot per window up to three, live window previews, icons that grow in place when pointed at and can be dragged to reorder. Folders as a list or grid, icon groups, your own icons, and a Dock at the bottom, left, or right.",
    "fd.swap": "Replace the Windows taskbar", "fd.swap.d": "One switch moves Start, the tray, and the clock into the Dock, and the Windows key opens Tepi Start. Turn it off and the taskbar comes back as it was.",
    "fd.cards": "Glass cards", "fd.cards.d": "Tepi Start, Quick settings (Win+A), and notifications and calendar (Win+N); the shortcuts work while the Dock replaces the taskbar. Right-click a Dock icon for recent files, app tasks, and End task.",
    "fd.bar.d": "The island becomes a notch in the middle of the bar. Left: the front app's menus (File, Edit, View, Window, Help). Right: the tray, status, search, and clock. The lyric line and virtual desktop markers can show too.",
    "fd.tile.d": "The front window goes to a half, third, or quarter of the screen, the center, or fills it without maximizing, from the Window menu or a shortcut.",
    "fd.corner": "Hot corners", "fd.corner.d": "Push the pointer into a screen corner for Tepi Start, the search capsule, show desktop, or Mini.",
    "fd.cap": "Search capsule", "fd.cap.d": "Apps, files, and Settings pages. With Extra results, also math, conversions, offline commands, open windows, Settings rows, Win+R style paths, and the clipboard. No AI, and the internet only if you choose Search the web.",
    "fa.status": "Always in view", "fa.status.d": "Claude Code, Codex, Antigravity, Copilot CLI, Cursor, and Factory Droid; Claude Code, Codex, and Factory Droid also in WSL or over SSH. Each session's status, the plan step by step, and a summary when it is done.",
    "fa.ask": "Permissions from the island", "fa.ask.d": "Permission requests from Claude Code and Codex appear in full with a colored diff. Allow, Always, or Deny without switching to the terminal. Risky commands are marked red and Always is locked.",
    "fa.quota": "AI agent quota", "fa.quota.d": "How much of the Claude, Codex, Antigravity, and Copilot quota is used, with reset times, plus alerts at 80% and 95%.",
    "fa.script": "Scripts and MCP", "fa.script.d": "Tepi.exe --notify, --run, --activity, --item, and --mcp put toasts, progress, buttons, and text on the island or top bar from scripts and agents.",
    "fa.hist": "7-day history", "fa.hist.d": "For Claude Code, Codex, and Copilot CLI, off until you turn it on: sessions per day, time worked, files changed, and peak quota.",
    "ft.dict": "Dictation", "ft.dict.d": "Turn it on in Settings, then hold right Ctrl in any app, speak, and let go. The text lands at the cursor, with a glossary and snippets. Can run offline on this laptop.",
    "ft.ask.d": "Type or say \"remind me to drink in 30 minutes\" or \"timer 5:30\". Reminders, timers, notes, and math work without internet.",
    "ft.meet": "Call transcripts", "ft.meet.d": "Ctrl+Alt+T records a call without a bot. Your mic becomes You, the laptop's sound becomes the Other side, with a summary and to-dos if a text service is set up.",
    "ft.fix": "Fix and translate", "ft.fix.d": "Set the shortcut in Settings, select text in any app, and press it. The AI service you choose fixes or translates the text, and the result replaces it.",
    "ft.ai": "Your choice of AI", "ft.ai.d": "The AI service you pick with your own key, a local model on your laptop, or your own server.",
    "ff.clip": "Clipboard", "ff.clip.d": "Text, images, and files, searchable and pinnable. Numbers 1 to 9 paste straight away. Tokens and password-like text are not kept.",
    "ff.shelf": "Shelf", "ff.shelf.d": "Drag files onto the island, even onto the Mini sliver, then drag them out to another app.",
    "ff.conv": "Convert files", "ff.conv.d": "Images, video, audio, documents, PDF to Word, OCR, compressing and merging PDFs. All on this laptop.",
    "ff.shot": "Screenshots and screen recording", "ff.shot.d": "A preview on the island, then blur, crop, or copy its text. Record an area to a silent MP4 or GIF (needs ffmpeg), count down 3 or 5 seconds, and pin a screenshot above other windows.",
    "n4": "Receive files by QR", "ff.qr.d": "Turn it on in Settings › Files and screen. A phone on the same Wi-Fi scans the QR on the island and sends files through its browser, with no app.",
    "ff.tidy": "Tidy Downloads", "ff.tidy.d": "Loose files move into folders by type, and you can undo it for an hour.",
    "fw.timer": "Timer and stopwatch", "fw.timer.d": "25 or 50 minute focus, a free timer, and a stopwatch with laps. Progress glows along the island's edge.",
    "fw.tasks": "Tasks and schedule", "fw.tasks.d": "Kulia, Notion, Todoist, and iCal calendars in one place, with deadline alerts and an exam countdown.",
    "fw.rem.d": "Prayer times calculated offline, water, 20-20-20 eye breaks, and stretches.",
    "fw.weather": "Weather", "fw.weather.d": "The temperature on the Overview and a heads-up before rain starts.",
    "fw.note": "Quick notes", "fw.note.d": "Ctrl+Alt+N, one line, Enter. Lands on the Shelf, in Todoist, or in Notion.",
    "fm.msg": "Messages", "fm.msg.d": "WhatsApp, Telegram, Discord, Teams, Slack, and email. Click a message to open the sender's chat.",
    "fm.banner": "One message, one banner", "fm.banner.d": "A message from your phone and your laptop shows once.",
    "fm.meet": "Meeting mode", "fm.meet.d": "When a meeting app uses the mic, the island shows the call length and a mute button.",
    "fm.share": "Screen sharing", "fm.share.d": "When Tepi sees a call sharing your screen, the island, Dock, and top bar leave the capture and message text is hidden. For an important presentation, turn it on yourself in Settings › Notifications.",
    "fm.focus": "Recap after focus", "fm.focus.d": "Ordinary messages wait during a focus session, then get summed up when it ends.",
    "fl.liquid.d": "Clear glass with a thin rim light along its edge, drawn by Windows itself without capturing the screen, so what is behind the panel keeps moving. Used by the island, Dock, cards, top bar, and right-click menus.",
    "fl.clear.d": "The island and the Dock are set separately. Rim light follows the pointer, Liquid shapes, and Follow Windows transparency are under Advanced.",
    "fl.theme": "Theme and material", "fl.theme.d": "Liquid, the hazier Frosted, or Solid black. Dark, light, or automatic Windows dark mode by schedule or sun.",
    "fl.pack": "Theme packs", "fl.pack.d": "Your own emblem, mascot, colors, and sounds.", "style.pack": "Make your own theme pack",
    "fl.prof": "Profiles", "fl.prof.d": "Minimal, Classes, Coding, or Full, and Undo profile puts your previous settings back exactly.",
    "fs.ctl": "Controls", "fs.ctl.d": "Per-app volume, brightness, Wi-Fi, Bluetooth, Dark, and Awake in one tab.",
    "fs.act": "System activity", "fs.act.d": "Caps Lock, input language, campus or hotel Wi-Fi sign-in, earbuds battery, and a muted microphone.",
    "fs.keys": "Free shortcuts", "fs.keys.d": "Every shortcut can be changed or cleared. Ones that clash with another app are rejected on the spot.",
    "fs.kb": "Keyboard and screen readers", "fs.kb.d": "Ctrl+Alt+I to navigate. Toasts, tabs, buttons, and permission requests are read by Narrator or NVDA.",
    "fs.load": "CPU use and Health check", "fs.load.d": "Settings › Help shows CPU, memory, and PC uptime on the CPU and memory use page, and checks the hooks, top bar, Dock, and microphone permission.",
    "fs.lang": "More languages", "fs.lang.d": "Indonesian and English built in, other languages through translation files in the data folder.",
    "pf.idle": "peak memory while Tepi starts, compared with 2.6.5",
    "pf.cap": "Process CPU cycles, median of 3 rounds", "pf.cond": "Condition", "pf.before": "2.6.5", "pf.diff": "Change",
    "pf.r1": "Island at rest", "pf.r1a": "1,438 million/min", "pf.r1b": "1,440 million/min",
    "pf.r2": "Music, lyrics on the island", "pf.r2a": "3,196 million/min", "pf.r2b": "3,200 million/min",
    "pf.r3": "Music, Music panel open", "pf.r3a": "6,666 million/min", "pf.r3b": "6,526 million/min",
    "pf.r4": "Private memory, Music panel open", "pf.r5": "Peak memory while starting",
    "pf.real": "On a real screen with Liquid glass, Tepi and Windows together use 2.2% of one core at rest (2.6.5: 5.6%). Sweeping the pointer over the Dock nonstop: 29.2% (2.6.5: 33.6%). Opening and closing the island panel nonstop: 47.1% (2.6.5: 35.4%).",
    "pf.glass": "The glass is now drawn by Windows itself, with no screen capture. What is behind it is drawn along while the panel moves, and it is not redrawn when everything is still. While a video or page moves underneath, the pill, Dock, and top bar turn plain.",
    "pf.exe": "one 2.6.8 exe, no installer, 48 KB more than 2.6.7.",
    "pf.note": "Measured on 23 December 2026 on an Intel Core i3-1115G4 laptop, before the last motion and glass fixes. Table: 2.6.5 and 2.6.6 side by side off screen, 15 seconds to settle, then 60 seconds measured, median of 3 rounds. Real screen: median of 5 rounds, minus the load of the same screen without Tepi.",
    "pf.more": "Measurement details on GitHub",
    "priv.title": "Privacy and security", "priv.lead": "Most of your data stays on your laptop.",
    "priv.net": "Only the services it needs", "priv.net.d": "LRCLIB and NetEase for lyrics and GitHub for version checks, all of which can be turned off. AI services, weather, Kulia, Notion, Todoist, Spotify, and calendars are contacted only if you choose or connect them. City, web, and song searches, feedback, and downloads happen only when you ask for them.",
    "priv.clip": "A clipboard that filters secrets", "priv.clip.d": "Content that password managers mark as secret, tokens, and password-like text is not kept; a password that is an ordinary word can still be recorded. History lives in memory; Save history stores it encrypted for this Windows account.",
    "priv.qr": "QR with a temporary door", "priv.qr.d": "Receive files and Send to phone by QR open a port only while the QR is shown, 5 minutes at most (a transfer already running may finish), with a random 128-bit code and for the local network only. Files travel over plain HTTP on that network, without encryption. Received files are never opened automatically.",
    "priv.voice": "Your voice can stay on the laptop", "priv.voice.d": "With the offline engine, dictation and meeting recordings never leave the laptop. Recordings are discarded once the text is ready.",
    "priv.vault": "Encrypted keys and tokens", "priv.vault.d": "AI service keys, integration tokens, and secret links are stored with DPAPI and never written to logs.",
    "priv.hook": "Local hook server", "priv.hook.d": "Listens only on 127.0.0.1, with a random 48-character token and a random port on new installs.",
    "priv.ask": "Never approves on its own", "priv.ask.d": "If Tepi does not answer, the agent falls back to its own permission prompt. The Always button covers only identical requests in the same session, and risky commands can never be allowed for good.",
    "priv.restore": "Windows settings put back", "priv.restore.d": "The taskbar replacement and the top bar note your original Windows settings, then restore them when turned off or when Tepi quits. Banners turned off with Make Tepi first are turned back on with the Bring back Windows banners button in Settings › Notifications.",
    "priv.update": "Verified updates", "priv.update.d": "A new exe is downloaded only when you click Update, then its SHA-256 is checked against the digest from GitHub.",
    "priv.open": "Open", "priv.open.d": "Full source code on GitHub under the MIT license.",
    "droid.title": "The island is on your phone too.", "droid.body": "For phones, tablets, and foldables on Android 8 or later. The island sits around the front camera, grows when something happens, and pairs with Tepi on your laptop by QR code.",
    "droid.cta": "Download APK", "droid.film": "Short film, 60 seconds", "droid.film.alt": "A one-minute film of Tepi Android 2.6.3",
    "droid.s1": "Lyrics under the camera", "droid.s2": "Music player", "droid.s3": "Files from the laptop", "droid.s4": "Quick controls", "droid.s5": "Lyrics on the lock screen", "droid.s6": "Reply to a message",
    "droid.f1": "OTP codes and files straight to the laptop", "droid.f2": "Steps aside when a banking app opens", "droid.f3": "No server, just the same Wi-Fi",
    "droid.alt": "Six views of Tepi Android: lyrics under the camera, the music player, the Shelf, Controls, lyrics on the lock screen, and an incoming message", "droid.new": "What's new in Tepi Android",
    "news.a1": "Always in view", "news.a1.d": "The island shows on phones, tablets, and foldables, upright or sideways. It hides only while one of its hide switches is on, and Check Tepi names the reason.",
    "news.a2": "Lyrics on the lock screen", "news.a2.d": "The line being sung shows large in the free space and stays clear of notification cards. It is off by default; the switch is in Music and lyrics.",
    "news.a3": "A Shelf for laptop files", "news.a3.d": "Files to and from the laptop land in the Shelf on the island with their progress, and with cancel and retry buttons.",
    "news.a4": "Pick the glass while you watch it", "news.a4.d": "Black, liquid glass, or frosted glass, in a dark or light theme. The real island previews each choice above Settings.",
    "news.a5": "Settings in groups", "news.a5.d": "You can search Settings, every row states its current value, and a six-page tour teaches the gestures on the real island.",
    "news.a6": "A Controls tab", "news.a6.d": "Volume, flashlight, ringer, stay awake, screenshot, QR scanner, camera, internet, and screen lock.",
    "news.a7": "Lyrics that hold still", "news.a7.d": "The line changes without shaking the island.",
    "news.a8": "Panels follow your finger", "news.a8.d": "You open, close, and switch tabs with your finger, and you can back out halfway.",
    "news.a9": "A more private lock screen", "news.a9.d": "Tepi shows agent commands, file names from your laptop, and reminder text only after you unlock the phone.",
    "news.a10": "Keeps running in the background", "news.a10.d": "Tepi reconnects on its own after the system stops it, tells you when Autostart is off, and timers still ring.",
    "news.a11": "Lite and Full", "news.a11.d": "Lite is about 700 KB and runs on any processor. Full adds on-device translation and needs arm64.",
    "alt.a.perangkat": "Tepi on a tablet, a foldable, and a phone held sideways", "alt.a.kunci": "Large lyrics between the clock and a message card on the lock screen", "alt.a.rak": "The Shelf on the island receiving a photo from the laptop",
    "alt.a.kaca": "The Home panel in four looks: black, liquid glass, frosted glass, and the light theme", "alt.a.setelan": "The front page of Tepi Settings on a phone",
    "news.all.android": "Android release notes",
    "shot.film": "Short film", "shot.film.alt": "A one-minute film of Tepi on Windows and Android",
    "shots.lead": "How Tepi looks, with sample content.",
    "set.nojs": "The settings on this page need JavaScript.", "set.dark": "Dark", "set.light": "Light",
    "bn.title": "Glass opacity", "bn.bening": "Clear", "bn.seimbang": "Balanced", "bn.pekat": "Dense",
    "bn.d.bening": "Clear adds a thin plate under text so it stays readable", "bn.d.seimbang": "A clear body with a light blur, the default", "bn.d.pekat": "Blurred and more colorful, like Frost",
    "dl.win": "Download", "dl.title": "One exe. Free.",
    "dl.again": "Already have Tepi? Right-click the Tepi icon, then Update to Tepi 2.6.8. After that, Settings › General › Check for updates is enough.",
    "dl.req": "Requirements", "dl.req.d": "Windows 10 version 2004 or later, or Windows 11, 64-bit. .NET Framework 4.8 ships with Windows.",
    "dl.ss.d": "The exe is not signed yet, so Windows SmartScreen may show a warning. Choose More info, then Run anyway.",
    "dl.apk": "Tepi Android", "dl.apk.d": "Lite APK for Android 8 or later, any processor. The Full variant adds on-device translation and needs arm64. On Android 13 or later, open App info › ⋮ › Allow restricted settings before granting notification access.",
    "dl.copy": "Copy", "dl.copied": "Copied", "dl.releases": "All releases",
    "coffee.lead": "If Tepi helps you, buy it a coffee through QRIS.", "coffee.btn": "Buy Tepi a coffee", "coffee.alt": "QRIS code for Revaldo",
    "coffee.note": "Works with any bank or e-wallet app that supports QRIS.", "coffee.dl": "Download QRIS", "coffee.close": "Close",
    "st.ph": "Search apps, files, and settings", "st.pinned": "Pinned", "st.links": "Links", "st.none": "Nothing matches",
    "q.dark": "Dark", "q.quiet": "Quiet", "q.bright": "Wallpaper brightness",
    "cal.title": "Notifications and calendar", "cal.notes": "Notifications", "cal.clear": "Clear all",
    "cal.prev": "Previous month", "cal.next": "Next month", "cal.del": "Clear",
    "rak.label": "Shelf contents", "rak.files": "Files", "rak.drop": "Drop files here", "rak.add": "Add", "rak.out": "Remove from shelf",
    "clip.ph": "Search the clipboard", "clip.list": "Clipboard history, press 1 to 9 to copy",
    "clip.none": "Nothing matches.", "clip.pin": "Pin", "clip.copy": "Copy",
    "fo.view": "Folder view", "fo.grid": "Grid", "fo.list": "List", "fo.open": "Open folder",
    "mn.prefs": "Tepi settings", "mn.about": "About Tepi", "mn.hide": "Hide", "mn.quit": "Quit", "mn.open": "Open…", "mn.close": "Close window", "mn.closeall": "Close all windows",
    "mn.copylink": "Copy this window's link", "mn.copytext": "Copy this window's text", "mn.clip": "Clipboard history",
    "mn.tile": "Tile window", "mn.min": "Minimize", "mn.tileall": "Arrange all windows", "mn.docs": "Features and how to use them", "mn.issue": "Report a problem",
    "mn.ctx": "Desktop menu", "mn.theme": "Switch theme",
    "sn.l2": "Left half", "sn.r2": "Right half", "sn.l3": "Left third", "sn.c3": "Middle third", "sn.r3": "Right third",
    "sn.tl": "Top left quarter", "sn.tr": "Top right quarter", "sn.bl": "Bottom left quarter", "sn.br": "Bottom right quarter", "sn.center": "Center", "sn.full": "Fill, without maximizing",
    "w.tile": "Tile window", "w.min": "Minimize", "w.close": "Close",
    "say.open": "opened", "say.closed": "closed", "say.copied": "Copied",
    "a.msg": "New message", "a.done": "situs-tepi is done", "a.done.d": "5 of 5 steps, index.html changed", "a.denied": "Permission denied",
    "a.timer": "Focus", "a.timer.end": "Focus is over", "a.timer.end.d": "Time for a 5 minute break",
    "a.rem": "Have some water", "a.rem.d": "Glass 4 of 8", "a.copied": "Copied", "a.ask": "situs-tepi asks for permission",
    "cap.app": "Apps", "cap.set": "Settings", "cap.file": "Files", "cap.clip": "Clipboard", "cap.cmd": "Command", "cap.enter2": "Enter copies the result", "cap.shots": "Screenshots", "cap.filter": "Filter", "cap.f0": "All", "cap.f1": "Apps", "cap.f2": "Files", "cap.f3": "Settings", "cap.tab": "Tab to switch filter",
    "cap.enter": "Enter copies", "cap.open.w": "Open window", "cap.none": "No results for \"{0}\"", "cap.copied": "Copied to the clipboard",
    "cmd.dark": "Switch to dark theme", "cmd.light": "Switch to light theme", "cmd.bening": "Glass opacity: Clear", "cmd.seimbang": "Glass opacity: Balanced", "cmd.pekat": "Glass opacity: Dense",
    "cmd.en": "Switch to Indonesian", "cmd.tile": "Arrange all windows", "cmd.clip": "Open clipboard history",
    "i.copied": "Copied", "i.paste": "Paste with Ctrl+V", "i.focus.n": "Focus {0} min", "i.timer.n": "Timer {0}", "u.sec": "{0} sec", "u.min": "{0} min", "i.done.at": "done {0}",
    "i.focus.end": "Focus done", "i.break": "break {0} min", "i.timer.end": "Timer done", "t.stop": "Stop",
    "ag.cap.wait": "Waiting for permission", "ag.cap.n": "{0} agent working", "ag.step.done": "3 files changed", "ag.word.work": "working", "ag.word.done": "done",
    "ask.t": "{0} asks permission", "ask.note": "Rebuild the site", "done.t": "Done · ", "done.b": "{0} files changed", "u.mins": "{0} min", "st.app": "Runs in the Tepi app",
    "msg.n": "{0} messages", "msg.more": "+{0} more", "msg.from": "Rani", "msg.from2": "Bimo", "msg.text2": "Meeting tomorrow at 9, in the lab.", "u.now": "just now", "u.ago.m": "{0} min ago", "ag.secs": "{0} s", "u.ago.h": "{0} h ago",
    "clip.link": "Link", "clip.chars": "{0} characters", "clip.file": "File", "clip.text": "Text", "rak.n": "{0} files on the shelf",
    "pt.msg": "Messages", "ip.hide": "Hide the island", "ov.class": "Next class", "ov.class.run": "Class in progress", "ov.until": "until {0}", "ov.exam": "UTS · in {0} days", "ov.class.d": "Computer Networks · GIK L1",
    "ag.meta2": "42 min ago", "ag.ready": "ready", "pr.next": "Asr 15:12", "pr.1": "Fajr", "pr.2": "Dhuhr", "pr.3": "Asr", "pr.4": "Maghrib", "pr.5": "Isha", "pr.sw": "Prayer times",
    "r.plus": "Add one glass", "dk.find": "Search",
    "df.k": "Tepi for Android", "df.h": "A dynamic island for Android phones.", "df.lead": "The island sits around the front camera and grows when something happens: a song, a message, a call, a timer, your next class, and prayer times. It disappears on its own during fullscreen video.",
    "df.ios": "There is nothing to install on iPhone yet. Tepi is for Android 8 or later and Windows 10 and 11; open this page on your Android phone or laptop.", "df.meta": "Lite APK under 1 MB · Android 8 or later, any processor",
    "df.d1": "The song that is playing, with synced lyrics", "df.d2": "Incoming messages with quick reply, calls, downloads, and navigation", "df.d3": "Timers, your next class, and the five prayer times", "df.more": "Everything about Tepi for Android", "df.win": "Tepi for Windows",
    "dk.t": "Buy Tepi a coffee", "dk.h": "Want to support the creator of Tepi?", "dk.d": "Tepi is free. Support goes through QRIS, from any bank or e-wallet.", "dk.later": "Not now", "dk.sure": "Sure",
    "kopi.s": "Buy a coffee", "kopi.t": "Thanks for downloading", "kopi.d": "Tepi is free. If it helps, buy it a coffee through QRIS.", "coffee.copy": "Copy image",
    "lk.t": "Try the looks", "lk.dock": "Island shape", "lk.notch": "Notch", "lk.float": "Floating", "lk.theme": "Theme", "lk.dark": "Dark", "lk.light": "Light",
    "lk.clar": "Glass opacity", "lk.pekat": "Dense", "lk.seimbang": "Balanced", "lk.bening": "Clear",
    "lk.at.isle": "Settings › Island", "lk.at.look": "Settings › Theme and color",
    "fs.t": "Open in full screen?", "fs.d": "The top bar, island, and Dock show without the browser frame. Press Esc to leave again.", "fs.go": "Full screen", "fs.later": "Not now", "fs.enter": "Full screen", "fs.exit": "Exit full screen", "fs.later.s": "Full screen is in the View menu.",
    "doc.title": "Tepi: a free dynamic island for Windows and Android",
    "doc.desc": "Tepi puts a dynamic island at the top edge of your Windows screen and around the front camera of your Android phone: music and lyrics, messages, timers, and files sent between phone and laptop. On Windows there is also a top bar and a Dock that can replace the taskbar. Free and open source."
  };
  // Indonesian strings that live only in code
  var ID = {
    "fs.exit": "Keluar dari fullscreen", "fs.later.s": "Fullscreen ada di menu Tampilan.",
    "m.play": "Putar", "m.pause": "Jeda", "t.start": "Mulai", "st.wait": "Memuat pengaturan…", "ag.plan": "Rencana", "pr.title": "Waktu sholat", "pr.pick": "Pilih kota", "st.ph": "Cari aplikasi, file, dan pengaturan", "st.all": "Semua aplikasi", "st.recent": "Terbaru", "st.me": "Kamu", "st.power": "Daya", "st.sleep": "Tidur", "st.restart": "Mulai ulang", "ago.now": "baru saja", "ago.m": "{0} mnt lalu", "ago.h": "{0} jam lalu", "ago.d": "{0} hari lalu", "cap.best": "Terbaik", "cap.wins": "Jendela terbuka", "cap.rows": "Pengaturan Tepi", "cap.web": "Web", "cap.webd": "Cari di web", "cap.run": "Enter menjalankan", "cap.shotdir": "Gambar › Screenshot", "cap.feat": "Fitur Tepi", "cap.guide": "Panduan", "t.pause": "Jeda", "t.reset": "Ulang",
    "ag.sum.done": "situs-tepi · 5 dari 5 langkah", "ag.wait": "menunggu izin", "ag.fin": "selesai",
    "ag.ok": "Diizinkan. Agent lanjut bekerja.", "ag.okall": "Diizinkan, juga untuk permintaan yang persis sama di sesi ini.", "ag.no": "Ditolak. Agent berhenti di sini.", "ag.again": "Minta lagi",
    "r.set": "Terpasang 10 detik",
    "bn.d.bening": "Bening memberi pelat tipis di bawah teks agar tetap terbaca", "bn.d.seimbang": "Berbadan bening dengan blur ringan, default", "bn.d.pekat": "Buram dan lebih berwarna, seperti Frost",
    "dl.copied": "Tersalin", "st.none": "Tidak ada yang cocok",
    "kopi.t": "Terima kasih sudah men-download", "kopi.d": "Tepi gratis. Kalau berguna, traktir kopi lewat QRIS.",
    "cal.del": "Hapus", "rak.out": "Keluarkan dari rak",
    "clip.none": "Tidak ada yang cocok.", "clip.pin": "Pin", "clip.copy": "Salin",
    "w.tile": "Tata jendela", "w.min": "Minimalkan", "w.close": "Tutup",
    "say.open": "terbuka", "say.closed": "ditutup", "say.copied": "Tersalin",
    "a.msg": "Pesan baru", "a.done": "situs-tepi selesai", "a.done.d": "5 dari 5 langkah, index.html diubah", "a.denied": "Izin ditolak",
    "a.timer": "Fokus", "a.timer.end": "Fokus selesai", "a.timer.end.d": "Waktunya istirahat 5 menit",
    "a.rem": "Minum dulu", "a.rem.d": "Gelas ke-4 dari 8", "a.copied": "Tersalin", "a.ask": "situs-tepi minta izin",
    "ov.class": "Kelas berikutnya", "ov.class.run": "Kelas berjalan", "ov.until": "sampai {0}", "ov.exam": "UTS · {0} hari lagi", "cap.app": "Aplikasi", "cap.set": "Pengaturan", "cap.file": "File", "cap.clip": "Clipboard", "cap.cmd": "Perintah", "cap.enter2": "Enter menyalin hasil", "cap.shots": "Screenshot",
    "cap.enter": "Enter menyalin", "cap.open.w": "Buka jendela", "cap.none": "Tidak ada hasil untuk \"{0}\"", "cap.copied": "Tersalin ke clipboard",
    "cmd.dark": "Ganti ke tema gelap", "cmd.light": "Ganti ke tema terang", "cmd.bening": "Kepekatan kaca: Bening", "cmd.seimbang": "Kepekatan kaca: Seimbang", "cmd.pekat": "Kepekatan kaca: Pekat",
    "cmd.en": "Ganti ke bahasa Inggris", "cmd.tile": "Tata semua jendela", "cmd.clip": "Buka riwayat clipboard",
    "i.copied": "Disalin", "i.paste": "Tempel dengan Ctrl+V", "i.focus.n": "Fokus {0} menit", "i.timer.n": "Timer {0}", "u.sec": "{0} detik", "u.min": "{0} menit", "i.done.at": "selesai {0}",
    "i.focus.end": "Fokus selesai", "i.break": "istirahat {0} menit", "i.timer.end": "Timer selesai", "t.stop": "Hentikan",
    "ag.cap.wait": "Menunggu izin", "ag.cap.n": "{0} agen bekerja", "ag.step.done": "3 file berubah", "ag.word.work": "bekerja", "ag.word.done": "selesai",
    "ask.t": "{0} minta izin", "done.t": "Selesai · ", "done.b": "{0} file berubah", "u.mins": "{0} mnt", "st.app": "Jalan di aplikasi Tepi",
    "msg.n": "{0} pesan", "msg.more": "+{0} lainnya", "u.now": "baru saja", "u.ago.m": "{0} mnt lalu", "ag.secs": "{0} dtk", "u.ago.h": "{0} jam lalu",
    "clip.link": "Link", "q.on": "Nyala", "q.off": "Mati", "q.turnon": "Menyalakan…", "q.turnoff": "Mematikan…", "q.unmute": "Bunyikan", "fk.stop": "Hentikan fokus", "clip.chars": "{0} karakter", "clip.file": "File", "clip.text": "Teks", "rak.n": "{0} file di rak"
  };
  var lang = "id";
  var hooks = [];
  function t(k) { var d = lang === "en" ? EN : ID; return d[k] !== undefined ? d[k] : (ID[k] !== undefined ? ID[k] : k); }
  function capture() {
    $$("[data-i18n]").forEach(function (el) { if (ID[el.dataset.i18n] === undefined) ID[el.dataset.i18n] = el.textContent; });
    $$("[data-i18n-alt]").forEach(function (el) { ID[el.dataset.i18nAlt] = el.alt; });
    $$("[data-i18n-label]").forEach(function (el) { if (ID[el.dataset.i18nLabel] === undefined) ID[el.dataset.i18nLabel] = el.getAttribute("aria-label"); });
    $$("[data-i18n-ph]").forEach(function (el) { ID[el.dataset.i18nPh] = el.placeholder; });
    ID["doc.title"] = document.title;
    ID["doc.desc"] = $('meta[name="description"]').content;
  }
  function applyLang(next, keep) {
    lang = next === "en" ? "en" : "id";
    html.lang = lang;
    $$("[data-i18n]").forEach(function (el) { el.textContent = t(el.dataset.i18n); });
    $$("[data-i18n-alt]").forEach(function (el) { el.alt = t(el.dataset.i18nAlt); });
    $$("[data-i18n-label]").forEach(function (el) { el.setAttribute("aria-label", t(el.dataset.i18nLabel)); });
    $$("[data-i18n-ph]").forEach(function (el) { el.placeholder = t(el.dataset.i18nPh); });
    document.title = t("doc.title");
    $('meta[name="description"]').content = t("doc.desc");
    var canon = $('link[rel="canonical"]');
    if (canon) canon.href = "https://odlaver.github.io/tepi/" + (lang === "en" ? "?lang=en" : "");
    var b = $("#lang");
    b.textContent = lang === "en" ? "ID" : "EN";
    b.setAttribute("aria-label", lang === "en" ? "ID, ganti ke bahasa Indonesia" : "EN, switch to English");
    hooks.forEach(function (h) { h(); });
    if (!keep) { S.lang = lang; save(); }
  }

  // ---------- Saved look ----------
  var DEF = { theme: "dark", bening: "seimbang", still: false, demo: true, clock: true, size: 48, mag: true, vd: true, quiet: false, dim: 0 };
  var S = {};
  try { S = JSON.parse(localStorage.getItem("tepi.desk") || "{}") || {}; } catch (e) { S = {}; }
  Object.keys(DEF).forEach(function (k) { if (S[k] === undefined) S[k] = DEF[k]; });
  function save() { try { localStorage.setItem("tepi.desk", JSON.stringify(S)); } catch (e) { } }

  // ---------- Small helpers ----------
  var say = $("#say");
  function speak(text) { say.textContent = ""; setTimeout(function () { say.textContent = text; }, 30); }
  function copyText(text, quiet) {
    var done = function () { clipAdd(text); if (!quiet) toastCopied(); };
    if (navigator.clipboard && window.isSecureContext) {
      return navigator.clipboard.writeText(text).then(done, function () { legacyCopy(text); done(); });
    }
    legacyCopy(text); done();
    return Promise.resolve();
  }
  function legacyCopy(text) {
    var ta = document.createElement("textarea");
    ta.value = text; ta.setAttribute("readonly", ""); ta.style.position = "fixed"; ta.style.opacity = "0";
    document.body.appendChild(ta); ta.select();
    skipCopy = true;
    try { document.execCommand("copy"); } catch (e) { }
    skipCopy = false;
    document.body.removeChild(ta);
  }
  // One number formatter per language and precision
  var NF = {};
  function fmt(n, max) {
    var k = lang + (max === undefined ? 4 : max);
    if (!NF[k]) NF[k] = new Intl.NumberFormat(lang === "en" ? "en-US" : "id-ID", { maximumFractionDigits: max === undefined ? 4 : max });
    return NF[k].format(n);
  }
  function pad(n) { return n < 10 ? "0" + n : "" + n; }
  function esc(s) { return String(s).replace(/[&<>"]/g, function (c) { return { "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;" }[c]; }); }

  // ---------- Windows ----------
  var desk = $("#desk");
  var WINS = {};
  var order = [];
  var zTop = 20;
  var curDesk = 0;
  var dockEl = $("#dock");
  var BAR = 34;
  var RESERVE = 88;
  function areaW() { return window.innerWidth - LRES - RRES; }
  function areaH() { return window.innerHeight - BAR - RESERVE; }
  $$(".win").forEach(function (el) {
    var id = el.id;
    var w = {
      id: id, el: el, open: false, min: false, desk: 0, rect: null, zone: null, restore: null, opener: null,
      title: el.querySelector(".win-t"), w: +el.dataset.w || 640, h: +el.dataset.h || 600, fx: +el.dataset.x || 0.5, fy: +el.dataset.y || 0.5
    };
    WINS[id] = w;
    el.hidden = true;
    el.setAttribute("role", "dialog");
    el.setAttribute("aria-modal", "false");
    w.title.tabIndex = -1;
    var bar = el.querySelector(".win-bar");
    var ctl = document.createElement("div");
    ctl.className = "win-ctl";
    ctl.innerHTML = '<button type="button" class="wbtn tl" aria-haspopup="menu" aria-expanded="false"><svg class="ic"><use href="#i-tile"/></svg></button>' +
      '<button type="button" class="wbtn mn"><svg class="ic"><use href="#i-min"/></svg></button>' +
      '<button type="button" class="wbtn x"><svg class="ic"><use href="#i-x"/></svg></button>';
    bar.appendChild(ctl);
    w.btnTile = ctl.children[0]; w.btnMin = ctl.children[1]; w.btnX = ctl.children[2];
    on(w.btnX, "click", function () { closeWin(id); });
    on(w.btnMin, "click", function () { minimize(id); });
    on(w.btnTile, "click", function () { openMenu("m-snap", w.btnTile, { win: id }); });
    on(el, "pointerdown", function () { if (w.open) focusWin(id, true); }, true);
    on(el, "focusin", function () { if (w.open && order[order.length - 1] !== id) focusWin(id, true); });
    dragInit(w, bar);
  });
  html.classList.add("wins");
  function winLabels() {
    Object.keys(WINS).forEach(function (id) {
      var w = WINS[id];
      w.btnTile.setAttribute("aria-label", t("w.tile")); w.btnTile.title = t("w.tile");
      w.btnMin.setAttribute("aria-label", t("w.min")); w.btnMin.title = t("w.min");
      w.btnX.setAttribute("aria-label", t("w.close")); w.btnX.title = t("w.close");
    });
  }
  hooks.push(winLabels);

  function titleOf(id) { return WINS[id] ? WINS[id].title.textContent.trim() : ""; }
  function clampRect(r) {
    var W = areaW(), H = areaH();
    r.w = Math.min(r.w, W - 16); r.h = Math.min(r.h, H - 8);
    r.x = Math.max(Math.min(r.x, LRES + W - 120), LRES + 120 - r.w);
    r.y = Math.max(0, Math.min(r.y, H - 44));
    return r;
  }
  function defaultRect(w) {
    var W = areaW(), H = areaH();
    var ww = Math.min(w.w, W - 140), hh = Math.min(w.h, H - 24);
    var x = Math.round(W * w.fx - ww / 2), y = Math.round(10 + (H - 20 - hh) * (w.fy - 0.5) * 2 / 2 + (H - 20 - hh) / 2);
    x = Math.max(110, Math.min(x, W - ww - 12));
    return { x: x, y: Math.max(8, y), w: ww, h: hh };
  }
  function place(w) {
    var s = w.el.style, r = w.rect;
    s.left = r.x + "px"; s.top = r.y + "px"; s.width = r.w + "px"; s.height = r.h + "px";
  }
  function dockItem(id) { return $('.dk[data-open="' + id + '"]'); }
  function runDots() {
    $$(".dk[data-open]").forEach(function (d) {
      var w = WINS[d.dataset.open];
      d.classList.toggle("running", !!(w && w.open));
    });
    dockHideLater();
  }
  function frontId() {
    for (var i = order.length - 1; i >= 0; i--) { var w = WINS[order[i]]; if (w.open && !w.min && w.desk === curDesk) return w.id; }
    return null;
  }
  function syncFront() {
    var f = frontId();
    Object.keys(WINS).forEach(function (id) { WINS[id].el.classList.toggle("front", id === f); var d = dockItem(id); if (d) d.classList.toggle("front", id === f); });
    $("#tb-app").textContent = f ? titleOf(f) : "Tepi";
    if (typeof barFit === "function") barFit();
  }
  hooks.push(syncFront);

  function openWin(id, opener, opts) {
    if (id === "pengaturan") settingsLoad().then(function () { if (stApi) stApi.boot(); });
    var w = WINS[id];
    if (!w) return;
    opts = opts || {};
    closeOverlays();
    if (phone.matches) {
      if (id === "tentang") { Object.keys(WINS).forEach(function (k) { if (k !== "tentang" && WINS[k].open) closeWin(k, true); }); window.scrollTo({ top: 0, behavior: still() ? "auto" : "smooth" }); return; }
      Object.keys(WINS).forEach(function (k) { if (k !== id && k !== "tentang" && WINS[k].open) closeWin(k, true); });
    }
    if (w.open && w.desk !== curDesk) switchDesk(w.desk);
    if (w.open && w.min) { restoreWin(id); return; }
    if (w.open) { focusWin(id, opts.noFocus); return; }
    w.open = true; w.min = false; w.desk = curDesk;
    w.opener = opener || document.activeElement;
    clearTimeout(w.closeT);
    if (!phone.matches) {
      if (!w.rect) w.rect = defaultRect(w);
      clampRect(w.rect);
      place(w);
    }
    w.el.classList.remove("closing", "mini", "away", "on");
    w.el.hidden = false;
    w.el.inert = false;
    focusWin(id, true);
    void w.el.offsetWidth;
    w.el.classList.add("on");
    if (phone.matches) { html.style.overflow = "hidden"; if (!opts.noHistory) history.pushState({ win: id }, "", "#" + id); }
    else if (!opts.noHistory) history.replaceState(null, "", "#" + id);
    if (!opts.noFocus) setTimeout(function () { if (w.open) w.title.focus({ preventScroll: true }); }, ms(60));
    runDots();
    if (id === "gambar") shotsReady();
  }
  function focusWin(id, keepFocus) {
    var w = WINS[id];
    if (!w || !w.open) return;
    var i = order.indexOf(id);
    if (i >= 0) order.splice(i, 1);
    order.push(id);
    w.el.style.zIndex = ++zTop;
    syncFront();
    if (!keepFocus) w.title.focus({ preventScroll: true });
  }
  function closeWin(id, silent) {
    var w = WINS[id];
    if (!w || !w.open) return;
    if (phone.matches && id === "tentang") return;
    var hadFocus = w.el.contains(document.activeElement);
    w.open = false; w.min = false; w.zone = w.zone;
    w.el.classList.remove("on");
    w.el.classList.add("closing");
    w.closeT = setTimeout(function () { if (!w.open) { w.el.hidden = true; w.el.classList.remove("closing"); } }, ms(phone.matches ? 280 : 170));
    var i = order.indexOf(id);
    if (i >= 0) order.splice(i, 1);
    syncFront();
    runDots();
    if (phone.matches && !Object.keys(WINS).some(function (k) { return k !== "tentang" && WINS[k].open; })) html.style.overflow = "";
    if (!phone.matches && location.hash === "#" + id) history.replaceState(null, "", location.pathname + location.search);
    if (hadFocus && !silent) {
      var back = w.opener && document.contains(w.opener) && w.opener.offsetParent !== null ? w.opener : null;
      var f = frontId();
      if (back && !WINS[id].el.contains(back)) back.focus({ preventScroll: true });
      else if (f) WINS[f].title.focus({ preventScroll: true });
      else { var d = dockItem(id); if (d) d.focus(); }
    }
    speak(titleOf(id) + " " + t("say.closed"));
  }
  function minimize(id) {
    var w = WINS[id];
    if (!w || !w.open || w.min) return;
    if (phone.matches) { closeWin(id); return; }
    var d = dockItem(id) || $(".dk");
    var dr = d.getBoundingClientRect(), r = w.rect;
    w.el.style.setProperty("--mx", Math.round(dr.left + dr.width / 2 - (r.x + r.w / 2)) + "px");
    w.el.style.setProperty("--my", Math.round(dr.top - BAR - (r.y + r.h / 2)) + "px");
    var hadFocus = w.el.contains(document.activeElement);
    w.min = true;
    w.el.classList.remove("on");
    w.el.classList.add("mini");
    w.minT = setTimeout(function () { if (w.min) { w.el.classList.add("away"); w.el.inert = true; } }, ms(300));
    syncFront();
    if (hadFocus) { var f = frontId(); if (f) WINS[f].title.focus({ preventScroll: true }); else if (d) d.focus(); }
  }
  function restoreWin(id) {
    var w = WINS[id];
    clearTimeout(w.minT);
    w.min = false;
    w.el.inert = false;
    w.el.classList.remove("away");
    void w.el.offsetWidth;
    w.el.classList.remove("mini");
    w.el.classList.add("on");
    focusWin(id, true);
    setTimeout(function () { if (w.open && !w.min) w.title.focus({ preventScroll: true }); }, ms(60));
  }
  function dockToggle(id, el) {
    var w = WINS[id];
    if (phone.matches) { openWin(id, el); return; }
    if (w.open && !w.min && w.desk === curDesk && frontId() === id) minimize(id);
    else openWin(id, el);
  }

  // Snap zones of Tata jendela
  var GAP = 8;
  function zoneRect(z) {
    var W = areaW(), H = areaH(), g = GAP;
    var hw = (W - g * 3) / 2, hh = (H - g * 3) / 2, tw = (W - g * 4) / 3;
    var R = {
      l2: [g, g, hw, H - g * 2], r2: [g * 2 + hw, g, hw, H - g * 2], t2: [g, g, W - g * 2, hh], b2: [g, g * 2 + hh, W - g * 2, hh],
      l3: [g, g, tw, H - g * 2], c3: [g * 2 + tw, g, tw, H - g * 2], r3: [g * 3 + tw * 2, g, tw, H - g * 2],
      tl: [g, g, hw, hh], tr: [g * 2 + hw, g, hw, hh], bl: [g, g * 2 + hh, hw, hh], br: [g * 2 + hw, g * 2 + hh, hw, hh],
      full: [g, g, W - g * 2, H - g * 2]
    }[z];
    if (z === "center") {
      var cw = Math.min(900, Math.round(W * 0.6)), ch = Math.min(H - g * 2, Math.round(H * 0.8));
      R = [Math.round((W - cw) / 2), Math.round((H - ch) / 2), cw, ch];
    }
    return R ? { x: Math.round(R[0] + LRES), y: Math.round(R[1]), w: Math.round(R[2]), h: Math.round(R[3]) } : null;
  }
  function snapWin(id, z, from) {
    var w = WINS[id];
    if (!w || !w.open || phone.matches) return;
    if (w.min) restoreWin(id);
    var nr = zoneRect(z);
    if (!nr) return;
    if (!w.zone) w.restore = { w: w.rect.w, h: w.rect.h };
    w.zone = z === "center" ? null : z;
    flip(w, from || w.rect, nr);
    focusWin(id, true);
  }
  // Move and resize with transforms only
  function flip(w, from, to) {
    var el = w.el;
    w.rect = { x: to.x, y: to.y, w: to.w, h: to.h };
    el.classList.add("drag");
    place(w);
    el.style.transformOrigin = "0 0";
    el.style.transform = "translate(" + (from.x - to.x) + "px," + (from.y - to.y) + "px) scale(" + (from.w / to.w).toFixed(4) + "," + (from.h / to.h).toFixed(4) + ")";
    void el.offsetWidth;
    el.classList.remove("drag");
    el.classList.add("settle");
    el.style.transform = "";
    clearTimeout(w.settleT);
    w.settleT = setTimeout(function () { el.classList.remove("settle"); el.style.transformOrigin = ""; }, ms(320) + 20);
  }
  function tileAll() {
    var ids = Object.keys(WINS).filter(function (id) { var w = WINS[id]; return w.open && !w.min && w.desk === curDesk; });
    var zones = { 1: ["full"], 2: ["l2", "r2"], 3: ["l3", "c3", "r3"], 4: ["tl", "tr", "bl", "br"] }[Math.min(ids.length, 4)];
    if (!zones) return;
    ids.sort(function (a, b) { return order.indexOf(a) - order.indexOf(b); });
    ids.slice(-4).forEach(function (id, i) { snapWin(id, zones[i]); });
  }

  // Drag by the title bar
  var ghost = $("#snap-ghost");
  function zoneAt(x, y) {
    var W = window.innerWidth, H = window.innerHeight, e = 10, c = 70;
    var top = y <= BAR + 4, left = x <= e, right = x >= W - e, bottom = y >= H - RESERVE - 4;
    if (left) return y < BAR + c ? "tl" : bottom || y > H - RESERVE - c ? "bl" : "l2";
    if (right) return y < BAR + c ? "tr" : bottom || y > H - RESERVE - c ? "br" : "r2";
    if (top) return "full";
    return null;
  }
  function showGhost(z, wz) {
    if (!z) { ghost.classList.remove("on"); ghost.dataset.z = ""; return; }
    if (ghost.dataset.z === z) return;
    ghost.dataset.z = z;
    var r = zoneRect(z);
    var s = ghost.style;
    s.left = r.x + "px"; s.top = r.y + BAR + "px"; s.width = r.w + "px"; s.height = r.h + "px"; s.zIndex = wz - 1;
    ghost.classList.add("on");
  }
  function dragInit(w, bar) {
    var D = null;
    on(bar, "pointerdown", function (e) {
      if (phone.matches || e.button !== 0 || e.target.closest("button") || !w.open) return;
      e.preventDefault();
      bar.setPointerCapture(e.pointerId);
      D = { sx: e.clientX, sy: e.clientY, x: e.clientX, y: e.clientY, moved: false, raf: 0, zone: null, base: { x: w.rect.x, y: w.rect.y, w: w.rect.w, h: w.rect.h } };
    });
    on(bar, "pointermove", function (e) {
      if (!D) return;
      D.x = e.clientX; D.y = e.clientY;
      if (!D.moved && Math.abs(D.x - D.sx) + Math.abs(D.y - D.sy) < 4) return;
      if (!D.moved) {
        D.moved = true;
        w.el.classList.add("drag");
        // A tiled window gets its old size back
        if (w.zone && w.restore) {
          var k = (D.sx - w.rect.x) / w.rect.w;
          w.rect = { x: Math.round(D.sx - k * w.restore.w), y: w.rect.y, w: w.restore.w, h: w.restore.h };
          w.zone = null;
          place(w);
          D.base = { x: w.rect.x, y: w.rect.y, w: w.rect.w, h: w.rect.h };
        }
      }
      if (!D.raf) D.raf = raf(function () {
        if (!D) return;
        D.raf = 0;
        var dx = D.x - D.sx, dy = Math.max(D.y - D.sy, -D.base.y);
        w.el.style.transform = "translate3d(" + dx + "px," + dy + "px,0)";
        var z = zoneAt(D.x, D.y);
        if (z !== D.zone) { D.zone = z; showGhost(z, +w.el.style.zIndex); }
      });
    });
    function end(e) {
      if (!D) return;
      var d = D; D = null;
      cancelAnimationFrame(d.raf);
      if (bar.hasPointerCapture && bar.hasPointerCapture(e.pointerId)) bar.releasePointerCapture(e.pointerId);
      showGhost(null);
      if (!d.moved) return;
      var dx = d.x - d.sx, dy = Math.max(d.y - d.sy, -d.base.y);
      var from = { x: d.base.x + dx, y: d.base.y + dy, w: d.base.w, h: d.base.h };
      var z = e.type === "pointerup" ? zoneAt(d.x, d.y) : null;
      w.el.style.transform = "";
      if (z) { w.el.style.transform = ""; w.restore = { w: d.base.w, h: d.base.h }; w.zone = null; snapWin(w.id, z, from); return; }
      w.rect = clampRect(from);
      place(w);
      void w.el.offsetWidth;
      w.el.classList.remove("drag");
    }
    on(bar, "pointerup", end);
    on(bar, "pointercancel", end);
    on(bar, "dblclick", function (e) {
      if (phone.matches || e.target.closest("button")) return;
      if (w.zone === "full" && w.restore) { var r = defaultRect(w); r.w = w.restore.w; r.h = w.restore.h; w.zone = null; flip(w, w.rect, clampRect(r)); }
      else snapWin(w.id, "full");
    });
  }

  // Keep windows inside a resized screen
  var lastMode = phone.matches;
  function onResize() {
    if (phone.matches !== lastMode) {
      lastMode = phone.matches;
      Object.keys(WINS).forEach(function (id) {
        var w = WINS[id];
        w.el.style.left = w.el.style.top = w.el.style.width = w.el.style.height = w.el.style.zIndex = "";
        w.rect = null; w.zone = null;
        if (w.open) { w.open = false; w.el.hidden = true; w.el.classList.remove("on", "mini", "away", "closing"); w.el.inert = false; }
      });
      order = [];
      html.style.overflow = "";
      setupMode();
      return;
    }
    if (phone.matches) return;
    barFit();
    var glide = FS.flip && kNow(), olds = {};
    FS.flip = false;
    Object.keys(WINS).forEach(function (id) { var r = WINS[id].rect; if (r) olds[id] = { x: r.x, y: r.y, w: r.w, h: r.h }; });
    // Untouched start pair re-fits as a pair
    var kept = pairKept() && !!startPair();
    Object.keys(WINS).forEach(function (id) {
      var w = WINS[id];
      if (!w.open || !w.rect) return;
      if (kept && (id === "tentang" || id === "baru")) { }
      else if (w.zone) w.rect = zoneRect(w.zone);
      else {
        clampRect(w.rect);
        // Pull fully inside when it fits
        w.rect.x = Math.max(8, Math.min(w.rect.x, areaW() - w.rect.w - 8));
        w.rect.y = Math.max(0, Math.min(w.rect.y, areaH() - w.rect.h));
      }
      var o = olds[id], r = w.rect;
      if (glide && o && !w.min && (o.x !== r.x || o.y !== r.y || o.w !== r.w || o.h !== r.h)) flip(w, o, r);
      else place(w);
    });
    if (kept) pairMark();
    DK.cache = null;
  }
  var rzT = 0;
  on(window, "resize", function () { clearTimeout(rzT); rzT = setTimeout(onResize, 80); });

  // ---------- Virtual desktops ----------
  var vdBtns = $$(".vd-dot");
  function switchDesk(n) {
    if (n === curDesk) return;
    curDesk = n;
    vdBtns.forEach(function (b, i) { b.setAttribute("aria-pressed", i === n ? "true" : "false"); });
    Object.keys(WINS).forEach(function (id) {
      var w = WINS[id];
      if (!w.open) return;
      var here = w.desk === n && !w.min;
      if (here) { w.el.classList.remove("away"); w.el.inert = false; void w.el.offsetWidth; w.el.classList.add("on"); }
      else if (!w.min) { w.el.classList.remove("on"); w.el.inert = true; (function (el) { setTimeout(function () { if (el.inert) el.classList.add("away"); }, ms(200)); })(w.el); }
    });
    syncFront();
    speak("Desktop " + (n + 1));
  }
  vdBtns.forEach(function (b, i) { on(b, "click", function () { switchDesk(i); }); });

  // ---------- Overlays: cards, menus, capsule ----------
  var openOverlay = null;
  function closeOverlays(except) {
    if (openOverlay && openOverlay !== except) openOverlay.close(true);
  }
  function anchorPlace(el, anchor) {
    var r = anchor.getBoundingClientRect();
    var W = window.innerWidth;
    el.style.left = el.style.right = el.style.top = el.style.bottom = "";
    if (phone.matches) return;
    var cw = el.offsetWidth;
    var fromDock = !!anchor.closest(".dock");
    var x = Math.round(Math.max(8, Math.min(r.left + r.width / 2 - cw / 2, W - cw - 8)));
    if (anchor.closest(".tb-right")) x = Math.round(Math.max(8, Math.min(r.right - cw, W - cw - 8)));
    el.style.left = x + "px";
    if (fromDock) {
      el.style.bottom = Math.round(window.innerHeight - dockEl.getBoundingClientRect().top + 10) + "px";
      el.style.setProperty("--cy", "8px");
      el.style.setProperty("--co", Math.round(r.left + r.width / 2 - x) + "px 100%");
    } else {
      el.style.top = BAR + 8 + "px";
      el.style.setProperty("--cy", "-8px");
      el.style.setProperty("--co", Math.round(r.left + r.width / 2 - x) + "px 0");
    }
  }
  function Card(id) {
    var el = $("#" + id);
    var self = { el: el, anchor: null, t: 0, open: false };
    self.show = function (anchor) {
      closeOverlays(self);
      if (self.open) { self.close(); return; }
      self.open = true;
      self.anchor = anchor;
      clearTimeout(self.t);
      el.hidden = false;
      el.classList.remove("on");
      if (self.before) self.before();
      anchorPlace(el, anchor);
      $$('[data-card="' + id + '"]').forEach(function (b) { b.setAttribute("aria-expanded", "true"); });
      openOverlay = self;
      void el.offsetWidth;
      el.classList.add("on");
      var f = el.querySelector("input[type=search], [aria-selected=true], button, a, input");
      if (f) setTimeout(function () { if (self.open) f.focus({ preventScroll: true }); }, 20);
    };
    self.close = function (silent) {
      if (!self.open) return;
      self.open = false;
      if (openOverlay === self) openOverlay = null;
      el.classList.remove("on");
      self.t = setTimeout(function () { el.hidden = true; }, ms(170));
      $$('[data-card="' + id + '"]').forEach(function (b) { b.setAttribute("aria-expanded", "false"); });
      if (!silent && self.anchor && el.contains(document.activeElement)) self.anchor.focus({ preventScroll: true });
      else if (!silent && self.anchor && document.activeElement === document.body) self.anchor.focus({ preventScroll: true });
    };
    on(el, "keydown", function (e) { if (e.key === "Escape") { e.stopPropagation(); self.close(); } });
    on(el, "focusout", function (e) {
      if (self.open && e.relatedTarget && !el.contains(e.relatedTarget) && e.relatedTarget !== self.anchor) self.close(true);
    });
    return self;
  }
  var CARDS = {};
  ["c-start", "c-quick", "c-cal", "c-folder"].forEach(function (id) { CARDS[id] = Card(id); });
  $$("[data-card]").forEach(function (b) { if (CARDS[b.dataset.card]) on(b, "click", function () { CARDS[b.dataset.card].show(b); }); });
  on(document, "pointerdown", function (e) {
    if (!openOverlay) return;
    var o = openOverlay;
    if (o.el.contains(e.target)) return;
    if (o.anchor && o.anchor.contains(e.target)) return;
    if (o.isMenu && e.target.closest(".tb-left")) return;
    o.close(true);
  }, true);

  // Menus with arrow keys
  var MENUS = {};
  function menuItems(m) { return $$('[role^="menuitem"]', m); }
  function Menu(id) {
    var el = $("#" + id);
    var self = { el: el, isMenu: true, open: false, anchor: null, ctx: {} , t: 0 };
    self.show = function (anchor, ctx, pt, keyboard) {
      closeOverlays(self);
      self.ctx = ctx || {};
      self.open = true;
      self.anchor = anchor;
      clearTimeout(self.t);
      el.hidden = false;
      el.classList.remove("on");
      syncChecks();
      var mw = el.offsetWidth, mh = el.offsetHeight, W = window.innerWidth, H = window.innerHeight;
      var x, y;
      if (pt) { x = pt.x; y = pt.y; }
      else { var r = anchor.getBoundingClientRect(); x = r.left; y = r.bottom + 4; if (anchor.closest(".win-bar")) x = r.right - mw; }
      el.style.left = Math.round(Math.max(6, Math.min(x, W - mw - 6))) + "px";
      el.style.top = Math.round(Math.max(BAR + 2, Math.min(y, H - mh - 6))) + "px";
      if (anchor) anchor.setAttribute("aria-expanded", "true");
      openOverlay = self;
      void el.offsetWidth;
      el.classList.add("on");
      var items = menuItems(el);
      if (keyboard || pt) setTimeout(function () { if (self.open && items[0]) items[0].focus({ preventScroll: true }); }, 10);
    };
    self.close = function (silent) {
      if (!self.open) return;
      self.open = false;
      if (openOverlay === self) openOverlay = null;
      el.classList.remove("on");
      self.t = setTimeout(function () { el.hidden = true; }, ms(130));
      if (self.anchor) self.anchor.setAttribute("aria-expanded", "false");
      if (!silent && self.anchor && (el.contains(document.activeElement) || document.activeElement === document.body)) self.anchor.focus({ preventScroll: true });
    };
    on(el, "keydown", function (e) {
      var items = menuItems(el), i = items.indexOf(document.activeElement);
      if (e.key === "Escape") { e.preventDefault(); e.stopPropagation(); self.close(); return; }
      if (e.key === "Tab") { self.close(true); return; }
      var step = { ArrowDown: 1, ArrowUp: -1, ArrowRight: id === "m-snap" ? 1 : 0, ArrowLeft: id === "m-snap" ? -1 : 0 }[e.key];
      if (e.key === "Home") { e.preventDefault(); items[0].focus(); return; }
      if (e.key === "End") { e.preventDefault(); items[items.length - 1].focus(); return; }
      if (step) { e.preventDefault(); items[(i + step + items.length) % items.length].focus(); return; }
      if ((e.key === "ArrowRight" || e.key === "ArrowLeft") && self.anchor && self.anchor.closest(".tb-left")) {
        e.preventDefault();
        var tb = $$(".tb-left [data-menu]").filter(function (b) { return b.offsetParent; });
        var j = tb.indexOf(self.anchor), n = tb[(j + (e.key === "ArrowRight" ? 1 : -1) + tb.length) % tb.length];
        MENUS[n.dataset.menu].show(n, null, null, true);
      }
    });
    on(el, "click", function (e) {
      var it = e.target.closest('[role^="menuitem"]');
      if (!it) return;
      var act = it.dataset.act;
      var ctx = self.ctx;
      self.close(!!act && /^(open|start|rak|capsule|fs)/.test(act));
      if (act) { e.preventDefault(); run(act, ctx, self.anchor); }
    });
    return self;
  }
  ["m-tepi", "m-app", "m-berkas", "m-edit", "m-view", "m-win", "m-help", "m-ctx", "m-snap"].forEach(function (id) { MENUS[id] = Menu(id); });
  function openMenu(id, anchor, ctx) {
    var m = MENUS[id];
    if (m.open && m.anchor === anchor) { m.close(); return; }
    m.show(anchor, ctx);
  }
  $$(".tb-left [data-menu]").forEach(function (b) {
    on(b, "click", function (e) { openMenu(b.dataset.menu, b, null); if (e.detail === 0) { var it = menuItems(MENUS[b.dataset.menu].el)[0]; if (it) it.focus(); } });
    on(b, "keydown", function (e) {
      if (e.key === "ArrowDown") { e.preventDefault(); MENUS[b.dataset.menu].show(b, null, null, true); return; }
      if (e.key !== "ArrowRight" && e.key !== "ArrowLeft") return;
      e.preventDefault();
      var tb = $$(".tb-left [data-menu]").filter(function (x) { return x.offsetParent; });
      var n = tb[(tb.indexOf(b) + (e.key === "ArrowRight" ? 1 : -1) + tb.length) % tb.length];
      var wasOpen = MENUS[b.dataset.menu].open;
      n.focus();
      if (wasOpen) MENUS[n.dataset.menu].show(n);
    });
    // Menubar: hover switches open menus
    on(b, "pointerenter", function () { if (openOverlay && openOverlay.isMenu && openOverlay.anchor && openOverlay.anchor.closest(".tb-left") && openOverlay.anchor !== b) MENUS[b.dataset.menu].show(b); });
  });
  function syncChecks() {
    $$('[data-act^="theme:"][role="menuitemradio"]').forEach(function (b) { b.setAttribute("aria-checked", b.dataset.act === "theme:" + S.theme ? "true" : "false"); });
    $$('[data-act^="bening:"]').forEach(function (b) { b.setAttribute("aria-checked", b.dataset.act === "bening:" + S.bening ? "true" : "false"); });
    var f = frontId();
    $$('#m-app [role=menuitem], #m-berkas [data-act="close"], #m-edit [data-act^="copy"], #m-win [role=menuitem]').forEach(function (b) {
      var need = b.dataset.act !== "tileall";
      b.setAttribute("aria-disabled", need && !f ? "true" : "false");
    });
  }

  // Desktop right-click menu
  on(desk, "contextmenu", function (e) {
    if (phone.matches || e.target.closest(".win")) return;
    e.preventDefault();
    MENUS["m-ctx"].show(null, {}, { x: e.clientX, y: e.clientY });
  });
  on(desk, "keydown", function (e) {
    if ((e.key === "ContextMenu" || (e.shiftKey && e.key === "F10")) && e.target.closest(".icons")) {
      e.preventDefault();
      var r = e.target.getBoundingClientRect();
      MENUS["m-ctx"].show(null, {}, { x: r.left + 20, y: r.top + 40 });
    }
  });

  // Every menu action
  function run(act, ctx, anchor) {
    var p = act.split(":");
    var target = (ctx && ctx.win) || frontId();
    if (p[0] === "open") openWin(p[1], anchor);
    else if (p[0] === "min") { if (target) minimize(target); }
    else if (p[0] === "close") { if (target) closeWin(target); }
    else if (p[0] === "closeall") Object.keys(WINS).forEach(function (id) { if (WINS[id].open && WINS[id].desk === curDesk) closeWin(id, true); });
    else if (p[0] === "snap") { if (target) snapWin(target, p[1]); }
    else if (p[0] === "tileall") tileAll();
    else if (p[0] === "theme") setTheme(p[1] === "toggle" ? (S.theme === "dark" ? "light" : "dark") : p[1]);
    else if (p[0] === "bening") setBening(p[1]);
    else if (p[0] === "fs") fsToggle();
    else if (p[0] === "start") CARDS["c-start"].show($('.dk[data-card="c-start"]'));
    else if (p[0] === "rak") rakShow(1);
    else if (p[0] === "capsule") capOpen();
    else if (p[0] === "copylink") { if (target) copyText("https://odlaver.github.io/tepi/" + (lang === "en" ? "?lang=en" : "") + "#" + target); }
    else if (p[0] === "copytext") { if (target) copyText(WINS[target].el.querySelector(".win-body").innerText.trim().replace(/\n{3,}/g, "\n\n")); }
  }

  // ---------- Dock ----------
  var dockRow = $("#dock-row"), dockGlass = $(".dock-glass", dockEl), dockEdge = $("#dock-edge");
  var dkItems = $$("#dock-row > li");
  var dkLabel = $("#dk-label");
  var DK = { x: 0, raf: 0, on: false, hover: null, cache: null, last: 0, hideT: 0, away: false, lx: 0, lv: 0, lt: 0 };
  $$(".dk[data-open]").forEach(function (a) {
    on(a, "click", function (e) { e.preventDefault(); dockToggle(a.dataset.open, a); });
  });
  ["tentang", "performa", "android", "pengaturan"].forEach(function (id) { var d = dockItem(id); if (d) d.parentNode.classList.add("hide-m"); });
  $('.dk[data-card="c-folder"]').parentNode.classList.add("hide-m");
  function vert() { var p = dockEl.dataset.pos; return p === "left" || p === "right"; }
  function dockMeasure() {
    var v = vert();
    DK.cache = dkItems.filter(function (li) { return !li.hidden && li.offsetParent; }).map(function (li) {
      var r = li.getBoundingClientRect();
      return { li: li, el: li.firstElementChild, c: v ? r.top + r.height / 2 : r.left + r.width / 2, w: v ? r.height : r.width, sep: li.classList.contains("dk-sep"), s: 1, vs: 0 };
    });
    var g = dockGlass.getBoundingClientRect(), r = dockEl.getBoundingClientRect();
    DK.len = v ? g.height : g.width;
    DK.dockLeft = r.left; DK.dockTop = r.top;
  }
  // Label width from text metrics, no layout read
  var lblCtx = null, lblPad = 0;
  function labelW(text) {
    if (!lblCtx) {
      lblCtx = document.createElement("canvas").getContext("2d");
      var cs = getComputedStyle(dkLabel);
      lblCtx.font = cs.fontWeight + " " + cs.fontSize + " " + cs.fontFamily;
      lblPad = parseFloat(cs.paddingLeft) + parseFloat(cs.paddingRight) + parseFloat(cs.borderLeftWidth) + parseFloat(cs.borderRightWidth);
    }
    return Math.ceil(lblCtx.measureText(text).width + lblPad);
  }
  // Grow spring k=900, zeta 0.82 (DockWindow.cs)
  function dockFrame(now) {
    DK.raf = 0;
    if (!DK.cache) dockMeasure();
    var dt = Math.min(1 / 30, DK.last ? (now - DK.last) / 1000 : 1 / 60);
    DK.last = now;
    var ic = +X("dockbar.icon"), mag = Math.max(1, Math.min(2, X("dockbar.mag") / 100));
    // Fixed dock: narrower wave, nothing shifts
    var fixed = X("dockbar.magmode") !== "Dock melebar", sig = (fixed ? 0.95 : 1.35) * ic, top = null;
    var live = DK.on && mag > 1 && !still(), busy = false, total = 0, L = 0;
    DK.cache.forEach(function (it) {
      var tgt = 1;
      if (live && !it.sep) { var d = DK.x - it.c; tgt = 1 + (mag - 1) * Math.exp(-d * d / (2 * sig * sig)); }
      if (still()) { it.s = tgt; it.vs = 0; }
      else {
        var a = -900 * (it.s - tgt) - 49.2 * it.vs;
        it.vs += a * dt; it.s += it.vs * dt;
        if (Math.abs(it.s - tgt) > 0.0005 || Math.abs(it.vs) > 0.005) busy = true; else { it.s = tgt; it.vs = 0; }
      }
      it.ext = it.sep || fixed ? 0 : ic * (it.s - 1);
      if (!it.sep && it.s > 1.001 && (!top || it.s > top.s)) top = it;
      var lo = it.c - it.w / 2;
      L += it.ext * Math.max(0, Math.min(1, (DK.x - lo) / it.w));
      total += it.ext;
    });
    var acc = 0, v = vert(), ax = v ? "translateY(" : "translateX(";
    var flip = dockEl.dataset.pos === "right" ? -1 : 1;
    DK.cache.forEach(function (it) {
      var sh = acc + it.ext / 2 - L;
      acc += it.ext;
      it.sh = sh;
      var moved = Math.abs(sh) > 0.05 || (!fixed && it.s !== 1);
      it.li.style.zIndex = fixed && it === top ? "2" : "";
      if (it.sep) it.li.style.transform = moved ? ax + sh.toFixed(2) + "px)" : "";
      else {
        it.el.style.transform = moved ? ax + sh.toFixed(2) + "px)" : "";
        var g = it.el.firstElementChild, p = it.el.children[1];
        g.style.transform = it.s !== 1 ? "scale(" + it.s.toFixed(4) + ")" : "";
        p.style.transform = it.s !== 1 ? fixed ? g.style.transform : (v ? "scale(" + Math.min(it.s, 1.165).toFixed(4) + "," + it.s.toFixed(4) + ")" : "scale(" + it.s.toFixed(4) + "," + Math.min(it.s, 1.165).toFixed(4) + ")") : "";
      }
    });
    var gs = (DK.len + total) / DK.len;
    dockGlass.style.transform = total > 0.1 ? ax + (total / 2 - L).toFixed(2) + "px) " + (v ? "scaleY(" : "scaleX(") + gs.toFixed(4) + ")" : "";
    labelPlace(dt);
    if (busy || DK.lt) DK.raf = raf(dockFrame);
    else DK.last = 0;
  }
  function dockKick() { if (!DK.raf) DK.raf = raf(dockFrame); }
  // Label glides between icons, spring 0.2s
  function labelPlace(dt) {
    if (!DK.hover || !DK.cache) { DK.lt = 0; return; }
    var it = DK.cache.filter(function (c) { return c.el === DK.hover; })[0];
    if (!it) return;
    var ic = +X("dockbar.icon"), v = vert();
    var tgt = it.c + (it.sh || 0) - (v ? DK.dockTop : DK.dockLeft);
    if (DK.lt === 2 || still()) { DK.lx = tgt; DK.lv = 0; DK.lt = 1; }
    else { var a = -987 * (DK.lx - tgt) - 62.8 * DK.lv; DK.lv += a * dt; DK.lx += DK.lv * dt; }
    if (Math.abs(DK.lx - tgt) < 0.2 && Math.abs(DK.lv) < 1) { DK.lx = tgt; DK.lt = 0; } else DK.lt = 1;
    var lift = ic * ((it.s || 1) - 1);
    if (v) dkLabel.style.transform = "translate(" + (dockEl.dataset.pos === "right" ? -Math.round(lift) : Math.round(lift)) + "px," + Math.round(DK.lx - 13) + "px)";
    else {
      var x = Math.max(4 - DK.dockLeft, Math.min(window.innerWidth - 4 - DK.dockLeft - DK.lw, DK.lx - DK.lw / 2));
      dkLabel.style.transform = "translate(" + Math.round(x) + "px," + Math.round(-lift) + "px)";
    }
  }
  function labelFor(el) {
    var k = el.dataset.i18nDl;
    return k ? t(k) : (el.dataset.label || "");
  }
  function showLabel(el) {
    var first = !DK.hover;
    DK.hover = el;
    dkLabel.textContent = labelFor(el);
    DK.lw = labelW(dkLabel.textContent);
    if (!DK.cache) dockMeasure();
    if (first) DK.lt = 2;
    labelPlace(1 / 60);
    dkLabel.classList.add("on");
    dockKick();
  }
  function hideLabel() { DK.hover = null; dkLabel.classList.remove("on"); }
  on(dockEl, "pointerenter", function (e) {
    if (e.pointerType !== "mouse" || phone.matches) return;
    DK.cache = null;
    dockMeasure();
    DK.on = true;
    dockShow();
  });
  on(dockEl, "pointermove", function (e) {
    if (e.pointerType !== "mouse" || phone.matches) return;
    DK.x = vert() ? e.clientY : e.clientX;
    if (html.classList.contains("glint")) { var r = dockEl.getBoundingClientRect(); dockEl.style.setProperty("--gx", (e.clientX - r.left).toFixed(0) + "px"); }
    dockKick();
  }, { passive: true });
  on(dockEl, "pointerleave", function () {
    DK.on = false;
    hideLabel();
    dockKick();
    dockHideLater();
  });
  dkItems.forEach(function (li) {
    var el = li.firstElementChild;
    if (!el || li.classList.contains("dk-sep")) return;
    on(el, "pointerenter", function (e) { if (e.pointerType === "mouse" && !phone.matches) showLabel(el); });
    on(el, "focus", function () { if (!phone.matches) { DK.cache = null; dockShow(); showLabel(el); } });
    on(el, "blur", function () { hideLabel(); dockHideLater(); });
  });
  // Arrow keys move between icons
  on(dockRow, "keydown", function (e) {
    var els = dkItems.map(function (li) { return li.firstElementChild; }).filter(function (x) { return x && x.classList.contains("dk") && x.offsetParent; });
    var i = els.indexOf(document.activeElement);
    if (i < 0) return;
    var v = vert();
    var n = { Home: 0, End: els.length - 1 };
    n[v ? "ArrowDown" : "ArrowRight"] = i + 1;
    n[v ? "ArrowUp" : "ArrowLeft"] = i - 1;
    n = n[e.key];
    if (n === undefined) return;
    e.preventDefault();
    els[(n + els.length) % els.length].focus();
  });
  function setDockSize(v) {
    html.style.setProperty("--dock-ic", v + "px");
    DK.cache = null;
    dockLayout();
  }
  // Placement, shape, and hiding (DockLayout.cs)
  var LRES = 0, RRES = 0;
  function dockLayout() {
    var onn = X("dockbar.on") && true, pos = { Kiri: "left", Kanan: "right" }[X("dockbar.pos")] || "bottom";
    if (phone.matches) pos = "bottom";
    dockEl.hidden = !onn;
    dockEl.dataset.pos = pos;
    dockEl.dataset.style = X("dockbar.style") === "Selebar layar" ? "full" : "float";
    var shelf = $('.dk[data-panel="rak"]'), srch = $(".dk[data-capsule]");
    if (shelf) shelf.parentNode.hidden = !X("dockbar.shelf");
    if (srch) srch.parentNode.hidden = !X("dockbar.search");
    var ic = +X("dockbar.icon"), barH = ic + 16, keep = X("dockbar.hide") === "Selalu tampil";
    var full = dockEl.dataset.style === "full";
    var res = onn && keep ? barH + (full ? 0 : 6) + 8 : 0;
    RESERVE = pos === "bottom" ? res : 0;
    LRES = pos === "left" ? res : 0;
    RRES = pos === "right" ? res : 0;
    dockEdge.dataset.pos = pos;
    dockEdge.hidden = !onn || keep;
    DK.cache = null;
    DK.away = false;
    dockEl.classList.remove("away");
    dockHideLater();
    if (html.classList.contains("lit")) onResize();
  }
  function dockShow() { clearTimeout(DK.hideT); if (DK.away) { DK.away = false; dockEl.classList.remove("away"); } }
  function dockCovered() {
    var r = dockEl.getBoundingClientRect();
    return Object.keys(WINS).some(function (id) {
      var w = WINS[id];
      if (!w.open || w.min || w.desk !== curDesk) return false;
      var b = w.el.getBoundingClientRect();
      return b.left < r.right && b.right > r.left && b.top < r.bottom && b.bottom > r.top;
    });
  }
  function anyWin() { return Object.keys(WINS).some(function (id) { var w = WINS[id]; return w.open && !w.min && w.desk === curDesk; }); }
  function dockHideLater() {
    clearTimeout(DK.hideT);
    var mode = X("dockbar.hide");
    if (mode === "Selalu tampil" || phone.matches) return;
    DK.hideT = setTimeout(function () {
      if (DK.on || openOverlay || dockEl.contains(document.activeElement)) return;
      if (mode === "Otomatis" && X("dockbar.desktop") && !anyWin()) return;
      if (mode === "Saat tertutup" && !dockCovered()) return;
      DK.away = true;
      dockEl.classList.add("away");
    }, 700);
  }
  on(dockEdge, "pointerenter", dockShow);

  // ---------- Look settings ----------
  var wallSrc = { dark: "assets/img/wall-dark.webp", light: "assets/img/wall-light.webp", darkHp: "assets/img/wall-dark-hp.webp", lightHp: "assets/img/wall-light-hp.webp" };
  function wallFor(theme) {
    var port = window.matchMedia("(orientation: portrait)").matches;
    return wallSrc[theme + (port ? "Hp" : "")];
  }
  var decoded = {};
  function decodeWall(theme) {
    var src = wallFor(theme);
    if (!decoded[src]) {
      decoded[src] = new Promise(function (res) {
        var img = new Image();
        img.decoding = "async";
        img.onload = function () { (img.decode ? img.decode() : Promise.resolve()).then(res, res); };
        img.onerror = res;
        img.src = src;
        setTimeout(res, 2500);
      });
    }
    return decoded[src];
  }
  function setTheme(v, quietSave) {
    v = v === "light" ? "light" : "dark";
    decodeWall(v).then(function () {
      html.setAttribute("data-theme", v);
      glassTone();
      $('meta[name="theme-color"]').content = v === "light" ? "#d9d9dc" : "#0b0b0c";
      S.theme = v;
      if (!quietSave) save();
      syncControls();
    });
  }
  function setBening(v) {
    if (!/^(pekat|seimbang|bening)$/.test(v)) v = "seimbang";
    html.setAttribute("data-bening", v);
    S.bening = v; save();
    glassTone();
    syncControls();
  }
  // Glass tone curves, as LiquidLook.Run
  var GUARD = { dark: 80 / 255, light: 150 / 255 }, IGUARD = { dark: 120 / 255, light: 130 / 255 };
  function glassTone() {
    if (!html.classList.contains("kc")) return;
    var light = html.getAttribute("data-theme") === "light", c = { bening: 0, seimbang: 1, pekat: 2 }[S.bening];
    if (c === undefined) c = 1;
    var lift = [9, 6, 0][c] / 256, bg = light ? 245 / 255 : 0;
    // Id, veil floor, dense wash, guard (text, then Dock icons)
    [["kt", [0.05, 0.12, 0.33][c], c === 2 ? 0.25 : 0, GUARD], ["ki", [0.05, 0.12, 0.2][c], c === 2 ? 0.1 : 0, IGUARD]].forEach(function (f) {
      var cap = light ? f[3].light : f[3].dark;
      var v = [];
      for (var i = 0; i <= 51; i++) {
        var x = i / 51;
        x = x + (1 - x) * lift;
        x = x * (1 - f[1]) + bg * f[1];
        x = light ? Math.max(x, cap) : Math.min(x, cap);
        v.push((x * (1 - f[2]) + bg * f[2]).toFixed(3));
      }
      $$("#" + f[0] + " feComponentTransfer > *").forEach(function (n) { n.setAttribute("tableValues", v.join(" ")); });
    });
  }
  function setStill(v) {
    S.still = !!v; save();
    if (v) html.setAttribute("data-still", "1"); else html.removeAttribute("data-still");
    syncControls();
  }
  function setQuiet(v) {
    S.quiet = !!v; save();
    if (v) demoStop(); else demoSchedule(4000);
    syncControls();
  }
  function setDim(v) {
    S.dim = v || 0; save();
    html.style.setProperty("--dim", (S.dim / 100).toFixed(2));
    $("#q-bright").value = 100 - S.dim;
  }

  // App settings this desktop mirrors, by settings.ini key
  var XDEF = {
    theme: "Gelap", material: "Liquid", "glass.clarity": "Seimbang", "glass.cursor": false, lang: "Indonesia", "clock.24": "14.30",
    "dockbar.on": true, "dockbar.style": "Mengambang", "dockbar.pos": "Bawah", "dockbar.icon": 42, "dockbar.mag": 150, "dockbar.magmode": "Dock tetap",
    "dockbar.hide": "Selalu tampil", "dockbar.desktop": true, "dockbar.shelf": true, "dockbar.search": true,
    desk: "Bar atas", "bar.hide": false, "bar.desktops": true,
    place: "Atas tengah", position: 0, "place.inset": 16, "place.y": 22, dock: true,
    "island.eyes": true, "island.follow": true, "idle.face": "Mata", "idle.left": "Tanggal", "idle.right": "Jam",
    "panel.width": 560, "panel.open": "Arahkan kursor", "panel.delay": 330,
    "motion.reduce": "Otomatis", "motion.feel": "Default", dnd: false,
    "key.hide": "Ctrl+Alt+H", "key.nav": "Ctrl+Alt+I", "key.search": "Win+Alt+Space"
  };
  if (!S.app) S.app = {};
  var chg = [];
  function X(k) {
    if (k === "theme") return S.app.theme === "Otomatis" ? "Otomatis" : S.theme === "light" ? "Terang" : "Gelap";
    if (k === "glass.clarity") return { bening: "Bening", seimbang: "Seimbang", pekat: "Pekat" }[S.bening] || "Seimbang";
    if (k === "lang") return lang === "en" ? "English" : "Indonesia";
    if (k === "dnd") return !!S.quiet;
    if (k === "motion.reduce") return S.app[k] || (S.still ? "Nyala" : "Otomatis");
    return S.app[k] !== undefined ? S.app[k] : XDEF[k];
  }
  function setX(k, v) {
    // Bar atas on attaches the island (TopBar.cs SetDesk)
    if (k === "desk" && v === "Bar atas" && X("desk") !== v && !X("dock")) setX("dock", true);
    S.app[k] = v;
    save();
    applyX(k, v);
    chg.forEach(function (fn) { fn(k); });
  }
  var lightOS = window.matchMedia("(prefers-color-scheme: light)");
  function themeNow() { var m = S.app.theme; if (m === "Otomatis") setTheme(lightOS.matches ? "light" : "dark"); }
  on(lightOS, "change", themeNow);
  // New value wins over derived state
  function applyX(k, nv) {
    var v = nv !== undefined ? nv : X(k);
    switch (k) {
      case "theme": if (v !== "Otomatis") setTheme(v === "Terang" ? "light" : "dark"); else themeNow(); break;
      case "material": html.setAttribute("data-material", String(v).toLowerCase()); break;
      case "glass.clarity": setBening(String(v).toLowerCase()); break;
      case "glass.cursor": html.classList.toggle("glint", !!v); break;
      case "lang": if ((v === "English") !== (lang === "en")) applyLang(v === "English" ? "en" : "id"); break;
      case "clock.24": tick(); break;
      case "dnd": setQuiet(!!v); break;
      case "motion.reduce": setStill(v === "Nyala"); html.setAttribute("data-motion", v === "Mati" ? "on" : "auto"); break;
      case "motion.feel": html.setAttribute("data-feel", { Tenang: "tenang", Lincah: "lincah" }[v] || "bawaan"); break;
      case "dockbar.icon": setDockSize(+v); onResize(); break;
      case "dockbar.on": case "dockbar.style": case "dockbar.pos": case "dockbar.hide": case "dockbar.desktop": case "dockbar.shelf": case "dockbar.search": dockLayout(); break;
      case "desk": case "bar.hide": case "bar.desktops": barLayout(); break;
      case "place": case "position": case "place.inset": case "place.y": case "dock": islePlace(); break;
      case "island.eyes": case "island.follow": case "idle.face": case "idle.left": case "idle.right": idleRender(); break;
      case "panel.width": setPanelSize(); break;
    }
  }
  // Quick settings tiles (DockQuick.cs)
  var QS = { wifi: true, bt: false, awake: false, mic: true, plane: false, saver: false, night: false, hot: false, vol: 40 };
  function qsPaint() {
    $$(".qt").forEach(function (b) {
      var q = b.dataset.q, v = q === "dark" ? S.theme === "dark" : q === "quiet" ? !!S.quiet : QS[q];
      if (v === undefined || (typeof qBusy !== "undefined" && qBusy[q])) return;
      b.setAttribute("aria-pressed", v ? "true" : "false");
      b.querySelector(".qs").textContent = q === "wifi" && v ? "Rumah" : t(v ? "q.on" : "q.off");
    });
    $("#q-bright-n").textContent = (100 - S.dim) + "%";
    $("#q-vol-n").textContent = QS.vol + "%";
    // Slider fill, as the app's track
    $("#q-bright").style.setProperty("--p", ((60 - S.dim) / 60 * 100).toFixed(1) + "%");
    $("#q-vol").style.setProperty("--p", QS.vol + "%");
    $("#q-mute").setAttribute("aria-label", t(QS.vol ? "q.mute" : "q.unmute"));
    batPaint();
    var qp = $("#cal-quiet");
    if (qp) qp.setAttribute("aria-pressed", S.quiet ? "true" : "false");
  }
  // Battery: green and bolt while charging
  function batPaint() {
    if (typeof BATT === "undefined") return;
    var bt = $("#q-bat");
    bt.hidden = false;
    bt.querySelector("b").textContent = Math.round(BATT.level * 100) + "%";
    $$(".js-bat").forEach(function (s) {
      var w = +s.dataset.w;
      s.querySelector(".bl").setAttribute("width", Math.max(w * 0.12, w * BATT.level).toFixed(1));
      s.classList.toggle("chg", !!BATT.charging);
      s.classList.toggle("low", !BATT.charging && BATT.level <= 0.2);
    });
  }
  function syncControls() {
    qsPaint();
    chg.forEach(function (fn) { fn(""); });
  }
  hooks.push(syncControls);
  on($("#q-bright"), "input", function (e) { setDim(100 - +e.target.value); qsPaint(); });
  on($("#q-vol"), "input", function (e) { QS.vol = +e.target.value; qsPaint(); });
  on($("#q-mute"), "click", function () { QS.vol = QS.vol ? 0 : 40; $("#q-vol").value = QS.vol; qsPaint(); });
  var LATE = { wifi: 1, bt: 1, dark: 1, plane: 1, hot: 1 }, qBusy = {};
  function qLate(b, q, want, apply) {
    if (qBusy[q]) return;
    qBusy[q] = 1;
    b.classList.add("busy");
    b.setAttribute("aria-busy", "true");
    b.setAttribute("aria-pressed", want ? "true" : "false");
    b.querySelector(".qs").textContent = t(want ? "q.turnon" : "q.turnoff");
    setTimeout(function () {
      delete qBusy[q];
      b.classList.remove("busy");
      b.removeAttribute("aria-busy");
      apply();
      qsPaint();
    }, 1200);
  }
  $$(".qt").forEach(function (b) {
    on(b, "click", function () {
      var q = b.dataset.q;
      if (LATE[q]) {
        var want = b.getAttribute("aria-pressed") !== "true";
        qLate(b, q, want, function () { if (q === "dark") setX("theme", want ? "Gelap" : "Terang"); else QS[q] = want; });
      }
      else if (q === "dark") setX("theme", S.theme === "dark" ? "Terang" : "Gelap");
      else if (q === "quiet") setX("dnd", !S.quiet);
      else if (QS[q] !== undefined) { QS[q] = !QS[q]; qsPaint(); }
      else toastInfo(t("st.app"), "E946");
    });
  });
  on($("#q-tset"), "click", function () { CARDS["c-quick"].close(true); openSettings(); });
  on($("#q-wset"), "click", function () { toastInfo(t("st.app"), "E946"); });
  on($("#lang"), "click", function () { setX("lang", lang === "en" ? "Indonesia" : "English"); });

  // Bar items clear the idle island, as TopBar.cs
  var barFitKey = "";
  function barFit() {
    if (phone.matches || html.classList.contains("nobar")) return;
    var W = window.innerWidth, half = Math.ceil(idleSize()[0] / 2) + 10, key = W + "|" + half + "|" + lang + "|" + $("#tb-app").textContent + "|" + $("#tb-date").textContent + $("#tb-time").textContent;
    if (key === barFitKey) return;
    barFitKey = key;
    var stopL = W / 2 - half, stopR = W / 2 + half;
    var left = $$("#tb-menus .tb-btn"), right = [$("#vd"), $("#lang")];
    left.concat(right).forEach(function (b) { if (b) b.classList.remove("tb-off"); });
    var gone = false;
    left.forEach(function (b, i) { if (i === 0) return; if (gone || b.getBoundingClientRect().right > stopL) { gone = true; b.classList.add("tb-off"); } });
    right.forEach(function (b) { if (b && !b.hidden && b.getBoundingClientRect().left < stopR) b.classList.add("tb-off"); });
  }
  hooks.push(function () { barFitKey = ""; barFit(); });

  // Top bar: on, off, or auto-hide
  var barT = 0;
  function barLayout() {
    var on_ = X("desk") === "Bar atas" || phone.matches, auto = on_ && X("bar.hide") && !phone.matches;
    html.classList.toggle("nobar", !on_);
    html.classList.toggle("barauto", auto);
    BAR = on_ && !auto ? (phone.matches ? 44 : 34) : 0;
    $("#vd").hidden = !X("bar.desktops");
    if (typeof islePlace === "function" && isle) islePlace();
    onResize();
    barFitKey = "";
    barFit();
  }
  on(document, "pointermove", function (e) {
    if (!html.classList.contains("barauto")) return;
    if (e.clientY <= 2) { clearTimeout(barT); html.classList.add("barshow"); }
    else if (e.clientY > 40 && html.classList.contains("barshow") && !barT) barT = setTimeout(function () { barT = 0; if (!$("#topbar").contains(document.activeElement)) html.classList.remove("barshow"); }, 700);
  }, { passive: true });

  // Settings window loads on first open
  var stApi = null, stLoad = null;
  function stScript(src) {
    return new Promise(function (res, rej) { var s = document.createElement("script"); s.fetchPriority = "high"; s.src = src; s.onload = res; s.onerror = rej; document.body.appendChild(s); });
  }
  // Search data only, for the capsule
  var dLoad = null;
  function dataLoad(again) {
    if (!dLoad) dLoad = stScript("assets/js/setelan-data.js?v=268" + (again ? "&r=1" : "")).catch(function (e) { dLoad = null; throw e; });
    return dLoad;
  }
  // Into the cache, run later
  var stFetched = false;
  function stPrefetch() {
    if (stFetched || stLoad || !window.fetch) return;
    stFetched = true;
    ["assets/js/setelan-data.js?v=268", "assets/js/setelan.js?v=268"].forEach(function (u) { fetch(u, { priority: "low" }).catch(function () { }); });
  }
  function settingsLoad(again) {
    var st = $("#st");
    if (st && !st.firstChild) st.setAttribute("data-wait", t("st.wait"));
    if (!stLoad) stLoad = dataLoad(again).then(function () { return stScript("assets/js/setelan.js?v=268" + (again ? "&r=1" : "")); }).catch(function () {
      stLoad = dLoad = null;
      // One retry while the window is open
      if (!again && WINS.pengaturan && WINS.pengaturan.open) setTimeout(function () { settingsLoad(true); }, 600);
    });
    return stLoad;
  }
  // Fetch early on intent
  $$('.dk[data-open="pengaturan"], .dico[data-open="pengaturan"]').forEach(function (a) {
    on(a, "pointerenter", stPrefetch);
    on(a, "focus", stPrefetch);
  });
  function openSettings(page, row) {
    openWin("pengaturan");
    settingsLoad().then(function () { if (!stApi) return; if (row && stApi.spot) stApi.spot(row); else if (page) stApi.go(page); });
  }
  window.TepiDesk = {
    lang: function () { return lang; },
    live: function (k) { return XDEF.hasOwnProperty(k) || /^key\./.test(k); },
    get: X,
    set: setX,
    onLang: function (fn) { hooks.push(fn); },
    onChange: function (fn) { chg.push(fn); },
    open: function (id) { openWin(id); },
    coffee: function () { openCoffee(); },
    close: function (id) { closeWin(id); },
    // Centred over Settings, not modal
    supportWin: function () {
      var w = WINS.dukung, s = WINS.pengaturan;
      if (!w || phone.matches || !s.open || s.min) return false;
      var ww = Math.min(w.w, areaW() - 16), hh = w.h;
      w.rect = clampRect({ x: Math.round(s.rect.x + (s.rect.w - ww) / 2), y: Math.round(s.rect.y + (s.rect.h - hh) / 2), w: ww, h: hh });
      openWin("dukung", null, { noHistory: true });
      return true;
    },
    note: function (s) { toastInfo(s, "E946"); },
    copy: function (s) { copyText(s); },
    still: still,
    k: function () { return still() ? 0 : ({ tenang: 1.25, lincah: 0.8 }[html.getAttribute("data-feel")] || 1); },
    phone: function () { return phone.matches; },
    noGlyph: function () { return html.classList.contains("noglyph"); },
    title: function () { },
    reset: function () { try { localStorage.removeItem("tepi.desk"); } catch (e) { } },
    ready: function (api) { stApi = api; },
    settings: openSettings,
    tour: function () { openWin("pengaturan"); settingsLoad().then(function () { if (stApi) stApi.tour(0); }); }
  };

  // Shape glyphs early, in idle slices
  var warmQ = ["<span>⋮</span>"], warmed = {}, warmEl = null;
  function warmGlyphs(codes) {
    if (html.classList.contains("noglyph")) return;
    var g = [];
    codes.forEach(function (c) { c = String(c).toUpperCase(); if (/^[0-9A-F]{4}$/.test(c) && !warmed[c]) { warmed[c] = 1; g.push('<i class="gl">&#x' + c + ";</i>"); } });
    for (var i = 0; i < g.length; i += 6) warmQ.push(g.slice(i, i + 6).join(""));
    warmRun();
  }
  function warmRun() {
    if (!warmQ.length || warmEl) return;
    warmEl = document.createElement("div");
    warmEl.className = "warm";
    warmEl.setAttribute("aria-hidden", "true");
    document.body.appendChild(warmEl);
    warmLater(warmStep);
  }
  function warmLater(fn) { if (window.requestIdleCallback) requestIdleCallback(fn); else setTimeout(fn, 120); }
  function warmStep(dl) {
    // Only with real idle time left
    if (dl && dl.timeRemaining && dl.timeRemaining() < 8) { warmLater(warmStep); return; }
    warmEl.innerHTML = warmQ.shift();
    void warmEl.offsetWidth;
    if (warmQ.length) warmLater(warmStep); else { warmEl.remove(); warmEl = null; }
  }
  TepiDesk.warm = warmGlyphs;

  // Icon font is a Windows system font
  (function () {
    var c = document.createElement("canvas").getContext("2d");
    if (!c) return;
    c.font = "32px monospace";
    var a = c.measureText("").width;
    c.font = '32px "Segoe Fluent Icons", "Segoe MDL2 Assets", monospace';
    if (c.measureText("").width === a) html.classList.add("noglyph");
  })();

  // ---------- Start card (DockStart.cs) ----------
  var startGrid = $("#start-grid"), scAll = $("#sc-allg"), scRecent = $("#sc-recent"), scBody = $("#sc-body"), scRes = $("#sc-res"), scQ = $("#start-q");
  var START = ["tentang", "baru", "fitur", "performa", "privasi", "android", "gambar", "pengaturan", "unduh", "tampilan"];
  var SC = { items: [], sel: 0 };
  // Site links listed as apps
  var LINKS = [
    { k: "foot.src", href: "https://github.com/odlaver/tepi", icon: "i-gh" },
    { k: "foot.pack", href: "pack/", icon: "i-swatch" },
    { k: "kopi.s", coffee: true, icon: "i-cup" },
    { k: "ico.ig", href: "https://www.instagram.com/tepi.app/", icon: "i-ig", tile: "t-ig", tab: true }
  ];
  // Recent: the site's documents and pictures
  var RECENT = [{ id: "baru", m: 25 }, { shot: 0, m: 62 }, { id: "performa", m: 190 }, { shot: 6, m: 300 }];
  function appTile(id) { return $('.dico[data-open="' + id + '"] .tile').outerHTML; }
  function coffeeTile() { return $(".dico.js-coffee .tile").outerHTML; }
  function scTile(id) { return '<li><a class="sc-t" href="#' + id + '" data-open="' + id + '">' + appTile(id) + "<span>" + esc(titleOf(id)) + "</span></a></li>"; }
  function linkTile(l) {
    var inner = (l.coffee ? coffeeTile() : '<span class="tile ' + (l.tile || "t-slate") + '"><svg class="ic"><use href="#' + l.icon + '"/></svg></span>') + "<span>" + esc(t(l.k)) + "</span>";
    return "<li>" + (l.coffee ? '<button type="button" class="sc-t" data-coffee="1" aria-haspopup="dialog">' + inner + "</button>" : '<a class="sc-t" href="' + l.href + '"' + (l.tab ? ' target="_blank" rel="noopener"' : "") + ">" + inner + "</a>") + "</li>";
  }
  // Fmt.Ago
  function scAgo(m) { return m < 1 ? t("ago.now") : m < 60 ? f2(t("ago.m"), m) : m < 1440 ? f2(t("ago.h"), Math.floor(m / 60)) : f2(t("ago.d"), Math.floor(m / 1440)); }
  function recentHtml() {
    return RECENT.map(function (r) {
      var icon, name, attr;
      if (r.id) { icon = appTile(r.id); name = titleOf(r.id); attr = 'href="#' + r.id + '" data-open="' + r.id + '"'; }
      else {
        var img = shotImgs[r.shot];
        icon = '<img class="thumb" src="' + img.getAttribute("src") + '" alt="" loading="lazy" decoding="async">';
        name = img.closest("figure").querySelector("figcaption").textContent;
        attr = 'href="#gambar" data-shot="' + r.shot + '"';
      }
      return '<li><a class="sc-r" ' + attr + ">" + icon + '<span class="o-t"><b>' + esc(name) + "</b><span>" + esc(scAgo(r.m)) + "</span></span></a></li>";
    }).join("");
  }
  function startFill() {
    var q = scQ.value.trim();
    scBody.classList.toggle("q", !!q);
    scRes.hidden = !q;
    if (q) {
      SC.items = capItems(q, 0);
      SC.sel = Math.min(SC.sel, Math.max(0, SC.items.length - 1));
      patchRows(scRes, rowsHtml(SC.items, SC.sel, "so-"));
      scQ.setAttribute("aria-activedescendant", SC.items.length ? "so-" + SC.sel : "");
      return;
    }
    scQ.removeAttribute("aria-activedescendant");
    startGrid.innerHTML = START.map(scTile).join("") + linkTile(LINKS[2]);
    scRecent.innerHTML = recentHtml();
    var all = START.map(function (id) { return { n: titleOf(id), h: scTile(id) }; }).concat(LINKS.map(function (l) { return { n: t(l.k), h: linkTile(l) }; }));
    all.sort(function (a, b) { return a.n.localeCompare(b.n); });
    scAll.innerHTML = all.map(function (a) { return a.h; }).join("");
  }
  function scClose() { var a = CARDS["c-start"].anchor; CARDS["c-start"].close(true); return a; }
  CARDS["c-start"].before = function () { scQ.value = ""; SC.sel = 0; scBody.scrollTop = 0; $("#sc-pm").hidden = true; startFill(); dataLoad().catch(function () { }); };
  on(scQ, "input", function () { SC.sel = 0; startFill(); });
  on(scQ, "keydown", function (e) {
    var q = scQ.value.trim();
    if (q && (e.key === "ArrowDown" || e.key === "ArrowUp")) {
      e.preventDefault();
      if (!SC.items.length) return;
      SC.sel = (SC.sel + (e.key === "ArrowDown" ? 1 : -1) + SC.items.length) % SC.items.length;
      startFill();
      var o = $("#so-" + SC.sel); if (o) o.scrollIntoView({ block: "nearest" });
    } else if (e.key === "Enter") {
      e.preventDefault();
      if (q) pickItem(SC.items[SC.sel], scClose);
      else { var a = startGrid.querySelector("a"); if (a) a.click(); }
    } else if (!q && e.key === "ArrowDown") { e.preventDefault(); var f = startGrid.querySelector(".sc-t"); if (f) f.focus(); }
    else if (e.key === "Escape" && q) { e.preventDefault(); e.stopPropagation(); scQ.value = ""; startFill(); }
  });
  // Arrows walk tiles; rows jump by nearest centre
  on(scBody, "keydown", function (e) {
    var els = $$(".sc-t, .sc-r", scBody).filter(function (x) { return x.offsetParent; });
    var i = els.indexOf(document.activeElement);
    if (i < 0) return;
    if (e.key.length === 1 && !e.ctrlKey && !e.altKey && !e.metaKey && e.key !== " ") { scQ.focus(); return; }
    var n = -1;
    if (e.key === "ArrowRight") n = Math.min(els.length - 1, i + 1);
    else if (e.key === "ArrowLeft") n = Math.max(0, i - 1);
    else if (e.key === "ArrowDown" || e.key === "ArrowUp") {
      var r = els[i].getBoundingClientRect(), cx = r.left + r.width / 2, down = e.key === "ArrowDown", best = 1e9;
      els.forEach(function (x, k) {
        var b = x.getBoundingClientRect();
        var dy = down ? b.top - r.bottom : r.top - b.bottom;
        if (dy < -2) return;
        var d = dy * 10 + Math.abs(b.left + b.width / 2 - cx);
        if (d < best) { best = d; n = k; }
      });
      if (n < 0 && !down) { e.preventDefault(); scQ.focus(); return; }
    }
    if (n < 0) return;
    e.preventDefault();
    els[n].focus();
    els[n].scrollIntoView({ block: "nearest" });
  });
  on(scBody, "click", function (e) {
    var o = e.target.closest("[role=option]");
    if (o) { pickItem(SC.items[+o.dataset.i], scClose); return; }
    var a = e.target.closest("a[data-open], a[data-shot], [data-coffee]");
    if (!a) return;
    e.preventDefault();
    var anchor = scClose();
    if (a.dataset.coffee) openCoffee();
    else if (a.dataset.shot) { openWin("gambar", anchor); viewShot(+a.dataset.shot); }
    else openWin(a.dataset.open, anchor);
  });
  on($("#sc-all"), "click", function () { scBody.scrollTo({ top: $("#sc-allh").offsetTop - 2, behavior: still() ? "auto" : "smooth" }); });
  on($("#sc-gear"), "click", function () { var a = scClose(); openSettings(); if (a) WINS.pengaturan.opener = a; });
  on($("#sc-pow"), "click", function () {
    var pm = $("#sc-pm"), b = $("#sc-pow");
    pm.hidden = !pm.hidden;
    b.setAttribute("aria-expanded", pm.hidden ? "false" : "true");
    if (!pm.hidden) pm.querySelector("button").focus();
  });
  on($("#sc-pm"), "keydown", function (e) { if (e.key === "Escape") { e.stopPropagation(); $("#sc-pm").hidden = true; $("#sc-pow").setAttribute("aria-expanded", "false"); $("#sc-pow").focus(); } });
  on($("#sc-pm"), "click", function (e) {
    var b = e.target.closest("[data-p]");
    if (!b) return;
    scClose();
    if (b.dataset.p === "reload") location.reload();
    else sleepScreen();
  });
  // Sleep: dark screen until any input
  function sleepScreen() {
    var d = document.createElement("div");
    d.className = "sleep";
    d.tabIndex = -1;
    document.body.appendChild(d);
    void d.offsetWidth;
    d.classList.add("on");
    d.focus();
    function wake() { d.removeEventListener("pointerdown", wake); d.removeEventListener("keydown", wake); d.classList.remove("on"); setTimeout(function () { d.remove(); }, ms(300)); }
    setTimeout(function () { d.addEventListener("pointerdown", wake); d.addEventListener("keydown", wake); }, 400);
  }

  // Feature groups: vertical tabs
  var ftabs = $$("#fitur [role=tab]");
  function ftab(i, focus) {
    ftabs.forEach(function (b, k) { b.setAttribute("aria-selected", k === i ? "true" : "false"); b.tabIndex = k === i ? 0 : -1; $("#fp-" + k).hidden = k !== i; });
    $("#fitur .side-main").scrollTop = 0;
    if (focus) ftabs[i].focus();
  }
  ftabs.forEach(function (b, i) { on(b, "click", function () { ftab(i); }); });
  on($("#fitur .side-nav"), "keydown", function (e) {
    var i = ftabs.indexOf(document.activeElement);
    var n = { ArrowDown: i + 1, ArrowUp: i - 1, Home: 0, End: ftabs.length - 1 }[e.key];
    if (i < 0 || n === undefined) return;
    e.preventDefault();
    ftab((n + ftabs.length) % ftabs.length, true);
  });
  ftab(0);

  // Every [data-open] link outside the dock
  on(document, "click", function (e) {
    var a = e.target.closest("a[data-open]");
    if (!a || a.closest(".dock") || a.closest("#start-grid")) return;
    e.preventDefault();
    if (openOverlay) { var ov = openOverlay; ov.close(true); }
    openWin(a.dataset.open, a);
  });
  // Desktop icons: arrows move, Enter opens
  var icons = $$(".dico");
  on($("#icons"), "keydown", function (e) {
    var i = icons.indexOf(document.activeElement);
    if (i < 0) return;
    var rows = Math.max(1, Math.round(($("#icons").clientHeight + 2) / 94));
    var n = { ArrowDown: i + 1, ArrowUp: i - 1, ArrowRight: i + rows, ArrowLeft: i - rows, Home: 0, End: icons.length - 1 }[e.key];
    if (phone.matches) n = { ArrowRight: i + 1, ArrowLeft: i - 1, ArrowDown: i + 4, ArrowUp: i - 4, Home: 0, End: icons.length - 1 }[e.key];
    if (n === undefined || n < 0 || n >= icons.length) return;
    e.preventDefault();
    icons[n].focus();
  });

  // ---------- Clock and calendar ----------
  var DAYS = { id: ["Min", "Sen", "Sel", "Rab", "Kam", "Jum", "Sab"], en: ["Sun", "Mon", "Tue", "Wed", "Thu", "Fri", "Sat"] };
  var MONS = { id: ["Jan", "Feb", "Mar", "Apr", "Mei", "Jun", "Jul", "Agu", "Sep", "Okt", "Nov", "Des"], en: ["Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep", "Oct", "Nov", "Dec"] };
  var MONL = { id: ["Januari", "Februari", "Maret", "April", "Mei", "Juni", "Juli", "Agustus", "September", "Oktober", "November", "Desember"], en: ["January", "February", "March", "April", "May", "June", "July", "August", "September", "October", "November", "December"] };
  var clockT = 0;
  function hhmm(d) {
    if (X("clock.24") !== "14.30") return (d.getHours() % 12 || 12) + (lang === "en" ? ":" : ".") + pad(d.getMinutes()) + (d.getHours() < 12 ? " am" : " pm");
    return pad(d.getHours()) + (lang === "en" ? ":" : ".") + pad(d.getMinutes());
  }
  // Class card: countdown, then "until", as Overview.cs draws it
  function leftText(ms_) {
    var m = Math.floor(ms_ / 60000), en = lang === "en";
    if (m < 1) return "<1m";
    if (m < 60) return m + "m";
    if (m < 1440) return Math.floor(m / 60) + (en ? "h " : "j ") + (m % 60) + "m";
    return Math.floor(m / 1440) + (en ? "d" : "h");
  }
  function classPaint(d) {
    var start = new Date(d), end = new Date(d);
    start.setHours(15, 30, 0, 0); end.setHours(17, 10, 0, 0);
    if (d >= end) { start.setDate(start.getDate() + 1); end.setDate(end.getDate() + 1); }
    var run = d >= start;
    $(".js-cl-cap").textContent = t(run ? "ov.class.run" : "ov.class");
    $(".js-cl-v").textContent = run ? f2(t("ov.until"), hhmm(end)) : leftText(start - d);
    $(".js-cl-ex").textContent = f2(t("ov.exam"), 5);
  }
  function tick() {
    var d = new Date();
    var time = hhmm(d);
    $("#tb-time").textContent = time;
    $("#tb-date").textContent = DAYS[lang][d.getDay()] + " " + d.getDate() + " " + MONS[lang][d.getMonth()];
    if (typeof barFit === "function") barFit();
    idleRender();
    classPaint(d);
    $(".tb-clock").setAttribute("aria-label", (lang === "en" ? "Notifications and calendar, " : "Notifikasi dan kalender, ") + time);
    clearTimeout(clockT);
    clockT = setTimeout(tick, 60000 - d.getSeconds() * 1000 - d.getMilliseconds() + 30);
  }
  hooks.push(tick);
  var DAYL = { id: ["Minggu", "Senin", "Selasa", "Rabu", "Kamis", "Jumat", "Sabtu"], en: ["Sunday", "Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday"] };
  var calView = new Date(); calView.setDate(1);
  // Month grid, six rows, week starts Sunday (DockCal.cs)
  function calFill() {
    var y = calView.getFullYear(), m = calView.getMonth(), now = new Date();
    $("#cal-d").textContent = DAYL[lang][now.getDay()] + ", " + now.getDate() + " " + MONL[lang][now.getMonth()];
    var away = y !== now.getFullYear() || m !== now.getMonth();
    var mb = $("#cal-m");
    mb.textContent = MONL[lang][m] + " " + y;
    mb.classList.toggle("away", away);
    mb.disabled = !away;
    var first = new Date(y, m, 1).getDay();
    var days = new Date(y, m + 1, 0).getDate();
    var prevDays = new Date(y, m, 0).getDate();
    var h = "<thead><tr>";
    for (var i = 0; i < 7; i++) h += '<th scope="col">' + DAYS[lang][i] + "</th>";
    h += "</tr></thead><tbody>";
    for (var c = 0; c < 42; c++) {
      if (c % 7 === 0) h += "<tr>";
      var dn = c - first + 1, cls = "", txt;
      if (dn < 1) { cls = "out"; txt = prevDays + dn; }
      else if (dn > days) { cls = "out"; txt = dn - days; }
      else { txt = dn; if (!away && dn === now.getDate()) cls = "today"; }
      h += '<td class="' + cls + '"' + (cls === "today" ? ' aria-current="date"' : "") + "><span>" + txt + "</span></td>";
      if (c % 7 === 6) h += "</tr>";
    }
    $("#cal-t").innerHTML = h + "</tbody>";
  }
  hooks.push(calFill);
  on($("#cal-prev"), "click", function () { calView.setMonth(calView.getMonth() - 1); calFill(); });
  on($("#cal-next"), "click", function () { calView.setMonth(calView.getMonth() + 1); calFill(); });
  on($("#cal-m"), "click", function () { calView = new Date(); calView.setDate(1); calFill(); });
  on($("#cal-t"), "wheel", function (e) { e.preventDefault(); calView.setMonth(calView.getMonth() + (e.deltaY > 0 ? 1 : -1)); calFill(); }, { passive: false });
  CARDS["c-cal"].before = function () { calView = new Date(); calView.setDate(1); calFill(); notesFill(); calFoot(); };

  // Footer: quiet and focus length
  var FK = 30;
  function calFoot() {
    $("#fk-n").textContent = f2(t("u.mins"), FK);
    var run = TM.running && TM.kind === "fokus";
    var b = $("#cal-focus");
    b.textContent = t(run ? "fk.stop" : "a.timer");
    b.setAttribute("aria-pressed", run ? "true" : "false");
    $("#cal-quiet").setAttribute("aria-pressed", S.quiet ? "true" : "false");
  }
  hooks.push(calFoot);
  on($("#fk-less"), "click", function () { FK = Math.max(5, FK - (FK > 60 ? 15 : 5)); calFoot(); });
  on($("#fk-more"), "click", function () { FK = Math.min(240, FK + (FK >= 60 ? 15 : 5)); calFoot(); });
  on($("#cal-focus"), "click", function () { if (TM.running && TM.kind === "fokus") tmStop(); else tmStart("fokus", FK * 60, t("a.timer")); calFoot(); });
  on($("#cal-quiet"), "click", function () { setX("dnd", !S.quiet); calFoot(); });
  on($("#cal-set"), "click", function () { toastInfo(t("st.app"), "E946"); });
  on($("#notes-set"), "click", function () { toastInfo(t("st.app"), "E946"); });

  // Notifications collected from the island
  var NOTES = [{ kind: "msg", title: function () { return t("msg.from2"); }, text: function () { return t("msg.text2"); }, at: new Date(Date.now() - 720000), brand: "tg" }];
  var NGLYPH = { agent: "E756", timer: "E916", rem: "EA8F" };
  function noteAdd(kind, title, text) { NOTES.unshift({ kind: kind, title: title, text: text, at: new Date(), brand: "wa" }); NOTES = NOTES.slice(0, 12); notesFill(); }
  function val_(v) { return typeof v === "function" ? v() : v; }
  function notesFill() {
    var ul = $("#notes");
    ul.innerHTML = "";
    NOTES.slice(0, 4).forEach(function (n, i) {
      var li = document.createElement("li"), title = val_(n.title);
      var av = n.kind === "msg" ? '<span class="nb ' + n.brand + '" aria-hidden="true"><b>' + esc(title.charAt(0)) + "</b></span>" : '<span class="nd" aria-hidden="true">' + (html.classList.contains("noglyph") ? "" : '<i class="gl">&#x' + (NGLYPH[n.kind] || "EA8F") + ";</i>") + "</span>";
      li.innerHTML = av + '<span class="nt"><b>' + esc(title) + "</b><span>" + esc(val_(n.text)) + '</span></span><span class="ago">' + esc(ago(n.at)) + '</span><button type="button" aria-label="' + esc(t("cal.del") + ": " + title) + '"><svg class="ic"><use href="#i-x"/></svg></button>';
      on(li.querySelector("button"), "click", function () {
        NOTES.splice(i, 1); notesFill();
        var b = $("#notes button") || $("#notes-clear"); if (b && b.offsetParent) b.focus(); else $("#cal-prev").focus();
      });
      ul.appendChild(li);
    });
    $("#notes-empty").hidden = NOTES.length > 0;
    $("#notes-clear").hidden = NOTES.length === 0;
  }
  hooks.push(notesFill);
  on($("#notes-clear"), "click", function () { NOTES = []; notesFill(); $("#cal-prev").focus(); });

  // ---------- Clipboard history and the shelf ----------
  var skipCopy = false;
  var CLIPS = [
    { text: "Rapat kelompok Kamis 13.00 di R.204", pin: true, at: Date.now() - 3600e3 },
    { text: "https://odlaver.github.io/tepi/", pin: false, at: Date.now() - 1500e3 },
    { text: "laporan-praktikum-final.pdf", pin: false, at: Date.now() - 900e3 },
    { text: "15% dari 240.000 = 36.000", pin: false, at: Date.now() - 300e3 }
  ];
  function rakOpen() { return I.panel && pIdx === 4; }
  function clipAdd(text) {
    text = String(text || "").trim();
    if (!text || text.length > 4000) return;
    var i = CLIPS.map(function (c) { return c.text; }).indexOf(text);
    var pin = false;
    if (i >= 0) { pin = CLIPS[i].pin; CLIPS.splice(i, 1); }
    CLIPS.unshift({ text: text, pin: pin, at: Date.now() });
    var pins = CLIPS.filter(function (c) { return c.pin; }), rest = CLIPS.filter(function (c) { return !c.pin; });
    CLIPS = pins.slice(0, 20).concat(rest).slice(0, 25);
    if (rakOpen()) clipFill();
    rakCard();
  }
  function clipView() {
    var q = ($("#clip-q").value || "").trim().toLowerCase();
    var list = CLIPS.filter(function (c) { return !q || c.text.toLowerCase().indexOf(q) >= 0; });
    return list.filter(function (c) { return c.pin; }).concat(list.filter(function (c) { return !c.pin; }));
  }
  function ago(at) {
    var m = Math.round((Date.now() - at) / 60000);
    if (m < 1) return t("u.now");
    return m < 60 ? f2(t("u.ago.m"), m) : f2(t("u.ago.h"), Math.round(m / 60));
  }
  function clipFill() {
    var ol = $("#clips");
    var list = clipView();
    ol.innerHTML = "";
    list.forEach(function (c, i) {
      var li = document.createElement("li");
      li.innerHTML = '<span class="th" aria-hidden="true">' + (html.classList.contains("noglyph") ? "Aa" : '<i class="gl">&#xE8C8;</i>') + '</span><span class="nt"><b>' + esc(c.text) + "</b><span>" + esc(f2(t("clip.chars"), c.text.length) + " · " + ago(c.at)) + '</span></span><span class="num" aria-hidden="true">' + (i < 9 ? i + 1 : "") + "</span>" +
        '<button type="button" class="pin" aria-pressed="' + c.pin + '" aria-label="' + esc(t("clip.pin")) + '"><svg class="ic"><use href="#i-pin"/></svg></button>';
      li.setAttribute("title", t("clip.copy"));
      on(li, "click", function (e) { if (e.target.closest(".pin")) return; copyText(c.text); clipFill(); });
      on(li.querySelector(".pin"), "click", function () { c.pin = !c.pin; clipFill(); var b = $$("#clips .pin")[clipView().indexOf(c)]; if (b) b.focus(); });
      ol.appendChild(li);
    });
    var empty = $("#clips-empty");
    empty.hidden = list.length > 0;
    empty.textContent = t("clip.none");
    var n = $("#clip-n");
    if (n) n.textContent = list.length ? String(list.length) : "";
  }
  hooks.push(function () { if (rakOpen()) clipFill(); });
  on($("#clip-q"), "input", clipFill);
  on($("#clips"), "keydown", function (e) {
    if (!/^[1-9]$/.test(e.key) || e.target.closest("input")) return;
    var c = clipView()[+e.key - 1];
    if (c) { e.preventDefault(); copyText(c.text); clipFill(); }
  });
  on($("#clip-q"), "keydown", function (e) {
    if (/^[1-9]$/.test(e.key) && e.altKey) { var c = clipView()[+e.key - 1]; if (c) { e.preventDefault(); copyText(c.text); } }
  });
  on(document, "copy", function () {
    if (skipCopy) return;
    var s = String(window.getSelection ? window.getSelection() : "");
    if (s.trim()) setTimeout(function () { clipAdd(s); toastCopied(); }, 0);
  });
  // Berkas first, Clipboard second (Shelf.cs)
  var rakTabs = [$("#rt-1"), $("#rt-0")];
  function rakTab(i, focus) {
    rakTabs.forEach(function (b, k) { b.setAttribute("aria-selected", k === i ? "true" : "false"); b.tabIndex = k === i ? 0 : -1; });
    $("#rp-1").hidden = i !== 0;
    $("#rp-0").hidden = i !== 1;
    $(".rseg").classList.toggle("r1", i === 1);
    if (i === 1) clipFill(); else filesFill();
    if (I.panel) setPanelSize();
    if (focus) rakTabs[i].focus();
  }
  rakTabs.forEach(function (b, i) { on(b, "click", function () { rakTab(i); }); });
  on($(".rseg"), "keydown", function (e) {
    var d = { ArrowRight: 1, ArrowLeft: -1 }[e.key];
    if (!d) return;
    e.preventDefault();
    e.stopPropagation();
    var i = rakTabs.indexOf(document.activeElement);
    rakTab((i + d + 2) % 2, true);
  });
  function rakShow(sub) { ptab(4); rakTab(sub || 0); if (!I.panel) panelOpen("click"); }
  var FILES = [{ name: "jadwal-uts.png", size: 248000 }, { name: "laporan-praktikum-final.pdf", size: 1820000 }];
  function sizeTxt(b) { return b > 1e6 ? fmt(b / 1048576, 1) + " MB" : fmt(Math.max(1, Math.round(b / 1024)), 0) + " KB"; }
  function filesFill() {
    var ul = $("#files");
    ul.innerHTML = "";
    FILES.forEach(function (f, i) {
      var li = document.createElement("li");
      li.innerHTML = '<svg class="ic"><use href="#i-doc"/></svg><span>' + esc(f.name) + "</span><small>" + sizeTxt(f.size) + '</small><button type="button" class="r30" aria-label="' + esc(t("rak.out") + ": " + f.name) + '"><svg class="ic"><use href="#i-x"/></svg></button>';
      on(li.querySelector("button"), "click", function () { FILES.splice(i, 1); filesFill(); badge(); var b = $("#files button"); if (b) b.focus(); else rakTabs[0].focus(); if (I.panel) setPanelSize(); });
      ul.appendChild(li);
    });
  }
  // Ringkasan order follows HomeRank in Overview.cs; a lone card widens
  var HOME = ["agents", "timer", "class", "messages", "shelf"];
  function homeOrder() {
    var busy = (AG && AG.busy) || (I && I.ask);
    var rank = { timer: 1, agents: busy ? 1 : 3 }, shown = [];
    HOME.forEach(function (k, i) {
      var c = $('.ov [data-card="' + k + '"]');
      c.hidden = k === "shelf" && !FILES.length;
      c.classList.remove("lone");
      c.style.order = (rank[k] === undefined ? 2 : rank[k]) * 10 + i;
      if (!c.hidden) shown.push(c);
    });
    shown.sort(function (a, b) { return a.style.order - b.style.order; });
    if (shown.length % 2) shown[shown.length - 1].classList.add("lone");
  }
  function rakCard() {
    $(".js-rak-cap").textContent = FILES.length ? f2(t("rak.n"), FILES.length) : t("ff.shelf");
    $(".js-rak-last").textContent = FILES.length ? FILES[0].name : CLIPS.length ? CLIPS[0].text : "";
    homeOrder();
  }
  hooks.push(rakCard);
  function badge() { var b = $("#rak-n"); b.hidden = FILES.length === 0; b.textContent = FILES.length; rakCard(); }
  function addFiles(list) {
    Array.prototype.forEach.call(list || [], function (f) { FILES.unshift({ name: f.name, size: f.size }); });
    FILES = FILES.slice(0, 20);
    filesFill(); badge();
    if (I.panel) setPanelSize();
  }
  on($("#rak-file"), "change", function (e) { addFiles(e.target.files); e.target.value = ""; });
  [$("#drop"), $('.dk[data-panel="rak"]')].forEach(function (z) {
    if (!z) return;
    on(z, "dragover", function (e) { if (e.dataTransfer && Array.prototype.indexOf.call(e.dataTransfer.types, "Files") >= 0) { e.preventDefault(); $("#drop").classList.add("over"); } });
    on(z, "dragleave", function () { $("#drop").classList.remove("over"); });
    on(z, "drop", function (e) { e.preventDefault(); $("#drop").classList.remove("over"); addFiles(e.dataTransfer.files); if (z.classList.contains("dk")) rakShow(0); });
  });
  on($('.dk[data-panel="rak"]'), "click", function () { if (I.panel && pIdx === 4) panelClose(); else rakShow(0); });
  badge();

  // Films show only once their file exists
  if (window.IntersectionObserver) [["#film", "film-gabungan-268"], ["#film-a", "film-android-263"]].forEach(function (pair) {
    var film = $(pair[0]), file = "assets/img/" + pair[1];
    if (!film) return;
    var seen = new IntersectionObserver(function (es) {
      if (!es.some(function (e) { return e.isIntersecting; })) return;
      seen.disconnect();
      fetch(file + ".mp4", { method: "HEAD" }).then(function (r) {
        if (!r.ok) return;
        var v = film.querySelector("video");
        v.poster = file + ".webp";
        v.src = file + ".mp4";
        film.hidden = false;
      }).catch(function () { });
    });
    seen.observe(film.parentNode);
  });

  // ---------- Screenshots folder ----------
  var shotImgs = $$("#shots img");
  function foFill() {
    var ul = $("#fo");
    ul.innerHTML = "";
    shotImgs.forEach(function (img, i) {
      var li = document.createElement("li");
      var cap = img.closest("figure").querySelector("figcaption");
      li.innerHTML = '<button type="button"><img src="' + img.getAttribute("src") + '" alt="" loading="lazy" decoding="async"><span>' + esc(cap ? cap.textContent : "") + "</span></button>";
      on(li.firstChild, "click", function () { var a = CARDS["c-folder"].anchor; CARDS["c-folder"].close(true); openWin("gambar", a); viewShot(i); });
      ul.appendChild(li);
    });
  }
  CARDS["c-folder"].before = foFill;
  var foRadios = $$("#c-folder [role=radio]");
  foRadios.forEach(function (b) {
    on(b, "click", function () { foRadios.forEach(function (x) { x.setAttribute("aria-checked", x === b ? "true" : "false"); x.tabIndex = x === b ? 0 : -1; }); $("#fo").dataset.view = b.dataset.fv; });
  });
  on($("#c-folder .seg"), "keydown", function (e) {
    var d = { ArrowRight: 1, ArrowLeft: -1 }[e.key];
    if (!d) return;
    e.preventDefault();
    var i = foRadios.indexOf(document.activeElement), n = foRadios[(i + d + 2) % 2];
    n.click(); n.focus();
  });
  var shotsWired = false;
  function shotsReady() {
    if (shotsWired) return;
    shotsWired = true;
    shotImgs.forEach(function (img, i) {
      var b = document.createElement("button");
      b.type = "button";
      img.parentNode.insertBefore(b, img);
      b.appendChild(img);
      on(b, "click", function () { viewShot(i); });
    });
  }
  function viewShot(i) {
    shotsReady();
    var body = $("#gambar .win-body");
    var old = $(".viewer", body);
    if (old) old.remove();
    var img = shotImgs[i], cap = img.closest("figure").querySelector("figcaption");
    var v = document.createElement("div");
    v.className = "viewer";
    v.innerHTML = '<img src="' + img.getAttribute("src") + '" alt="' + esc(img.alt) + '"><p class="note">' + esc(cap ? cap.textContent : "") + "</p>";
    body.insertBefore(v, body.firstChild);
    body.scrollTop = 0;
  }

  // ---------- Search capsule ----------
  var cap = $("#capsule"), capQ = $("#cap-q"), capList = $("#cap-list"), capFoot = $("#cap-foot");
  var CAP = { open: false, items: [], sel: 0, anchor: null, t: 0, f: 0 };
  var capSelf = { el: cap, close: function (silent) { capClose(silent); } };
  var winText = {};
  function wtext(id) { if (!winText[id + lang]) winText[id + lang] = WINS[id].el.textContent.replace(/\s+/g, " ").toLowerCase(); return winText[id + lang]; }
  // Settings rows come from the settings data
  var CMDS = [
    { k: "cmd.dark", w: ["gelap", "dark"], act: function () { setTheme("dark"); } },
    { k: "cmd.light", w: ["terang", "light"], act: function () { setTheme("light"); } },
    { k: "cmd.bening", w: ["bening", "clear"], act: function () { setBening("bening"); } },
    { k: "cmd.seimbang", w: ["seimbang", "balanced"], act: function () { setBening("seimbang"); } },
    { k: "cmd.pekat", w: ["pekat", "dense"], act: function () { setBening("pekat"); } },
    { k: "cmd.en", w: ["english", "inggris", "indonesia", "bahasa", "language"], act: function () { applyLang(lang === "en" ? "id" : "en"); } },
    { k: "cmd.tile", w: ["tata", "tile", "arrange", "jendela"], act: tileAll },
    { k: "cmd.clip", w: ["clipboard", "rak", "shelf", "salin"], act: function () { rakShow(1); } }
  ];
  hooks.push(function () { EN["cmd.en"] = "Switch to Indonesian"; ID["cmd.en"] = "Ganti ke bahasa Inggris"; });

  // Numbers in Indonesian or English style
  function num(s) {
    s = s.trim();
    if (lang === "en") return parseFloat(s.replace(/,/g, ""));
    if (/^\d{1,3}(\.\d{3})+(,\d+)?$/.test(s)) s = s.replace(/\./g, "");
    return parseFloat(s.replace(",", "."));
  }
  // Tiny parser, no eval
  function calc(src) {
    var s = src.toLowerCase().replace(/×|x(?=\s*[\d(])/g, "*").replace(/÷|:/g, "/").replace(/\s+/g, "");
    if (!/\d/.test(s) || !/[-+*/^%()]/.test(s)) return null;
    var toks = [], m, re = /(\d[\d.,]*)|([-+*/^%()])/g, last = 0;
    while ((m = re.exec(s))) { if (m.index !== last) return null; last = re.lastIndex; toks.push(m[1] ? { n: num(m[1]) } : { o: m[2] }); }
    if (last !== s.length) return null;
    var i = 0;
    function peek() { return toks[i]; }
    function expr() { var v = term(); while (peek() && (peek().o === "+" || peek().o === "-")) { var o = toks[i++].o; var r = term(); v = o === "+" ? v + r : v - r; } return v; }
    function term() { var v = pow(); while (peek() && (peek().o === "*" || peek().o === "/")) { var o = toks[i++].o; var r = pow(); v = o === "*" ? v * r : v / r; } return v; }
    function pow() { var v = unary(); if (peek() && peek().o === "^") { i++; v = Math.pow(v, pow()); } return v; }
    function unary() { if (peek() && peek().o === "-") { i++; return -unary(); } return post(); }
    function post() { var v = atom(); while (peek() && peek().o === "%") { i++; v = v / 100; } return v; }
    function atom() {
      var tk = toks[i++];
      if (!tk) throw 0;
      if (tk.n !== undefined) return tk.n;
      if (tk.o === "(") { var v = expr(); if (!peek() || peek().o !== ")") throw 0; i++; return v; }
      throw 0;
    }
    try { var v = expr(); if (i !== toks.length || !isFinite(v)) return null; return v; } catch (e) { return null; }
  }
  var UNITS = {
    mm: ["l", 0.001], cm: ["l", 0.01], m: ["l", 1], km: ["l", 1000], inci: ["l", 0.0254], inch: ["l", 0.0254], in: ["l", 0.0254], ft: ["l", 0.3048], kaki: ["l", 0.3048], feet: ["l", 0.3048], yd: ["l", 0.9144], mil: ["l", 1609.344], mi: ["l", 1609.344], mile: ["l", 1609.344], miles: ["l", 1609.344],
    mg: ["w", 0.001], g: ["w", 1], gram: ["w", 1], kg: ["w", 1000], ons: ["w", 100], oz: ["w", 28.349523], lb: ["w", 453.59237], lbs: ["w", 453.59237], pon: ["w", 453.59237],
    ml: ["v", 0.001], l: ["v", 1], liter: ["v", 1], gal: ["v", 3.785411784],
    b: ["d", 1], byte: ["d", 1], kb: ["d", 1024], mb: ["d", 1048576], gb: ["d", 1073741824], tb: ["d", 1099511627776],
    detik: ["t", 1], s: ["t", 1], sec: ["t", 1], menit: ["t", 60], min: ["t", 60], jam: ["t", 3600], h: ["t", 3600], hour: ["t", 3600], hours: ["t", 3600], hari: ["t", 86400], day: ["t", 86400], days: ["t", 86400],
    "km/jam": ["s", 1 / 3.6], "km/h": ["s", 1 / 3.6], kmh: ["s", 1 / 3.6], kph: ["s", 1 / 3.6], mph: ["s", 0.44704], "m/s": ["s", 1], "m/detik": ["s", 1], knot: ["s", 0.514444],
    c: ["T"], f: ["T"], k: ["T"]
  };
  function convert(src) {
    var m = /^\s*(-?[\d.,]+)\s*([a-z°/]+)\s+(?:ke|to|in|jadi)\s+([a-z°/]+)\s*$/i.exec(src.toLowerCase());
    if (!m) return null;
    var v = num(m[1]), a = m[2].replace("°", ""), b = m[3].replace("°", "");
    var A = UNITS[a], B = UNITS[b];
    if (!A || !B || A[0] !== B[0] || isNaN(v)) return null;
    var out;
    if (A[0] === "T") {
      var c = a === "c" ? v : a === "f" ? (v - 32) * 5 / 9 : v - 273.15;
      out = b === "c" ? c : b === "f" ? c * 9 / 5 + 32 : c + 273.15;
    } else out = v * A[1] / B[1];
    return { v: out, unit: b.toUpperCase() === b ? b : b, from: fmt(v) + " " + a };
  }
  function percentOf(src) {
    var m = /^\s*([\d.,]+)\s*%\s*(?:dari|of)\s*([\d.,]+)\s*$/i.exec(src);
    if (!m) return null;
    return num(m[1]) / 100 * num(m[2]);
  }
  // Sections in the app's order: Perintah, Aplikasi, Clipboard, Berkas, Pengaturan Tepi
  // AppMatch.cs scores, without typos
  var KW = {
    tentang: ["tepi", "about", "tentang", "island"], baru: ["baru", "new", "rilis", "release"], fitur: ["fitur", "features"],
    performa: ["performa", "performance", "cpu", "ram"], privasi: ["privasi", "privacy", "keamanan", "security"], android: ["android", "hp", "phone", "apk"],
    gambar: ["gambar", "screenshot", "tangkapan", "pictures"], pengaturan: ["pengaturan", "settings", "setelan", "dock"], unduh: ["unduh", "download", "exe"],
    tampilan: ["tampilan", "looks", "tema", "theme", "notch", "island", "bentuk", "shape", "material", "bening", "clarity", "coba", "try"],
    kopi: ["traktir", "kopi", "coffee", "qris", "support", "dukung", "donasi", "donate"]
  };
  function mscore(name, ql, kw) {
    var n = String(name).toLowerCase();
    if (!ql || !n) return 0;
    if (n === ql) return 1000;
    if (n.indexOf(ql) === 0) return 900 - Math.min(40, n.length - ql.length);
    kw = kw || [];
    var ini = n.split(/[^a-z0-9\u00c0-\u024f]+/).map(function (w) { return w.charAt(0); }).join("");
    if (ql.length > 1 && ini.indexOf(ql) === 0) return 850;
    if (kw.indexOf(ql) >= 0) return 840;
    if ((" " + n).indexOf(" " + ql) >= 0) return 760;
    if (kw.some(function (w) { return w.indexOf(ql) === 0; })) return 740;
    return n.indexOf(ql) >= 0 ? 600 : 0;
  }
  function bySc(a, b) { return b.s - a.s || (a.title < b.title ? -1 : 1); }
  // Sections and order as CariKapsul.cs
  function capItems(q, f) {
    var out = [], ql = q.trim().toLowerCase(), D = window.TepiSetelan;
    if (!ql && !f) return out;
    function L(p) { return p ? (lang === "en" && p[1] ? p[1] : p[0]) : ""; }
    var apps = START.map(function (id) { return { sec: "cap.app", id: id, title: titleOf(id), tile: appTile(id), s: ql ? mscore(titleOf(id), ql, KW[id]) : 1 }; })
      .concat([{ sec: "cap.app", title: t("kopi.s"), tile: coffeeTile(), s: ql ? mscore(t("kopi.s"), ql, KW.kopi) : 1, run: openCoffee }])
      .concat([{ sec: "cap.app", title: "Instagram", tile: $(".dico.js-ig .t-ig").outerHTML.replace(/<b.*<\/b>/, ""), s: ql ? mscore("Instagram", ql, "ig tepi.app") : 1, run: function () { igSeen(); window.open("https://www.instagram.com/tepi.app/", "_blank", "noopener"); } }])
      .filter(function (a) { return a.s > 0; }).sort(bySc);
    var files = shotImgs.map(function (img, i) {
      var cp = img.closest("figure").querySelector("figcaption").textContent;
      return { sec: "cap.file", title: cp, sub: t("cap.shotdir"), thumb: img.getAttribute("src"), s: ql ? mscore(cp, ql) - 120 + 30 : 1, run: function () { openWin("gambar", CAP.anchor); viewShot(i); } };
    }).filter(function (a) { return ql ? a.s > -120 + 30 && mscore(a.title, ql) > 0 : true; }).sort(bySc);
    var pages = [], rows = [];
    if (D) Object.keys(D.pages).forEach(function (id) {
      var p = D.pages[id];
      if (/^(beban|sehat|siap)$/.test(id)) return;
      var where = p.up ? L(D.pages[p.up].t) + " › " + L(p.t) : L(p.t);
      if (!p.up) { var ps = ql ? mscore(L(p.t), ql) - 20 : 1; if (ps > 0) pages.push({ sec: "cap.set", title: L(p.t), sub: "Tepi", glyph: p.g, s: ps, run: function () { openSettings(id); } }); }
      p.gr.forEach(function (g) {
        g.r.forEach(function (r) {
          if (!r.t || r.c === false || r.y === "tn" || /\{\d\}/.test(r.t[0])) return;
          var rs = ql ? mscore(L(r.t), ql) : 1;
          if (rs >= 550) rows.push({ sec: "cap.rows", title: L(r.t), sub: t("ico.set") + " › " + where, glyph: r.g || p.g, s: rs, run: function () { openSettings(id); } });
        });
      });
    });
    pages.sort(bySc); rows.sort(bySc);
    var feats = [], G = window.TepiPanduan;
    if (G && ql.length > 1) G.bab.forEach(function (b) {
      b.f.forEach(function (x) {
        var fs = mscore(L(x[0]), ql);
        if (fs >= 550) feats.push({ sec: "cap.feat", title: L(x[0]), sub: t("cap.guide") + " · " + L(x[1]).split(". ")[0].replace(/\.$/, ""), glyph: "E736", s: fs, run: function () { openSettings("panduan-" + b.id); } });
      });
    });
    feats.sort(bySc);
    if (f === 1) return apps.slice(0, 60);
    if (f === 2) return files.slice(0, 30);
    if (f === 3) return feats.concat(pages, rows).slice(0, 99);
    // Perintah: one row
    var cmd = null;
    var p = percentOf(q), cv = convert(q), c = p === null && !cv ? calc(q) : null, ans = p !== null ? p : c;
    if (ans !== null && ans !== undefined && !isNaN(ans)) cmd = { ans: "= " + fmt(ans), copy: fmt(ans), sub: t("cap.enter2") };
    else if (cv) cmd = { ans: "= " + fmt(cv.v) + " " + cv.unit, copy: fmt(cv.v), sub: t("cap.enter2") };
    else if (ql.length > 1) CMDS.some(function (m) { if (m.w.some(function (w) { return w.indexOf(ql) === 0 || ql.indexOf(w) === 0; }) || t(m.k).toLowerCase().indexOf(ql) >= 0) { cmd = { title: t(m.k), sub: t("cap.run"), run: m.act }; return true; } });
    if (cmd) { cmd.sec = "cap.cmd"; cmd.glyph = cmd.ans ? "E8EF" : "E756"; cmd.big = true; }
    // Terbaik: strongest first entry, apps win ties
    var best = null, from = null;
    [apps, pages, files].forEach(function (l) { if (l[0] && l[0].s >= 460 && (!best || l[0].s > best.s)) { best = l[0]; from = l; } });
    if (best) {
      from.shift();
      best = Object.assign({}, best, { sec: "cap.best", big: true, sub: from === apps ? t("cap.app") : best.sub });
    }
    var appWins = best && from === apps && best.s >= 860;
    if (appWins) out.push(best);
    if (cmd) out.push(cmd);
    if (best && !appWins) out.push(best);
    out = out.concat(apps.slice(0, 6), feats.slice(0, 3));
    START.forEach(function (id) { if (WINS[id] && WINS[id].open && mscore(titleOf(id), ql, KW[id]) > 0 && out.filter(function (o) { return o.sec === "cap.wins"; }).length < 4) out.push({ sec: "cap.wins", id: id, title: titleOf(id), sub: "Tepi", tile: appTile(id) }); });
    if (ql.length > 1) CLIPS.filter(function (c) { return c.text.toLowerCase().indexOf(ql) >= 0; }).slice(0, 3).forEach(function (c) { out.push({ sec: "cap.clip", title: c.text, copy: c.text, sub: t("cap.enter"), glyph: "E8C8" }); });
    out = out.concat(files.slice(0, 5), pages.slice(0, 4), rows.slice(0, 4));
    out.push({ sec: "cap.web", title: q.trim(), sub: t("cap.webd"), glyph: "E774", run: function () { window.open("https://www.bing.com/search?q=" + encodeURIComponent(q.trim()), "_blank", "noopener"); } });
    return out;
  }
  function rowsHtml(items, sel, pre) {
    var h = [], sec = "", ng = html.classList.contains("noglyph");
    items.forEach(function (it, i) {
      if (it.sec !== sec) { sec = it.sec; h.push('<li class="k" role="presentation">' + esc(t(sec)) + "</li>"); }
      var lead = it.glyph ? '<span class="tile t-fill">' + (ng ? "" : '<i class="gl">&#x' + it.glyph + ";</i>") + "</span>"
        : it.thumb ? '<img class="thumb" src="' + it.thumb + '" alt="" loading="lazy" decoding="async">' : it.tile || "";
      var body = lead + '<span class="o-t"><b>' + esc(it.ans !== undefined ? it.ans : it.title) + "</b>" + (it.sub ? "<span>" + esc(it.sub) + "</span>" : "") + "</span>";
      h.push('<li role="option" id="' + pre + i + '"' + (it.big ? ' class="hit"' : "") + ' aria-selected="' + (i === sel) + '" data-i="' + i + '">' + body + "</li>");
    });
    return h;
  }
  // Replace only rows whose markup changed
  function patchRows(ul, rows) {
    var old = ul._rows || [], kids = ul.children, tpl = document.createElement("template");
    for (var i = 0; i < rows.length; i++) {
      if (old[i] === rows[i] && kids[i]) continue;
      tpl.innerHTML = rows[i];
      if (kids[i]) ul.replaceChild(tpl.content.firstChild, kids[i]); else ul.appendChild(tpl.content.firstChild);
    }
    while (kids.length > rows.length) ul.removeChild(ul.lastChild);
    ul._rows = rows;
  }
  function pickItem(it, done) {
    if (!it) return false;
    if (it.copy !== undefined) { copyText(it.copy, true); speak(t("cap.copied")); toastCopied(); return true; }
    var a = done();
    if (it.id) openWin(it.id, a || CAP.anchor);
    else if (it.run) it.run();
    return false;
  }
  function capRender(now) {
    cancelAnimationFrame(CAP.qraf); CAP.qraf = 0;
    var q = capQ.value;
    CAP.items = capItems(q, CAP.f);
    CAP.sel = Math.min(CAP.sel, Math.max(0, CAP.items.length - 1));
    var typing = !!(q.trim() || CAP.f);
    if (CAP.anim) { CAP.anim.cancel(); CAP.anim = null; }
    // Hold old height, measure next frame
    var oldH = CAP.open && !cap.hidden ? CAP.h || cap.offsetHeight : 0;
    cap.style.minHeight = oldH ? oldH + "px" : "";
    cap.style.clipPath = oldH ? "inset(0 0 calc(100% - " + oldH + "px) 0 round 20px)" : "";
    cap.classList.toggle("typing", typing);
    patchRows(capList, rowsHtml(CAP.items, CAP.sel, "co-"));
    capQ.setAttribute("aria-activedescendant", CAP.items.length ? "co-" + CAP.sel : "");
    capFoot.textContent = typing && !CAP.items.length ? f2(t("cap.none"), q.trim()) : "";
    $$("#cap-f [data-f]").forEach(function (b) { b.setAttribute("aria-checked", +b.dataset.f === CAP.f ? "true" : "false"); });
    cancelAnimationFrame(CAP.raf);
    if (now) { cap.style.clipPath = ""; capGlide(oldH, typing); return; }
    CAP.raf = requestAnimationFrame(function () { cap.style.clipPath = ""; capGlide(oldH, typing); });
  }
  // Pending query render, run before keys act
  function capFlush() { if (CAP.qraf) capRender(true); }
  // Height spring, response 0.22 (DockSheet.cs)
  var SPRING22 = window.CSS && CSS.supports && CSS.supports("transition-timing-function", "linear(0, 1)") ? "linear(0, 0.1125, 0.3165, 0.511, 0.6656, 0.7783, 0.8562, 0.9083, 0.9423, 0.9641, 0.9778, 0.9864, 0.9917, 0.995, 0.997, 0.9982, 1)" : "cubic-bezier(0.2, 0.9, 0.25, 1)";
  function capGlide(oldH, typing) {
    cap.style.minHeight = "";
    var newH = CAP.h = cap.offsetHeight;
    // Shrinks only by 32 or more
    if (oldH && typing && newH < oldH && oldH - newH < 32) { cap.style.minHeight = oldH + "px"; CAP.h = oldH; return; }
    var k = kNow();
    if (!oldH || !k || oldH === newH || !cap.animate) return;
    var top = Math.max(oldH, newH);
    if (newH < top) cap.style.minHeight = top + "px";
    var a = CAP.anim = cap.animate([{ clipPath: "inset(0 0 " + (top - oldH) + "px 0 round 20px)" }, { clipPath: "inset(0 0 " + (top - newH) + "px 0 round 20px)" }], { duration: 320 * k, easing: SPRING22 });
    a.onfinish = function () { if (CAP.anim !== a) return; cap.style.minHeight = ""; CAP.anim = null; };
  }
  function capPick(i) {
    if (pickItem(CAP.items[i], function () { capClose(true); return CAP.anchor; })) capFoot.textContent = t("cap.copied");
  }
  // Guide names for the capsule
  var gdLoad = null;
  function guideLoad() {
    if (window.TepiPanduan || gdLoad) return;
    gdLoad = stScript("assets/js/setelan-panduan.js?v=268").then(function () { if (CAP.open && capQ.value) capRender(); }, function () { gdLoad = null; });
  }
  // Warm search code before typing
  var capWarmed = false;
  function capWarm() {
    if (capWarmed || !window.TepiSetelan) return;
    capWarmed = true;
    rowsHtml(capItems("15% dari 2", 0), 0, "w-");
    rowsHtml(capItems("a", 0), 0, "w-");
  }
  function capOpen(anchor) {
    if (CAP.open) { capQ.focus(); return; }
    closeOverlays(capSelf);
    CAP.open = true;
    dataLoad().then(function () { warmLater(capWarm); }, function () { });
    guideLoad();
    stPrefetch();
    CAP.anchor = anchor || document.activeElement;
    clearTimeout(CAP.t);
    cap.hidden = false;
    capQ.value = "";
    CAP.sel = 0;
    CAP.f = 0;
    CAP.h = 0;
    cap.style.minHeight = "";
    capRender();
    openOverlay = capSelf;
    void cap.offsetWidth;
    cap.classList.add("on");
    capQ.focus({ preventScroll: true });
  }
  function capClose(silent) {
    if (!CAP.open) return;
    cancelAnimationFrame(CAP.qraf); CAP.qraf = 0;
    CAP.open = false;
    if (openOverlay === capSelf) openOverlay = null;
    cap.classList.remove("on");
    CAP.t = setTimeout(function () { cap.hidden = true; }, ms(150));
    if (!silent && CAP.anchor && document.contains(CAP.anchor)) CAP.anchor.focus({ preventScroll: true });
  }
  // Render next frame, keep typing light
  on(capQ, "input", function () { CAP.sel = 0; cancelAnimationFrame(CAP.qraf); CAP.qraf = requestAnimationFrame(function () { CAP.qraf = 0; capRender(true); }); });
  on(capQ, "keydown", function (e) {
    capFlush();
    if (e.key === "ArrowDown" || e.key === "ArrowUp") {
      e.preventDefault();
      if (!CAP.items.length) return;
      CAP.sel = (CAP.sel + (e.key === "ArrowDown" ? 1 : -1) + CAP.items.length) % CAP.items.length;
      capRender();
      var el = $("#co-" + CAP.sel); if (el) el.scrollIntoView({ block: "nearest" });
    } else if (e.key === "Enter") { e.preventDefault(); capPick(CAP.sel); }
    else if (e.key === "Tab") { if (!capQ.value.trim()) return; e.preventDefault(); CAP.f = (CAP.f + (e.shiftKey ? 3 : 1)) % 4; CAP.sel = 0; capRender(); }
    else if (e.key === "Escape") { e.preventDefault(); e.stopPropagation(); capClose(); }
  });
  on($("#cap-f"), "click", function (e) { var b = e.target.closest("[data-f]"); if (!b) return; CAP.f = +b.dataset.f; CAP.sel = 0; capRender(); capQ.focus({ preventScroll: true }); });
  on(capList, "click", function (e) { var o = e.target.closest("[role=option]"); if (o) capPick(+o.dataset.i); });
  on(cap, "focusout", function (e) { if (CAP.open && e.relatedTarget && !cap.contains(e.relatedTarget)) capClose(true); });
  $$("[data-capsule]").forEach(function (b) { on(b, "click", function () { capOpen(b); }); });
  hooks.push(function () { winText = {}; if (CAP.open) capRender(); });

  // ---------- Island ----------
  var isle = $("#isle"), glass = $("#isle-glass"), isx = $("#isle-sx"), isleBtn = $("#isle-btn"), actBox = $("#isle-act"), panel = $("#isle-panel"), live = $("#isle-live"), bub = $("#bub");
  var I = { view: "", w: 0, h: 0, r: 0, panel: false, via: null, dwell: 0, leave: 0, toast: null, ask: false, kb: false };
  var VIEWS = {};
  $$(".v", actBox).forEach(function (v) { VIEWS[v.dataset.v] = v; });
  var ctx2d = document.createElement("canvas").getContext("2d");
  function textW(s, font) { if (!ctx2d) return s.length * 7; ctx2d.font = font; return ctx2d.measureText(s).width; }
  function clampN(v, a, b) { return Math.max(a, Math.min(b, v)); }
  var FONT = '"Segoe UI Variable Text", "Segoe UI", system-ui, sans-serif', DFONT = '"Segoe UI Variable Display", "Segoe UI", system-ui, sans-serif';

  // Spring curves as CSS linear() easing (Island.cs springs)
  var EASE = {};
  function springEase(k, z) {
    var x = 0, v = 0, dt = 1 / 120, c = 2 * z * Math.sqrt(k), pts = [], t = 0;
    while (t < 2) {
      var a = -k * (x - 1) - c * v;
      v += a * dt; x += v * dt; t += dt;
      pts.push(x);
      if (t > 0.1 && Math.abs(x - 1) < 0.002 && Math.abs(v) < 0.02) break;
    }
    var step = Math.max(1, Math.round(pts.length / 40)), out = ["0"];
    for (var i = step - 1; i < pts.length; i += step) out.push(pts[i].toFixed(3));
    out.push("1");
    return { d: t, e: "linear(" + out.join(",") + ")", p: out.map(Number) };
  }
  // Value of a sampled curve at progress p
  function easeAt(pts, p) {
    var x = clampN(p, 0, 1) * (pts.length - 1), i = Math.floor(x);
    return i >= pts.length - 1 ? pts[pts.length - 1] : pts[i] + (pts[i + 1] - pts[i]) * (x - i);
  }
  var hasLinear = window.CSS && CSS.supports && CSS.supports("transition-timing-function", "linear(0, 1)");
  [[300, 0.75], [190, 0.75]].forEach(function (p) {
    var s = springEase(p[0], p[1]);
    EASE[p[0]] = hasLinear ? s : { d: s.d, e: "cubic-bezier(0.3, 1.12, 0.5, 1)", p: s.p };
  });
  function kNow() { return still() ? 0 : ({ tenang: 1.25, lincah: 0.8 }[html.getAttribute("data-feel")] || 1); }

  // Shape: width and height glide on separate springs
  // Current size comes from the curve, not layout
  function glideNow(m, now) { return m.from + (m.to - m.from) * easeAt(m.p, (now - m.t0) / m.d); }
  function morph(w, h, r) {
    var k = kNow();
    if (w === I.w && h === I.h && r === I.r) return;
    var now = performance.now();
    var ow = !I.w ? w : I.gx ? glideNow(I.gx, now) : I.w, oh = !I.h ? h : I.gy ? glideNow(I.gy, now) : I.h;
    var grow = w * h >= I.w * I.h;
    I.w = w; I.h = h; I.r = r;
    isle.style.setProperty("--iw", w + "px");
    isle.style.setProperty("--ih", h + "px");
    isle.style.setProperty("--ir", r + "px");
    isle.classList.toggle("tall", h > 60);
    if (I.ax) { I.ax.cancel(); I.ay.cancel(); I.ax = I.ay = I.gx = I.gy = null; }
    if (!k || !ow || !oh || (ow === w && oh === h)) return;
    var ew = EASE[grow ? 300 : 190], eh = EASE[grow ? 190 : 300], dx = ew.d * k * 1000, dy = eh.d * k * 1000;
    I.ax = isx.animate([{ transform: "scaleX(" + (ow / w).toFixed(4) + ")" }, { transform: "none" }], { duration: dx, easing: ew.e });
    I.ay = glass.animate([{ transform: "scaleY(" + (oh / h).toFixed(4) + ")" }, { transform: "none" }], { duration: dy, easing: eh.e });
    I.gx = { t0: now, d: dx, from: ow, to: w, p: ew.p };
    I.gy = { t0: now, d: dy, from: oh, to: h, p: eh.p };
  }
  function vw() { return window.innerWidth - 16; }
  function idleSize() {
    var face = X("idle.face") === "Jam";
    var w = face ? 112 : 96;
    [$("#slot-l"), $("#slot-r")].forEach(function (s) { if (s.textContent) w += Math.ceil(textW(s.textContent, "600 12px " + FONT) + 22.5); });
    return [w, 34, 17];
  }
  function sizeOf(v) {
    switch (v) {
      case "idle": return idleSize();
      case "notif": return [404, 66, 26];
      case "track": return [384, 80, 26];
      case "media": var s = song(); return [clampN(Math.ceil(textW(s.title, "600 14.5px " + FONT) + textW("  ·  " + s.artist, "14.5px " + FONT)) + 112, 236, 400), 38, 19];
      case "lyric": return [M.lw || 260, 38, 19];
      case "ask": return [452, 64 + 16 + 20 + 10 + 32 + 14, 30];
      case "fs": return [452, 136, 30];
      case "done": return [414, 70, 26];
      case "timer": return [196, 38, 19];
      case "agent": return [clampN(Math.ceil(40 + textW("situs-tepi", "600 13px " + FONT) + 8 + textW("Codex", "11px " + FONT) + 10 + textW($(".js-ag-msg").textContent, "12px " + FONT) + 10 + textW("5/5", "600 11.5px " + FONT) + 18), 180, 520), 38, 19];
      case "info": var t1 = VIEWS.info.querySelector(".i1").textContent, t2 = VIEWS.info.querySelector(".i2").textContent;
        return [clampN(Math.ceil(textW(t1, "600 13.5px " + FONT) + (t2 ? 9 + textW(t2, "12.5px " + FONT) : 0)) + 74, 160, 460), 42, 21];
      case "panel": return [panelW(), I.ph || 352, 30];
    }
    return [160, 34, 17];
  }
  function panelW() { return Math.min(vw(), clampN(+X("panel.width") || 560, 440, 640)); }

  // Which view the island wants (Island.cs DesiredView)
  function desired() {
    if (I.fs) return "fs";
    if (I.ask) return "ask";
    if (I.panel) return "panel";
    if (I.toast) return I.toast.v;
    if (AG.busy && !M.playing) return "agent";
    if (TM.running && !M.playing) return "timer";
    if (M.playing) return M.line >= 0 && !M.gap ? "lyric" : "media";
    return "idle";
  }
  function render() {
    var v = desired();
    var bubOn = (v === "media" || v === "lyric") && TM.running;
    bub.classList.toggle("on", bubOn && !phone.matches);
    if (v === I.view && v !== "info") { var sz0 = sizeOf(v); sz0[0] = Math.min(sz0[0], vw()); morph(sz0[0], sz0[1], sz0[2]); return; }
    var old = I.view;
    I.view = v;
    isle.className = isle.className.replace(/\bv-\w+/g, "").trim() + " v-" + v;
    isle.classList.toggle("paper", v === "ask" || v === "fs");
    isle.classList.toggle("is-panel", v === "panel");
    var sz = sizeOf(v);
    sz[0] = Math.min(sz[0], vw());
    morph(sz[0], sz[1], sz[2]);
    var k = kNow();
    if (old && VIEWS[old]) {
      var o = VIEWS[old];
      if (k) o.animate([{ opacity: 1, transform: "none" }, { opacity: 0, transform: "scale(0.92)" }], { duration: 140 * k, easing: "linear" }).onfinish = function () { if (I.view !== old) o.classList.remove("on"); };
      else o.classList.remove("on");
    }
    var n = VIEWS[v];
    if (n) {
      n.style.setProperty("--vw", sz[0] + "px");
      n.style.setProperty("--vh", sz[1] + "px");
      n.classList.add("on");
      if (k) n.animate([{ opacity: 0, transform: "scale(1.04)" }, { opacity: 1, transform: "none" }], { duration: 270 * k, delay: 50 * k, easing: "cubic-bezier(0.33, 1, 0.68, 1)", fill: "backwards" });
    }
    isleBtn.style.setProperty("--bw", sz[0] + "px");
    isleBtn.style.height = Math.min(sz[1], 42) + "px";
    actBox.setAttribute("aria-hidden", v === "ask" || v === "fs" ? "false" : "true");
  }

  // ---------- Full screen ----------
  var FS = { api: !!(document.documentElement.requestFullscreen && document.fullscreenEnabled !== false), back: null, flip: false };
  var fsView = VIEWS.fs, fsGo = $('[data-fs="go"]'), fsItem = $('[data-act="fs"]');
  function fsOn() { return !!document.fullscreenElement; }
  function fsToggle() {
    if (!FS.api) return;
    var p = fsOn() ? document.exitFullscreen() : document.documentElement.requestFullscreen({ navigationUI: "hide" });
    if (p && p.catch) p.catch(function () { });
  }
  // Desktop browsers only, once a session
  function fsAskable() {
    if (location.hash === "#kopi" || (qris && qris.open)) return false;
    if (!FS.api || fsOn() || phone.matches || !finePtr.matches || navigator.standalone) return false;
    if (window.matchMedia("(display-mode: standalone), (display-mode: fullscreen), (display-mode: minimal-ui), (display-mode: window-controls-overlay)").matches) return false;
    try { if (sessionStorage.getItem("tepi.fs")) return false; } catch (e) { }
    return true;
  }
  function fsAsk() {
    if (I.fs || I.ask || !fsAskable()) return;
    if (I.panel) panelClose(true);
    if (I.toast) { clearTimeout(I.toast.t); I.toast = null; }
    I.fs = true;
    FS.back = document.activeElement;
    render();
    // Focus once the island has grown
    setTimeout(function () { if (I.fs && (!document.activeElement || document.activeElement === document.body)) fsGo.focus({ preventScroll: true }); }, ms(320));
  }
  function fsDone(choice) {
    if (!I.fs) return;
    try { sessionStorage.setItem("tepi.fs", choice); } catch (e) { }
    var had = fsView.contains(document.activeElement);
    I.fs = false;
    render();
    if (had) { if (FS.back && FS.back !== document.body && document.contains(FS.back)) FS.back.focus({ preventScroll: true }); else document.activeElement.blur(); }
    if (choice !== "go") speak(t("fs.later.s"));
    demoSchedule(4000);
  }
  on(fsView, "click", function (e) {
    var b = e.target.closest("[data-fs]");
    if (!b) return;
    if (b.dataset.fs === "go") fsToggle();
    fsDone(b.dataset.fs);
  });
  // Arrows move between the two buttons
  on(fsView, "keydown", function (e) {
    if (e.key === "ArrowLeft" || e.key === "ArrowRight") { e.preventDefault(); (e.target === fsGo ? $('[data-fs="later"]') : fsGo).focus(); }
  });
  // Anywhere else counts as not now
  document.addEventListener("pointerdown", function (e) { if (I.fs && !fsView.contains(e.target)) fsDone("later"); }, true);
  function fsLabel() {
    if (!fsItem) return;
    var k = fsOn() ? "fs.exit" : "fs.enter";
    fsItem.setAttribute("data-i18n", k);
    fsItem.textContent = t(k);
  }
  hooks.push(fsLabel);
  if (!FS.api) $$(".fs-only").forEach(function (li) { li.hidden = true; });
  on(document, "fullscreenchange", function () {
    fsLabel();
    if (I.fs && fsOn()) fsDone("go");
    // Re-fit windows with a glide
    FS.flip = true;
    clearTimeout(rzT);
    rzT = setTimeout(onResize, 40);
  });

  // ---------- Coba tampilan: Settings rows, live ----------
  var LOOK = $("#tampilan");
  function lookVal(k) { return k === "dock" ? (X("dock") ? "1" : "0") : String(X(k)); }
  function lookPaint() {
    $$(".seg[data-k]", LOOK).forEach(function (g) {
      var v = lookVal(g.dataset.k), rs = $$("[role=radio]", g), any = false;
      // Clarity applies to Liquid only (setelan-data)
      var off = g.dataset.k === "glass.clarity" && X("material") !== "Liquid";
      rs.forEach(function (b) { var is = b.dataset.v === v; any = any || is; b.setAttribute("aria-checked", is ? "true" : "false"); b.tabIndex = is ? 0 : -1; b.disabled = off; });
      if (!any && rs[0]) rs[0].tabIndex = 0;
    });
  }
  function lookPut(g, b) { var k = g.dataset.k; setX(k, k === "dock" ? b.dataset.v === "1" : b.dataset.v); }
  $$(".seg[data-k]", LOOK).forEach(function (g) {
    on(g, "click", function (e) { var b = e.target.closest("[role=radio]"); if (b && !b.disabled) lookPut(g, b); });
    on(g, "keydown", function (e) {
      var d = { ArrowRight: 1, ArrowDown: 1, ArrowLeft: -1, ArrowUp: -1 }[e.key];
      if (!d) return;
      e.preventDefault();
      var rs = $$("[role=radio]", g), i = rs.indexOf(document.activeElement), n = rs[(i + d + rs.length) % rs.length];
      if (n.disabled) return;
      lookPut(g, n); n.focus();
    });
  });
  $$(".look-at", LOOK).forEach(function (a) {
    on(a, "click", function (e) { e.preventDefault(); openSettings(null, a.dataset.row); });
  });
  chg.push(lookPaint);
  lookPaint();

  // Placement (Place.cs)
  function islePlace() {
    // Notch only when "Menempel di tepi layar" is on
    var p = X("place"), docked = !!X("dock") && p === "Atas tengah";
    var x = "50%", y = docked ? 0 : 9;
    if (p === "Atas tengah") x = "calc(50% + " + (+X("position") || 0) / 100 * window.innerWidth / 2 + "px)";
    else if (p === "Pojok kiri atas") x = (+X("place.inset") + I.w / 2) + "px";
    else if (p === "Pojok kanan atas") x = "calc(100% - " + (+X("place.inset") + I.w / 2) + "px)";
    else { y = Math.round((+X("place.y") || 22) / 100 * window.innerHeight); x = p === "Sisi kiri" ? (10 + I.w / 2) + "px" : "calc(100% - " + (10 + I.w / 2) + "px)"; }
    if (phone.matches) { x = "50%"; y = docked ? 0 : 9; }
    isle.style.setProperty("--ix", x);
    isle.style.setProperty("--igap", y + "px");
    isle.classList.toggle("free", !docked);
  }

  // Eyes: gaze and blink (Eyes.cs)
  var eyes = $("#eyes"), gaze = eyes.querySelector(".gaze"), lids = $$(".e", eyes);
  var E = { x: -1, y: -1, raf: 0, blinkT: 0, sacT: 0 };
  function aimEyes() {
    E.raf = 0;
    if (I.view !== "idle" || !X("island.follow")) return;
    var r = eyes.getBoundingClientRect();
    var dx = E.x - (r.left + r.width / 2), dy = E.y - (r.top + r.height / 2);
    var far = Math.hypot(dx, dy) > 700;
    var tx = far ? 0 : 3 * dx / (Math.abs(dx) + 80), ty = far ? 0 : 1.5 * dy / (Math.abs(dy) + 50);
    gaze.style.transform = "translate(" + tx.toFixed(2) + "px," + ty.toFixed(2) + "px)";
  }
  on(document, "pointermove", function (e) {
    if (e.pointerType !== "mouse") return;
    E.x = e.clientX; E.y = e.clientY;
    if (!E.raf && I.view === "idle") E.raf = raf(aimEyes);
  }, { passive: true });
  function blinkOnce(then) {
    if (still()) return;
    lids.forEach(function (l) { l.animate([{ transform: "scaleY(1)", easing: "cubic-bezier(0.55, 0, 1, 0.45)" }, { transform: "scaleY(0.08)", offset: 0.304 }, { transform: "scaleY(0.08)", offset: 0.478, easing: "cubic-bezier(0, 0.55, 0.45, 1)" }, { transform: "scaleY(1)" }], { duration: 230 }); });
    if (then) setTimeout(then, 320);
  }
  function blinkLoop() {
    clearTimeout(E.blinkT);
    if (document.hidden || still()) return;
    E.blinkT = setTimeout(function () {
      if (I.view === "idle") blinkOnce(Math.random() < 0.18 ? function () { blinkOnce(); } : null);
      blinkLoop();
    }, 2500 + Math.random() * 3500);
  }
  function saccade() {
    clearTimeout(E.sacT);
    if (document.hidden || still()) return;
    E.sacT = setTimeout(function () {
      if (I.view === "idle" && (E.x < 0 || !X("island.follow"))) gaze.style.transform = "translate(" + (Math.random() * 4.8 - 2.4).toFixed(2) + "px," + (Math.random() * 1.8 - 0.9).toFixed(2) + "px)";
      saccade();
    }, 6000 + Math.random() * 6000);
  }

  // Idle face and side slots
  function slotText(kind) {
    var d = new Date();
    if (kind === "Jam") return hhmm(d);
    if (kind === "Tanggal") return DAYS[lang][d.getDay()] + " " + d.getDate();
    if (kind === "Baterai" && BATT.level >= 0) return Math.round(BATT.level * 100) + "%";
    return "";
  }
  // Demo battery when the API is missing
  var BATT = { level: 0.64, charging: true };
  function batRead(b) { BATT.level = b.level; BATT.charging = b.charging; batPaint(); idleRender(); }
  if (navigator.getBattery) navigator.getBattery().then(function (b) { on(b, "levelchange", function () { batRead(b); }); on(b, "chargingchange", function () { batRead(b); }); batRead(b); }).catch(function () { });
  function idleRender() {
    var face = X("idle.face") === "Jam";
    isle.classList.toggle("clockface", face);
    isle.classList.toggle("noeyes", !X("island.eyes"));
    var hr = new Date().getHours();
    isle.classList.toggle("sleepy", hr >= 23 || hr < 5);
    $("#iclock").textContent = hhmm(new Date());
    var l = slotText(X("idle.left")), r = slotText(X("idle.right"));
    if (phone.matches) l = r = "";
    if ($("#slot-l").textContent !== l) $("#slot-l").textContent = l;
    if ($("#slot-r").textContent !== r) $("#slot-r").textContent = r;
    if (!X("island.follow")) gaze.style.transform = "";
    if (I.view === "idle") render();
  }
  hooks.push(idleRender);

  // Toasts: no queue, higher or equal priority replaces (Island.cs ShowToast)
    function showToast(v, prio, secs, announce, setup) {
    if ((I.ask || I.fs) && prio < 9) return false;
    if (I.panel) { if (prio < 3) return false; panelClose(true); }
    if (I.toast && I.toast.prio > prio) return false;
    if (S.quiet && prio < 3 && /^(notif|track|info|done)$/.test(v)) return false;
    if (I.toast) clearTimeout(I.toast.t);
    if (setup) setup(VIEWS[v]);
    var tk = { v: v, prio: prio };
    I.toast = tk;
    if (I.view === v) I.view = "";
    render();
    var dur = secs * 1000;
    var clock = VIEWS[v].querySelector(".tclock");
    if (clock) { if (clock.getAnimations) clock.getAnimations().forEach(function (a) { a.cancel(); }); clock.animate([{ transform: "scaleX(1)" }, { transform: "scaleX(0)" }], { duration: dur, easing: "linear", fill: "forwards" }); }
    tk.t = setTimeout(function () { dropToast(tk); }, dur);
    if (announce) speak(announce);
    return true;
  }
  function dropToast(tk) { if (I.toast !== tk) return; clearTimeout(tk.t); I.toast = null; render(); }
  function toastInfo(title, glyph, detail, secs) {
    return showToast("info", 1, secs || 2.8, title + (detail ? ", " + detail : ""), function (el) {
      el.querySelector(".ig").innerHTML = glyph && !html.classList.contains("noglyph") ? "&#x" + glyph + ";" : "";
      el.querySelector(".i1").textContent = title;
      el.querySelector(".i2").textContent = detail || "";
    });
  }
  function toastCopied() { toastInfo(t("i.copied"), "E8C8", t("i.paste")); }
  // Swipe a toast away (ToastFeel.cs)
  ["notif", "done", "info", "track"].forEach(function (k) {
    var el = VIEWS[k], sx = 0, dx = 0, drag = false;
    on(el, "pointerdown", function (e) { sx = e.clientX; dx = 0; drag = true; });
    on(el, "pointermove", function (e) { if (!drag) return; dx = e.clientX - sx; if (Math.abs(dx) > 6) { el.style.transform = "translateX(" + dx + "px)"; el.style.opacity = String(Math.max(0, 1 - Math.abs(dx) / (0.9 * I.w))); } });
    function end() {
      if (!drag) return;
      drag = false;
      el.style.transform = el.style.opacity = "";
      if (Math.abs(dx) > Math.max(60, 0.25 * I.w) && I.toast && I.toast.v === k) dropToast(I.toast);
    }
    on(el, "pointerup", end);
    on(el, "pointercancel", end);
  });

  // Music with synced lyrics
  var SONGS = [
    { title: "Lampu Kota", artist: "Senja Rupa", len: 60, intro: 4, lines: ["Lampu kota menyala satu-satu", "Aku masih di sini, di tepi", "Malam ini tak perlu terburu", "Biar lagu yang menemanimu", "Lampu kota, jangan padam dulu", "Simpan sisa cerita hari ini", "Besok kita mulai dari sini"] },
    { title: "Hujan di Kaca", artist: "Pagi Biru", len: 46, intro: 4, lines: ["Hujan mengetuk kaca jendela", "Teh di meja sudah dingin", "Lagu lama diputar lagi", "Semua terasa dekat"] },
    { title: "Pulang Searah", artist: "Teras Sore", len: 46, intro: 4, lines: ["Kereta terakhir hampir tiba", "Kita pulang searah", "Lampu peron berkedip pelan", "Sampai jumpa besok pagi"] }
  ];
  var M = { i: 0, pos: 0, playing: false, at: 0, timer: 0, line: -1, gap: false, lw: 260 };
  function song() { return SONGS[M.i]; }
  function lineAt(p) { var s = song(); if (p < s.intro) return -1; return Math.min(s.lines.length - 1, Math.floor((p - s.intro) / ((s.len - s.intro) / s.lines.length))); }
  function musicNow() { return M.playing ? M.pos + (Date.now() - M.at) / 1000 : M.pos; }
  function mmss(s) { s = Math.max(0, Math.floor(s)); return Math.floor(s / 60) + ":" + pad(s % 60); }
  function lyricWidth(ln) {
    var s = song(), w = 0;
    for (var i = Math.max(0, ln); i < Math.min(s.lines.length, ln + 3); i++) w = Math.max(w, textW(s.lines[i], "600 14.5px " + DFONT));
    return clampN(Math.ceil(w) + 92, 220, 500);
  }
  function musicPaint() {
    var p = musicNow(), s = song();
    if (p >= s.len) { musicNext(1, true); return; }
    $$(".js-prog").forEach(function (b) { b.style.setProperty("--p", (p / s.len).toFixed(4)); });
    $$(".js-pos").forEach(function (b) { b.textContent = mmss(p); });
    $$(".js-len").forEach(function (b) { b.textContent = "-" + mmss(s.len - p); });
    var ln = lineAt(p);
    if (ln !== M.line) {
      var prev = M.line;
      M.line = ln;
      var btns = $$("#lyrics button");
      btns.forEach(function (b, k) { b.classList.toggle("now", k === ln); b.classList.toggle("past", k < ln); if (k === ln) b.setAttribute("aria-current", "true"); else b.removeAttribute("aria-current"); });
      var inner = $("#lyrics .lyrics-in");
      if (inner) inner.style.transform = "translateY(" + (-Math.max(0, ln) * (phone.matches ? 44 : 30)) + "px)";
      if (ln >= 0) lyricSwap(s.lines[ln], prev >= 0);
      M.lw = ln >= 0 ? lyricWidth(ln) : 260;
      if (I.view === "lyric" || I.view === "media") render();
    }
  }
  var lnA = $("#ln-a"), lnB = $("#ln-b"), lnFlip = false;
  function lyricSwap(text, slide) {
    var inn = lnFlip ? lnA : lnB, out = lnFlip ? lnB : lnA;
    lnFlip = !lnFlip;
    inn.textContent = text;
    var k = kNow();
    if (!slide || !k) { inn.style.opacity = 1; inn.style.transform = ""; out.style.opacity = 0; return; }
    out.animate([{ opacity: 1, transform: "none" }, { opacity: 0, transform: "translateY(-16px)" }], { duration: 240 * k, easing: "cubic-bezier(0.33, 1, 0.68, 1)", fill: "forwards" });
    inn.animate([{ opacity: 0, transform: "translateY(16px)" }, { opacity: 1, transform: "none" }], { duration: 420 * k, easing: "cubic-bezier(0.33, 1, 0.68, 1)", fill: "forwards" });
  }
  function musicLoop() {
    clearInterval(M.timer);
    if (!M.playing) return;
    M.timer = setInterval(function () { if (!document.hidden) musicPaint(); }, 250);
  }
  function musicFill() {
    var s = song();
    $$(".js-song").forEach(function (e) { e.textContent = s.title; });
    $$(".js-artist").forEach(function (e) { e.textContent = s.artist; });
    var ol = $("#lyrics");
    ol.innerHTML = "";
    var div = document.createElement("li");
    div.className = "lyrics-in";
    ol.appendChild(div);
    s.lines.forEach(function (l, k) {
      var b = document.createElement("button");
      b.type = "button";
      b.textContent = l;
      on(b, "click", function () { M.pos = s.intro + k * ((s.len - s.intro) / s.lines.length) + 0.05; M.at = Date.now(); musicPaint(); });
      div.appendChild(b);
    });
    M.line = -2;
    musicPaint();
    playBtns();
  }
  function playBtns() {
    $$(".js-play").forEach(function (b) {
      b.setAttribute("aria-label", t(M.playing ? "m.pause" : "m.play"));
      b.querySelector("use").setAttribute("href", M.playing ? "#i-pause" : "#i-play");
    });
    isle.classList.toggle("paused", !M.playing);
    $(".mu").classList.toggle("paused", !M.playing);
  }
  hooks.push(playBtns);
  function musicPlay(v, quiet) {
    if (v === M.playing) return;
    M.pos = musicNow(); M.at = Date.now(); M.playing = v;
    playBtns();
    musicLoop();
    if (v && !quiet) trackToast();
    render();
  }
  function trackToast() {
    var s = song();
    showToast("track", 1, 3.2, s.title + ", " + s.artist);
  }
  function musicNext(d, auto) {
    M.i = (M.i + d + SONGS.length) % SONGS.length;
    M.pos = 0; M.at = Date.now();
    musicFill();
    if (M.playing) trackToast();
    else render();
  }
  $$(".js-play").forEach(function (b) { on(b, "click", function () { musicPlay(!M.playing); }); });
  $$(".js-prev").forEach(function (b) { on(b, "click", function () { if (musicNow() > 4) { M.pos = 0; M.at = Date.now(); musicPaint(); } else musicNext(-1); }); });
  $$(".js-next").forEach(function (b) { on(b, "click", function () { musicNext(1); }); });

  // Timers (Timers.cs): Fokus 25 min in the panel, short countdown in the demo
  var TM = { running: false, end: 0, total: 0, label: "", kind: "", t: 0, left: 1500 };
  function tmLeft() { return TM.running ? (TM.end - Date.now()) / 1000 : TM.left; }
  function tmPaint() {
    var left = tmLeft();
    if (TM.running && left <= 0) { tmEnd(); return; }
    var txt = mmss(Math.ceil(left));
    var frac = TM.total ? Math.max(0, left / TM.total) : 1;
    VIEWS.timer.querySelector(".tl").textContent = TM.label;
    VIEWS.timer.querySelector(".tt").textContent = txt;
    VIEWS.timer.querySelector(".fg").style.strokeDashoffset = (47.12 * (1 - frac)).toFixed(2);
    bub.querySelector(".fg").style.strokeDashoffset = (43.98 * (1 - frac)).toFixed(2);
    $(".js-timer").textContent = txt;
    $(".js-t-cap").textContent = TM.running ? TM.label : t("a.timer");
    $(".ring11 .fg").style.strokeDashoffset = (TM.running ? 69.12 * (1 - frac) : 0).toFixed(2);
    calFoot();
    $(".js-timer-btn").setAttribute("aria-label", (TM.running ? TM.label + " " + txt + ", " + t("t.stop") : t("a.timer") + " 25:00"));
  }
  hooks.push(tmPaint);
  function tmStart(kind, secs, label) {
    TM.kind = kind; TM.total = secs; TM.end = Date.now() + secs * 1000; TM.running = true; TM.label = label;
    clearInterval(TM.t);
    TM.t = setInterval(function () { if (!document.hidden || tmLeft() <= 0) tmPaint(); }, 250);
    tmPaint();
    var end = new Date(TM.end);
    var title = kind === "fokus" ? f2(t("i.focus.n"), Math.round(secs / 60)) : f2(t("i.timer.n"), secs < 60 ? f2(t("u.sec"), secs) : f2(t("u.min"), Math.round(secs / 60)));
    toastInfo(title, "E916", f2(t("i.done.at"), hhmm(end)), 2.8);
    render();
  }
  function tmStop() { TM.running = false; TM.left = 1500; clearInterval(TM.t); tmPaint(); render(); }
  function tmEnd() {
    var kind = TM.kind;
    TM.running = false; TM.left = 1500; clearInterval(TM.t);
    tmPaint();
    var now = hhmm(new Date());
    if (kind === "fokus") {
      noteAdd("timer", function () { return t("i.focus.end"); }, function () { return f2(t("i.break"), 5); });
      showToast("info", 3, 3.2, t("i.focus.end"), function (el) { el.querySelector(".ig").innerHTML = html.classList.contains("noglyph") ? "" : "&#xE916;"; el.querySelector(".i1").textContent = t("i.focus.end"); el.querySelector(".i2").textContent = f2(t("i.break"), 5); });
    } else {
      noteAdd("timer", function () { return t("i.timer.end"); }, function () { return now; });
      showToast("info", 3, 3.2, t("i.timer.end"), function (el) { el.querySelector(".ig").innerHTML = html.classList.contains("noglyph") ? "" : "&#xE916;"; el.querySelector(".i1").textContent = t("i.timer.end"); el.querySelector(".i2").textContent = now; });
    }
    if (topGapDip) topGapDip(120);
    render();
  }
  function f2(s) { var a = arguments; return String(s).replace(/\{(\d)\}/g, function (m, i) { return a[+i + 1]; }); }
  on($(".js-timer-btn"), "click", function () { if (TM.running) tmStop(); else tmStart("fokus", 1500, t("a.timer")); });

  // Arrival dip on the top gap (Island.cs)
  function topGapDip(v) {
    if (!kNow()) return;
    var d = Math.min(8, v / 15);
    isle.animate([{ transform: "translateY(0)" }, { transform: "translateY(" + d + "px)", offset: 0.25 }, { transform: "translateY(0)" }], { duration: 420 * kNow(), easing: "ease-out" });
  }

  // Agent: approve card, then done (Views.cs)
  var AG = { state: "work", step: 2 };
  function agPaint() {
    if (typeof homeOrder === "function" && $(".ov")) homeOrder();
    $(".js-ag-cap").textContent = AG.state === "ask" ? t("ag.cap.wait") : AG.state === "work" ? f2(t("ag.cap.n"), 1) : t("pt.agent");
    var cur = AG.state === "done" ? t("ag.step.done") : t("agp." + (Math.min(AG.step, 4) + 1));
    $$(".js-ag-step").forEach(function (e) { e.textContent = cur; });
    $(".js-ag-count").textContent = AG.step + "/5";
    $(".js-ag-msg").textContent = cur;
    if (AG.state === "work" && !AG.t0) AG.t0 = Date.now();
    if (AG.state !== "work") AG.t0 = 0;
    $(".js-ag-word").textContent = AG.state === "ask" ? t("ag.wait") : AG.state === "done" ? t("ag.word.done") : AG.state === "work" ? t("ag.word.work") + " · " + f2(t("ag.secs"), Math.max(1, Math.round((Date.now() - AG.t0) / 1000))) : t("ag.word.work");
    $$(".js-ag-mk .orb, .js-ag-mk2 .orb").forEach(function (mk) { mk.className = "orb" + (AG.state === "ask" ? " wait" : AG.state === "done" ? " done" : ""); });
    var done = AG.state === "done" ? 5 : AG.step;
    $$(".js-plan i").forEach(function (i, k) { i.classList.toggle("on", k < done); i.classList.toggle("cur", k === done && AG.state === "work"); });
    $$("#ag-plan li").forEach(function (li, k) { li.className = k < done ? "dn" : k === done && AG.state !== "stop" ? "cu" : ""; });
    $(".js-agp-n").textContent = done + "/5";
    $("#ask-t").textContent = f2(t("ask.t"), "Codex");
  }
  hooks.push(agPaint);
  var askBtns = $$(".a-b", VIEWS.ask);
  function askShow() {
    if (I.ask || I.fs) return;
    AG.state = "ask"; AG.step = 3; agPaint();
    if (I.panel) panelClose(true);
    I.ask = true;
    if (I.toast) { clearTimeout(I.toast.t); I.toast = null; }
    render();
    topGapDip(90);
    noteAdd("agent", function () { return f2(t("ask.t"), "Codex"); }, function () { return "npm run build"; });
    speak(f2(t("ask.t"), "Codex") + ": npm run build");
    var pri = VIEWS.ask.querySelector(".pri"), alw = VIEWS.ask.querySelector('[data-ans="always"]');
    pri.classList.remove("arm"); pri.classList.add("locked"); alw.classList.add("locked");
    askBtns.forEach(function (b) { b.setAttribute("aria-disabled", b.classList.contains("locked") ? "true" : "false"); });
    clearTimeout(AG.armT);
    AG.armT = setTimeout(function () {
      pri.classList.remove("locked"); alw.classList.remove("locked"); pri.classList.add("arm");
      askBtns.forEach(function (b) { b.setAttribute("aria-disabled", "false"); });
    }, 800);
    clearTimeout(AG.waitT);
    AG.waitT = setTimeout(function () { if (I.ask) askAnswer("timeout"); }, 110000);
  }
  function askAnswer(kind) {
    if (!I.ask) return;
    var hadFocus = actBox.contains(document.activeElement);
    clearTimeout(AG.waitT);
    I.ask = false;
    AG.state = kind === "deny" || kind === "timeout" ? "stop" : "work";
    AG.busy = AG.state === "work";
    if (AG.busy) AG.step = 3;
    agPaint();
    render();
    if (hadFocus) isleBtn.focus({ preventScroll: true });
    if (AG.state === "work") { demoAt(1400, function () { AG.step = 4; agPaint(); }); demoAt(2800, agDone); }
    else demoNext(6000);
  }
  function agDone() {
    AG.state = "done"; AG.busy = false; agPaint();
    noteAdd("agent", function () { return t("done.t") + "situs-tepi"; }, function () { return f2(t("done.b"), 3); });
    showToast("done", 2, 6, t("done.t") + "situs-tepi", function (el) {
      el.querySelector(".d1").textContent = t("done.t") + "situs-tepi";
      el.querySelector(".d2").textContent = f2(t("done.b"), 3);
      el.querySelector(".d3").textContent = "Codex · " + f2(t("u.mins"), 2);
    });
    demoNext(8000);
  }
  on(VIEWS.ask, "click", function (e) {
    var b = e.target.closest("[data-ans]");
    if (!b || b.getAttribute("aria-disabled") === "true") return;
    if (b.dataset.ans === "term") { speak(t("st.app")); return; }
    askAnswer(b.dataset.ans);
  });

  // Messages
  function notifShow() {
    noteAdd("msg", "Rani", function () { return t("msg.text"); });
    $("#ipt-3").classList.add("news");
    return showToast("notif", 2, 5.5, t("a.msg") + ": Rani", function (el) {
      el.dataset.k = "";
      el.style.removeProperty("--av");
      el.style.setProperty("--brand", "37, 211, 102");
      el.querySelector(".nb b").textContent = "R";
      el.querySelector(".n1").textContent = "Rani";
      el.querySelector(".n2").textContent = t("msg.text");
      el.querySelector(".nm").textContent = "WhatsApp";
    });
  }
  function msgCount() { $(".js-msg-n").textContent = f2(t("msg.n"), 2); $(".js-msg-more").textContent = f2(t("msg.more"), 1); }
  hooks.push(msgCount);
  // Toast click opens its panel page (Island.cs ToastPage)
  var TOAST_PAGE = { notif: 3, track: 1, done: 2 };
  on(actBox, "click", function (e) {
    if (e.target.closest("button")) return;
    var v = I.view;
    if (v === "notif" && VIEWS.notif.dataset.k === "kopi") { if (I.toast) dropToast(I.toast); openCoffee(); return; }
    if (TOAST_PAGE[v] === undefined) return;
    if (I.toast) { clearTimeout(I.toast.t); I.toast = null; }
    ptab(TOAST_PAGE[v]);
    panelOpen("click");
  });

  // Panel (Tabs.cs)
  var ptabs = $$(".ip-tabs [role=tab]");
  var pIdx = 0;
  var ipTitle = document.createElement("p");
  ipTitle.className = "ip-title";
  ipTitle.setAttribute("aria-hidden", "true");
  $(".ip-head").appendChild(ipTitle);
  function tabName(i) { return ptabs[i].querySelector("span").textContent; }
  function tabLabels() { ptabs.forEach(function (b, i) { b.setAttribute("aria-label", tabName(i)); }); ipTitle.textContent = tabName(pIdx); }
  hooks.push(tabLabels);
  // Panel stays laid out while shut, so opening skips a full layout
  panel.classList.add("shut");
  panel.hidden = false;
  function panelHeight() {
    var pg = $("#ipp-" + pIdx);
    pg.style.bottom = "auto";
    var hgt = pIdx === 1 ? 340 : Math.min(380, 54 + pg.scrollHeight + 14);
    pg.style.bottom = "";
    return Math.max(150, hgt);
  }
  function setPanelSize() {
    panel.style.setProperty("--pw", panelW() + "px");
    if (I.panel) { I.ph = panelHeight(); panel.style.setProperty("--ph", I.ph + "px"); render(); }
  }
  function ptab(i, focus) {
    var from = pIdx, dir = i > from ? 1 : -1;
    pIdx = i;
    ptabs.forEach(function (b, k) { b.setAttribute("aria-selected", k === i ? "true" : "false"); b.tabIndex = k === i ? 0 : -1; $("#ipp-" + k).hidden = k !== i; });
    if (i === 3) ptabs[3].classList.remove("news");
    ipTitle.textContent = tabName(i);
    ipTitle.classList.remove("peek");
    panel.classList.toggle("is-mu", i === 1);
    if (i === 1) { M.line = -2; musicPaint(); }
    if (i === 4) { clipFill(); filesFill(); }
    if (I.panel) {
      setPanelSize();
      var k = kNow();
      if (k && from !== i) $("#ipp-" + i).animate([{ opacity: 0, transform: "translateX(" + dir * 30 + "px)" }, { opacity: 1, transform: "none" }], { duration: 340 * k, easing: "cubic-bezier(0.33, 1, 0.68, 1)" });
    }
    if (focus) ptabs[i].focus();
  }
  setInterval(function () { if (I.panel && pIdx === 2 && AG.state === "work" && !document.hidden) agPaint(); }, 1000);
  ptabs.forEach(function (b, i) {
    on(b, "click", function () { ptab(i); });
    // Hovering a dot names its tab
    on(b, "pointerenter", function () { if (i !== pIdx) { ipTitle.textContent = tabName(i); ipTitle.classList.add("peek"); } });
    on(b, "pointerleave", function () { ipTitle.textContent = tabName(pIdx); ipTitle.classList.remove("peek"); });
  });
  on($("#ag-tog"), "click", function () {
    var b = $("#ag-tog"), open = b.getAttribute("aria-expanded") !== "true";
    b.setAttribute("aria-expanded", open ? "true" : "false");
    $("#ag-plan").hidden = !open;
    setPanelSize();
  });
  on($("#pr-pick"), "click", function () {
    $("#pr-none").hidden = true;
    $("#pr-full").hidden = false;
    setPanelSize();
    var sw = $("#pr-full .sw38"); if (sw) sw.focus();
  });
  on($(".ip-tabs"), "keydown", function (e) {
    var d = { ArrowRight: 1, ArrowLeft: -1 }[e.key];
    var i = ptabs.indexOf(document.activeElement);
    if (e.key === "Home") { e.preventDefault(); ptab(0, true); return; }
    if (e.key === "End") { e.preventDefault(); ptab(ptabs.length - 1, true); return; }
    if (!d || i < 0) return;
    e.preventDefault();
    ptab((i + d + ptabs.length) % ptabs.length, true);
  });
  // Wheel over the tab strip switches tabs (delta >= 100, 0.18 s apart)
  var wheelAcc = 0, wheelLock = 0;
  on($(".ip-head"), "wheel", function (e) {
    e.preventDefault();
    wheelAcc += Math.abs(e.deltaX) > Math.abs(e.deltaY) ? e.deltaX : e.deltaY;
    if (Math.abs(wheelAcc) < 100 || Date.now() < wheelLock) return;
    var n = pIdx + (wheelAcc > 0 ? 1 : -1);
    wheelAcc = 0; wheelLock = Date.now() + 180;
    if (n >= 0 && n < ptabs.length) ptab(n);
  }, { passive: false });
  var panelSelf = { el: panel, anchor: isleBtn, close: function (silent) { panelClose(silent); } };
  function panelOpen(via) {
    if (I.panel || I.ask || I.fs) return;
    closeOverlays(panelSelf);
    if (I.toast) { clearTimeout(I.toast.t); I.toast = null; }
    demoPause();
    I.panel = true; I.via = via; I.kb = via === "key";
    isleBtn.setAttribute("aria-expanded", "true");
    panel.classList.remove("shut");
    panel.style.setProperty("--pw", panelW() + "px");
    I.ph = panelHeight();
    panel.style.setProperty("--ph", I.ph + "px");
    render();
    panel.classList.add("on");
    var k = kNow();
    if (k) panel.animate([{ opacity: 0, transform: "scale(1.04)" }, { opacity: 1, transform: "none" }], { duration: 220 * k, delay: 50 * k, easing: "cubic-bezier(0.33, 1, 0.68, 1)", fill: "backwards" });
    openOverlay = panelSelf;
    agPaint();
    ptab(pIdx);
    if (via !== "hover") setTimeout(function () { if (I.panel) ptabs[pIdx].focus({ preventScroll: true }); }, ms(120));
  }
  function panelClose(silent) {
    if (!I.panel) return;
    clearTimeout(I.leave);
    var had = panel.contains(document.activeElement);
    I.panel = false; I.kb = false;
    if (openOverlay === panelSelf) openOverlay = null;
    panel.classList.remove("on");
    isleBtn.setAttribute("aria-expanded", "false");
    panel.classList.add("shut");
    render();
    if (had && !silent) isleBtn.focus({ preventScroll: true });
    demoNext(5000);
  }
  function hoverOpen() { return X("panel.open") !== "Klik"; }
  on(isleBtn, "click", function (e) { if (I.panel) panelClose(); else panelOpen(e.detail === 0 ? "key" : "click"); });
  on($("#ip-hide"), "click", function () { panelClose(); });
  on($("#ip-gear"), "click", function () { panelClose(true); openSettings("tabs"); });
  on(panel, "keydown", function (e) { if (e.key === "Escape" && I.kb) { e.stopPropagation(); panelClose(); } });
  on(panel, "focusout", function (e) { if (I.panel && I.kb && e.relatedTarget && !isle.contains(e.relatedTarget)) panelClose(true); });
  on(isle, "pointerenter", function (e) {
    if (e.pointerType !== "mouse" || !finePtr.matches || phone.matches) return;
    clearTimeout(I.leave);
    if (!I.panel && hoverOpen() && (I.view === "idle" || I.view === "media" || I.view === "lyric" || I.view === "timer")) {
      clearTimeout(I.dwell);
      I.dwell = setTimeout(function () { panelOpen("hover"); }, clampN(+X("panel.delay") || 330, 150, 800));
    }
  });
  on(isle, "pointerleave", function (e) {
    if (e.pointerType !== "mouse") return;
    clearTimeout(I.dwell);
    if (I.panel && !I.kb) I.leave = setTimeout(function () { panelClose(true); }, 420);
  });
  // Touch has no pointer leave: a tap outside closes
  on(document, "pointerdown", function (e) { if (I.panel && e.pointerType !== "mouse" && !isle.contains(e.target)) panelClose(true); });
  on(panel, "pointerdown", function () { I.via = "click"; });

  // Reminders page
  var GL = { n: 3, of: 8 };
  function glassFill() {
    $("#glass").innerHTML = new Array(GL.of + 1).join("<i></i>");
    $$("#glass i").forEach(function (i, k) { i.classList.toggle("on", k < GL.n); });
    $("#glass-n").textContent = GL.n + "/" + GL.of;
  }
  on($("#drink"), "click", function () { GL.n = Math.min(GL.of, GL.n + 1); glassFill(); });
  $$("#ipp-5 .sw38").forEach(function (b) { on(b, "click", function () { b.setAttribute("aria-checked", b.getAttribute("aria-checked") === "true" ? "false" : "true"); }); });
  glassFill();

  // Demo loop: only chains the app really makes
  var D = { i: 0, t: 0, steps: [] };
  function demoOK() { return !S.quiet && !document.hidden && !I.panel && !I.ask && !I.fs && html.classList.contains("lit"); }
  function demoStop() { clearTimeout(D.t); D.steps.forEach(clearTimeout); D.steps = []; if (M.playing) musicPlay(false, true); if (I.toast) dropToast(I.toast); }
  function demoPause() { clearTimeout(D.t); D.steps.forEach(clearTimeout); D.steps = []; }
  function demoSchedule(delay) { clearTimeout(D.t); if (S.quiet) return; D.t = setTimeout(demoRun, delay); }
  function demoNext(delay) { demoSchedule(delay || 6000); }
  function demoAt(ms_, fn) { D.steps.push(setTimeout(function () { if (!document.hidden) fn(); }, ms_)); }
  function demoRun() {
    if (!demoOK() || I.toast) { demoSchedule(4000); return; }
    var k = D.i++ % 4;
    if (k === 0) { notifShow(); demoNext(9000); }
    else if (k === 1) {
      // Track toast, then the media pill, then lyrics; a message arrives on top
      if (musicNow() > song().len - 20) { M.pos = 0; }
      musicPlay(true);
      demoAt(16000, function () { if (!I.panel && !I.ask) notifShow(); });
      demoAt(30000, function () { if (I.panel || I.ask) return; musicPlay(false, true); demoNext(5000); });
    } else if (k === 2) {
      // Agent works, then asks to run a command
      AG.state = "work"; AG.step = 2; AG.busy = true; agPaint(); render();
      demoAt(5000, function () { if (!I.panel) askShow(); else { AG.busy = false; render(); demoNext(6000); } });
    }
    else {
      tmStart("timer", 45, "Timer");
      demoNext(60000);
    }
  }
  on(document, "visibilitychange", function () {
    if (document.hidden) { demoPause(); clearTimeout(E.blinkT); clearTimeout(E.sacT); }
    else { blinkLoop(); saccade(); if (!I.toast && !I.ask) demoSchedule(3000); }
  });
  on(window, "resize", function () { islePlace(); render(); });

  // ---------- Global keys ----------
  on(document, "keydown", function (e) {
    var typing = /^(INPUT|TEXTAREA)$/.test(document.activeElement.tagName);
    if ((e.ctrlKey || e.metaKey) && !e.shiftKey && !e.altKey && (e.key === "k" || e.key === "K")) { e.preventDefault(); if (CAP.open) capClose(); else capOpen(); return; }
    if (e.key === "/" && !typing && !e.ctrlKey && !e.metaKey) { e.preventDefault(); capOpen(); return; }
    var combo = (e.ctrlKey ? "Ctrl+" : "") + (e.altKey ? "Alt+" : "") + (e.shiftKey ? "Shift+" : "") + (e.metaKey ? "Win+" : "") + (e.key.length === 1 ? e.key.toUpperCase() : e.key);
    if (combo === X("key.hide")) { e.preventDefault(); isle.hidden = !isle.hidden; return; }
    if (combo === X("key.nav")) { e.preventDefault(); if (I.panel) panelClose(); else panelOpen("key"); return; }
    if (e.key === "Escape") {
      if (I.fs) { e.preventDefault(); fsDone("later"); return; }
      if (CAP.open) { capClose(); return; }
      if (openOverlay) { openOverlay.close(); return; }
      var w = document.activeElement && document.activeElement.closest && document.activeElement.closest(".win");
      if (w && WINS[w.id] && WINS[w.id].open && !(phone.matches && w.id === "tentang")) { e.preventDefault(); closeWin(w.id); }
    }
  });
  on(window, "popstate", function () {
    if (!phone.matches) return;
    var openOnes = Object.keys(WINS).filter(function (k) { return k !== "tentang" && WINS[k].open; });
    openOnes.forEach(function (k) { closeWin(k); });
  });

  // ---------- SHA, downloads, dialogs ----------
  var copyBtn = $("#copy");
  on(copyBtn, "click", function () {
    var text = $(".js-sha").textContent.trim();
    copyText(text).then(function () {
      copyBtn.textContent = t("dl.copied");
      setTimeout(function () { copyBtn.textContent = t("dl.copy"); }, 1600);
    });
  });
  var qris = $("#qris");
  function openCoffee() {
    closeOverlays();
    var img = $("#qris-img");
    if (!img.getAttribute("src")) img.src = "assets/img/qris-revaldo.jpeg";
    if (qris.showModal) qris.showModal(); else qris.setAttribute("open", "");
  }
  // Instagram badge clears once opened
  var igNew = $("#ig-n");
  try { igNew.hidden = localStorage.getItem("tepi.ig") === "1"; } catch (e) { igNew.hidden = false; }
  function igSeen() { igNew.hidden = true; try { localStorage.setItem("tepi.ig", "1"); } catch (e) { } }
  on($(".dico.js-ig"), "click", igSeen);
  on($(".dico.js-ig"), "auxclick", function (e) { if (e.button === 1) igSeen(); });
  $$(".js-coffee").forEach(function (b) { on(b, "click", function (e) { e.preventDefault(); openCoffee(); }); });
  // Copy the QRIS picture as PNG
  var qCopy = $(".js-qcopy");
  if (navigator.clipboard && navigator.clipboard.write && window.ClipboardItem && window.isSecureContext) qCopy.hidden = false;
  function qrisPng() {
    return new Promise(function (ok, no) {
      var im = new Image();
      im.onload = function () {
        var c = document.createElement("canvas");
        c.width = im.naturalWidth; c.height = im.naturalHeight;
        c.getContext("2d").drawImage(im, 0, 0);
        c.toBlob(function (b) { if (b) ok(b); else no(); }, "image/png");
      };
      im.onerror = no;
      im.src = "assets/img/qris-revaldo.jpeg";
    });
  }
  on(qCopy, "click", function () {
    navigator.clipboard.write([new ClipboardItem({ "image/png": qrisPng() })]).then(function () {
      qCopy.textContent = t("dl.copied");
      setTimeout(function () { qCopy.textContent = t("coffee.copy"); }, 1600);
    }, function () { });
  });
  // Thanks toast after a download, once a session
  function kopiThanks() {
    var tries = 0;
    function go() {
      if (sessionStorage.getItem("tepi.kopi")) return;
      var ok = showToast("notif", 2, 6, t("kopi.t") + ". " + t("kopi.d"), function (el) {
        el.dataset.k = "kopi";
        el.style.setProperty("--brand", html.getAttribute("data-theme") === "light" ? "12, 12, 14" : "245, 245, 247");
        el.style.setProperty("--av", "#2c2c31");
        el.querySelector(".nb b").innerHTML = '<svg class="ic"><use href="#i-cup"/></svg>';
        el.querySelector(".n1").textContent = t("kopi.t");
        el.querySelector(".n2").textContent = t("kopi.d");
        el.querySelector(".nm").textContent = "";
      });
      if (ok) sessionStorage.setItem("tepi.kopi", "1");
      else if (++tries < 4) setTimeout(go, 3000);
    }
    setTimeout(go, 3500);
  }
  on(document, "click", function (e) { if (e.target.closest(".js-dl, .js-apk")) kopiThanks(); }, true);
  on(qris, "click", function (e) {
    var r = qris.getBoundingClientRect();
    if (e.clientX < r.left || e.clientX > r.right || e.clientY < r.top || e.clientY > r.bottom) qris.close();
  });
  var plat = (navigator.userAgentData && navigator.userAgentData.platform) || navigator.platform || navigator.userAgent;
  var mobileUA = /Android|iPhone|iPad|iPod/i.test(navigator.userAgent);
  var android = /Android/i.test(navigator.userAgent);
  if (!android && (mobileUA || !/win/i.test(plat))) $$(".platform").forEach(function (p) { p.hidden = false; });
  var ios = /iPhone|iPad|iPod/i.test(navigator.userAgent) || (navigator.platform === "MacIntel" && navigator.maxTouchPoints > 1);
  // Which download leads: Android on Android, none on iPhone
  function rowRoles(row, droid) {
    var apk = $(".js-apk", row), exe = $(".js-dl", row);
    if (!apk || !exe) return;
    var apkMain = (droid || android) && !ios, exeMain = !apkMain && !(droid && ios);
    apk.classList.toggle("btn-main", apkMain); apk.classList.toggle("btn-alt", !apkMain);
    exe.classList.toggle("btn-main", exeMain); exe.classList.toggle("btn-alt", !exeMain);
    if (apkMain || droid) row.insertBefore(apk, exe); else row.insertBefore(exe, apk);
  }
  $$(".cta-row").forEach(function (row) { rowRoles(row, false); });

  // ---------- Phones lead with Android ----------
  var DF = { el: $("#droid-first"), on: null };
  if (DF.el) {
    DF.row = $("#tentang .cta-row");
    DF.home = document.createComment("cta");
    DF.row.parentNode.insertBefore(DF.home, DF.row);
    DF.wh = $("#tentang .hero-h"); DF.dh = $(".df-h", DF.el);
    if (ios) $(".df-ios", DF.el).hidden = false;
  }
  function retag(el, tag) {
    var n = document.createElement(tag);
    Array.prototype.forEach.call(el.attributes, function (a) { n.setAttribute(a.name, a.value); });
    while (el.firstChild) n.appendChild(el.firstChild);
    el.parentNode.replaceChild(n, el);
    return n;
  }
  function droidMode() {
    var want = phone.matches || android;
    if (!DF.el || want === DF.on) return;
    DF.on = want;
    DF.el.hidden = !want;
    // Screenshots copied only when shown
    var shots = $("#android .phones");
    if (want && shots && !$(".phones", DF.el)) DF.el.insertBefore(shots.cloneNode(true), $(".df-does", DF.el));
    html.classList.toggle("droid", want);
    // Android headline becomes the page's h1
    DF.wh = retag(DF.wh, want ? "h2" : "h1");
    DF.dh = retag(DF.dh, want ? "h1" : "h2");
    if (want) DF.el.insertBefore(DF.row, $(".df-meta", DF.el));
    else DF.home.parentNode.insertBefore(DF.row, DF.home);
    rowRoles(DF.row, want);
  }
  droidMode();
  var counts = {};
  function paintCounts() {
    Object.keys(counts).forEach(function (sel) {
      $$(sel).forEach(function (el) { $(".js-n", el).textContent = counts[sel].toLocaleString(lang === "en" ? "en-US" : "id-ID"); el.hidden = false; });
    });
  }
  hooks.push(paintCounts);
  function showDownloads(list, sel) {
    var n = 0;
    list.forEach(function (rel) { (rel.assets || []).forEach(function (a) { n += a.download_count || 0; }); });
    if (n) { counts[sel] = n; paintCounts(); }
  }
  function newest(list) { return list.filter(function (r) { return !r.draft && !r.prerelease; })[0]; }
  function releases() {
    if (!window.fetch) return;
    fetch("https://api.github.com/repos/odlaver/tepi/releases?per_page=100", { headers: { Accept: "application/vnd.github+json" } })
      .then(function (r) { if (!r.ok) throw new Error(r.status); return r.json(); })
      .then(function (list) {
        showDownloads(list, ".js-dl-win");
        var rel = newest(list);
        if (!rel) return;
        var ver = String(rel.tag_name || "").replace(/^v/, "");
        if (/^\d+(\.\d+)+$/.test(ver)) $$(".js-version").forEach(function (el) { el.textContent = ver; });
        var exe = (rel.assets || []).filter(function (a) { return a.name === "Tepi.exe"; })[0];
        if (exe && exe.size) $$(".js-size").forEach(function (el) { el.textContent = Math.round(exe.size / 1024).toLocaleString("id-ID") + " KB"; });
        var sha = exe && exe.digest && /^sha256:([0-9a-f]{64})$/i.exec(exe.digest);
        var hex = sha ? sha[1] : (/SHA-256[\s\S]{0,40}?([0-9A-Fa-f]{64})/.exec(rel.body || "") || [])[1];
        if (hex) $(".js-sha").textContent = hex.toUpperCase();
      })
      .catch(function () { });
    fetch("https://api.github.com/repos/odlaver/tepi-android/releases?per_page=100", { headers: { Accept: "application/vnd.github+json" } })
      .then(function (r) { if (!r.ok) throw new Error(r.status); return r.json(); })
      .then(function (list) {
        showDownloads(list, ".js-dl-apk");
        var rel = newest(list);
        if (!rel) return;
        var apk = (rel.assets || []).filter(function (a) { return /\.apk$/i.test(a.name) && !/full/i.test(a.name); })[0];
        if (!apk) return;
        $$(".js-apk").forEach(function (a) { a.href = apk.browser_download_url; });
        var ver = String(rel.tag_name || "").replace(/^v/, "");
        if (ver) $$(".js-apk-ver").forEach(function (el) { el.textContent = ver; });
      })
      .catch(function () { });
  }

  // ---------- Start up ----------
  // Tepi and What's new, side by side
  // Start pair, until the user moves it
  var PAIR = null;
  function sameRect(a, b) { return a && b && a.x === b.x && a.y === b.y && a.w === b.w && a.h === b.h; }
  function pairMark() { var a = WINS.tentang.rect, b = WINS.baru.rect; PAIR = a && b ? { a: { x: a.x, y: a.y, w: a.w, h: a.h }, b: { x: b.x, y: b.y, w: b.w, h: b.h } } : null; }
  function pairKept() {
    var a = WINS.tentang, b = WINS.baru;
    return !!PAIR && a.open && b.open && !a.min && !b.min && !a.zone && !b.zone && sameRect(a.rect, PAIR.a) && sameRect(b.rect, PAIR.b);
  }
  // Right edge of the icon grid, in desk pixels
  function iconsEdge() {
    var d = desk.getBoundingClientRect().left, e = 0;
    $$(".dico").forEach(function (a) { var r = a.getBoundingClientRect(); if (r.width) e = Math.max(e, r.right - d); });
    return e;
  }
  // Two side by side right of the icons; too narrow, one
  function startPair() {
    var H = areaH(), gap = 12;
    var left = Math.max(LRES, iconsEdge()) + gap, right = window.innerWidth - RRES - gap, room = right - left;
    // Big screens get bigger windows, never wider than 980
    var cap = Math.max(720, Math.min(980, Math.round(window.innerWidth * 0.28)));
    var each = Math.min(cap, Math.floor((room - gap) / 2));
    var h = Math.min(Math.max(WINS.tentang.h, Math.round(H * 0.6)), H - 16), y = Math.max(8, Math.round((H - h) / 2));
    if (each >= 400) {
      var x = left + Math.round((room - each * 2 - gap) / 2);
      WINS.tentang.rect = { x: x, y: y, w: each, h: h };
      WINS.baru.rect = { x: x + each + gap, y: y, w: each, h: h };
      return "pair";
    }
    // One window; Yang baru waits behind it
    var w1 = Math.min(WINS.tentang.w, room), x1 = room >= 480 ? left + Math.round((room - w1) / 2) : Math.max(LRES + 8, right - Math.min(WINS.tentang.w, right - LRES - 8));
    if (room < 480) w1 = Math.min(WINS.tentang.w, right - LRES - 8);
    WINS.tentang.rect = { x: x1, y: y, w: w1, h: h };
    WINS.baru.rect = clampRect({ x: x1 + 28, y: y + 28, w: w1 - 28, h: h - 28 });
    return "single";
  }
  function setupMode() {
    droidMode();
    BAR = phone.matches ? 44 : 34;
    setPanelSize();
    barLayout();
    render();
    if (phone.matches) { $("#tentang").hidden = false; $("#tentang").classList.add("on"); WINS.tentang.open = true; return; }
    var hash = (location.hash || "").slice(1);
    if (WINS[hash] && hash !== "tentang") {
      openWin("tentang", null, { noFocus: true, noHistory: true });
      openWin(hash, null, { noHistory: true });
    } else {
      var paired = startPair();
      if (paired === "pair") openWin("baru", null, { noFocus: true, noHistory: true });
      openWin("tentang", null, { noFocus: true, noHistory: true });
      pairMark();
    }
    runDots();
  }

  capture();
  var langs = navigator.languages && navigator.languages.length ? navigator.languages : [navigator.language || "id"];
  var asked = (location.search.match(/[?&]lang=(en|id)\b/) || [])[1];
  var first = asked || S.lang || (langs.some(function (l) { return /^(id|in)\b/i.test(l); }) ? "id" : "en");
  html.style.setProperty("--dock-ic", X("dockbar.icon") + "px");
  setDim(S.dim);
  applyLang(first, !S.lang);
  musicFill();
  tmPaint();
  agPaint();
  notesFill();
  calFill();
  syncControls();
  glassTone();
  tick();

  decodeWall(S.theme).then(function () {
    raf(function () {
      html.classList.add("lit");
      setTimeout(function () { setupMode(); }, ms(still() ? 0 : 420));
      setTimeout(fsAsk, ms(still() ? 0 : 900));
      setTimeout(function () { html.classList.add("settled"); }, ms(1500));
      blinkLoop();
      saccade();
      if (location.hash === "#kopi") setTimeout(openCoffee, ms(600));
      demoSchedule(still() ? 4000 : 3200);
      // Warm the other theme's wallpaper
      var idle = window.requestIdleCallback || function (fn) { return setTimeout(fn, 2500); };
      idle(function () { decodeWall(S.theme === "dark" ? "light" : "dark"); });
      // Settings files in cache, run on open
      idle(stPrefetch);
      // Warm number formats and window text for the capsule
      idle(function () { fmt(1.5); fmt(1, 0); fmt(1, 1); START.forEach(function (id) { if (WINS[id]) wtext(id); }); });
      // Glyphs in markup and rows
      idle(function () {
        var codes = ["E756", "E774", "E8C8", "E8EF", "E916", "E946", "EA8F"];
        $$(".gl").forEach(function (g) { var c = g.textContent.charCodeAt(0); if (c > 0xE000) codes.push(c.toString(16)); });
        warmGlyphs(codes);
      });
    });
  });
  releases();
})();
