using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace Tepi
{
    // Export, import, reset; secrets never travel
    partial class Island
    {
        // Preferences only; tokens, ports, pairing and state stay out
        static readonly HashSet<string> Portable = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "material", "glass.clarity", "glass.cursor", "glass.followwin", "glass.morph", "theme", "lyrics", "lyrics.online", "visualizer", "music.view", "notif", "notif.content", "notif.apps", "notif.vip",
            "agent.wait", "agent.quota", "update.check", "accent", "monitor", "focus.break", "dock", "position", "panel.width", "panel.tabs",
            "place", "place.inset", "place.y", "home.cards", "home.sort", "tabs.trigger",
            "dockbar.on", "dockbar.replace", "dockbar.reserve", "dockbar.magnify", "dockbar.pins",
            "dockbar.w.clock", "dockbar.w.media", "dockbar.w.ai", "dockbar.w.timer", "dockbar.w.weather", "dockbar.w.battery", "dockbar.w.system", "dockbar.w.calendar", "dockbar.style", "dockbar.size", "dockbar.icon", "dockbar.keynav", "dockbar.mag", "dockbar.magmode", "dockbar.hide", "dockbar.previews", "dockbar.clickmin", "dockbar.fly", "dockbar.badges", "dockbar.search", "dockbar.taskview",
            "panel.first", "panel.open", "panel.delay", "tabs.style", "mini", "mini.notif", "island.eyes", "island.follow", "island.media.hide", "idle.face", "idle.clock.weight", "island.except", "island.on",
            "prompter.wpm", "prompter.size", "prompter.mirror", "prompter.width", "prompter.height", "prompter.bg", "lang", "capture.show",
            "a11y.announce", "clipboard", "clip.save", "downloads", "class.island", "shelf", "shelf.keep", "shelf.expire", "convert", "shots", "drives",
            "meeting", "keys.caps", "keys.num", "keys.lang", "battery.unplug", "note.to", "dnd", "dnd.follow", "motion.reduce", "motion.feel",
            "pray", "pray.city", "pray.place", "pray.method", "pray.asr", "pray.before", "drink", "drink.every", "drink.goal", "eyes", "stretch", "stretch.every", "theme.pack",
            "theme.voice", "weather", "clock.24", "look.custom", "look.bg", "look.text", "look.accent", "sound.agent", "phone.notifs", "phone.otp", "phone.clip", "phone.clip.offer", "agent.reply", "agent.reply.wait", "agent.queue", "agent.chat",
            "sound.drink", "sound.eyes", "sound.stretch", "sound.pray", "sound.pray.before", "ibadah.count", "tanggal.count",
            "notif.banner", "share.mode", "idle.left", "idle.right", "tidy", "tidy.layout", "tidy.nudge", "ai.text", "ai.stt",
            "dictate", "dictate.key", "dictate.lang", "dictate.model", "dictate.engine", "dictate.fillers", "dictate.commands", "dictate.style", "dictate.duck",
            "listen", "listen.free", "listen.wake", "listen.aec", "fav.music", "rapat.summary",
            "activity.on", "items.on", "mcp.on", "power.follow", "power.eco",
            "screenrec", "screenrec.format", "screenrec.fps", "screenrec.cursor", "shots.delay", "shots.pin",
            "terima", "terima.max", "terima.keep", "kirimqr", "theme.auto", "theme.auto.dark", "theme.auto.light",
            "corners.on", "corners.tl", "corners.tr", "corners.bl", "corners.br", "corners.delay",
            "agent.history", "bar.desktops", "dockbar.alldesktops", "dockbar.downloads.view", "search.more",
            "eyes.beat", "idle.screen", "idle.screen.min", "lyrics.translate", "screen.corners", "screen.corners.r",
            "bar.lyric", "bar.appmenu", "dockbar.pos", "dockbar.mark", "dockbar.w.disk", "dockbar.w.net", "dockbar.shelf",
            "desk", "desk.prev", "edge.light", "reserve.top", "bar.hide", "bar.disk", "bar.net", "focus.hold", "notif.tint", "convert.limit",
            "dockbar.desktop", "dockbar.downloads", "dockbar.trash", "dockbar.trayicons", "dockbar.traylost", "dockbar.winkey", "dockbar.groups", "start.pins",
            "lyrics.win", "lyrics.win.look", "lyrics.win.top", "lyrics.win.text", "lyrics.latin",
        };

        // Kept on reset: identity, links, internal state
        static readonly string[] KeepOnReset = { "agent.token", "agent.port", "phone", "phone.port", "phone.relay", "phone.relay.on", "phone.relay.secret", "kulia.url", "kulia.key", "settings.v", "tabs.convert", "whatsnew.seen", "tour.done", "support.asked", "support.row", "prefs.tour", "prefs.tour.bab", "prefs.tour.di", "tour.step", "tour.bab", "tour.di", "profile.offered" };

        static bool IsPortable(string key) { return Portable.Contains(key) || key.StartsWith("key.", StringComparison.OrdinalIgnoreCase) || key.StartsWith("ibadah.", StringComparison.OrdinalIgnoreCase) || key.StartsWith("tanggal.", StringComparison.OrdinalIgnoreCase)
; }

        // App paths, folders written by role
        static readonly string[] PathLists = { "dockbar.pins", "dockbar.groups", "dockbar.trayicons", "start.pins" };
        const int ValueMax = 2000, ListMax = 16000;

        // Deeper folders first
        static List<KeyValuePair<string, string>> Roots()
        {
            var list = new List<KeyValuePair<string, string>>();
            Action<string, Environment.SpecialFolder> add = (name, folder) =>
            {
                string p = Environment.GetFolderPath(folder).TrimEnd('\\');
                if (p.Length > 3) list.Add(new KeyValuePair<string, string>("%" + name + "%\\", p + "\\"));
            };
            add("APPDATA", Environment.SpecialFolder.ApplicationData);
            add("LOCALAPPDATA", Environment.SpecialFolder.LocalApplicationData);
            add("USERPROFILE", Environment.SpecialFolder.UserProfile);
            add("PROGRAMDATA", Environment.SpecialFolder.CommonApplicationData);
            add("PROGRAMFILES(X86)", Environment.SpecialFolder.ProgramFilesX86);
            add("PROGRAMFILES", Environment.SpecialFolder.ProgramFiles);
            add("WINDIR", Environment.SpecialFolder.Windows);
            return list;
        }

        static string Swap(string text, string from, string to)
        {
            return Regex.Replace(text, Regex.Escape(from), m => to, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        }

        static string PackPaths(string value)
        {
            foreach (var r in Roots()) value = Swap(value, r.Value, r.Key);
            return value;
        }

        static string UnpackRoots(string value)
        {
            foreach (var r in Roots()) value = Swap(value, r.Key, r.Value);
            return value;
        }

        // Null when no app exists here
        static string UnpackPaths(string key, string value)
        {
            value = UnpackRoots(value);
            if (key == "dockbar.trayicons") return value.ToLowerInvariant();
            bool groups = key == "dockbar.groups";
            var keep = new List<string>();
            foreach (var part in value.Split('|'))
            {
                int gt = groups ? part.IndexOf('>') : -1;
                if (groups && gt <= 0) continue;
                var apps = new List<string>();
                foreach (var raw in groups ? part.Substring(gt + 1).Split(';') : new[] { part.Trim() })
                {
                    string app = AppHere(raw);
                    if (app != null) apps.Add(app);
                }
                if (apps.Count > 0) keep.Add(part.Substring(0, gt + 1) + string.Join(";", apps.ToArray()));
            }
            return keep.Count > 0 ? string.Join("|", keep.ToArray()) : null;
        }

        // Null when missing; skips network paths
        static string AppHere(string path)
        {
            if (ShellApp.IsAppsFolder(path)) return ShellApp.DisplayName(path).Length > 0 ? path : null;
            if (path.Length < 4 || path[1] != ':' || path[2] != '\\') return null;
            try
            {
                if (new DriveInfo(path.Substring(0, 1)).DriveType == DriveType.Network) return null;
                return File.Exists(path) ? path : path.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase) ? InStart(Path.GetFileName(path)) : null;
            }
            catch (Exception) { return null; }
        }

        // Same shortcut in this PC's Start menu
        static string InStart(string name)
        {
            if (name.IndexOfAny(new[] { '*', '?' }) >= 0) return null;
            foreach (var root in new[] { Environment.SpecialFolder.Programs, Environment.SpecialFolder.CommonPrograms })
            {
                try
                {
                    var found = Directory.GetFiles(Environment.GetFolderPath(root), name, SearchOption.AllDirectories);
                    if (found.Length > 0) return found[0];
                }
                catch (Exception ex) { Log.Write("import: " + ex.Message); }
            }
            return null;
        }

        // Undo copy keeps folders as is
        public int ExportSettings(string path, bool pack = true)
        {
            var keys = settings.Keys();
            keys.Sort(StringComparer.OrdinalIgnoreCase);
            var sb = new StringBuilder("# Tepi " + AppVersion + "\r\n");
            int n = 0;
            foreach (var k in keys)
            {
                if (!IsPortable(k)) continue;
                string v = settings.Get(k, "");
                if (pack) v = PackPaths(v);
                sb.Append(k).Append('=').Append(v).Append("\r\n");
                n++;
            }
            File.WriteAllText(path, sb.ToString(), new UTF8Encoding(false));
            return n;
        }

        // Known keys only, values trimmed and capped
        public int ImportSettings(string path)
        {
            var info = new FileInfo(path);
            if (info.Length > 64 * 1024) throw new InvalidDataException("too large");
            int n = 0;
            bool mag = false, mode = false;
            foreach (var raw in File.ReadAllLines(path, Encoding.UTF8))
            {
                string key, value;
                if (!Settings.ParseLine(raw, out key, out value)) continue;
                bool paths = Array.IndexOf(PathLists, key.ToLowerInvariant()) >= 0;
                if (!IsPortable(key) || value.Length > (paths ? ListMax : ValueMax)) continue;
                if (key.Equals("dockbar.mag", StringComparison.OrdinalIgnoreCase)) mag = true;
                if (key.Equals("dockbar.magmode", StringComparison.OrdinalIgnoreCase)) mode = true;
                var clean = new StringBuilder();
                foreach (char c in value) if (!char.IsControl(c)) clean.Append(c);
                string put = clean.ToString();
                if (put.Length > 0) put = paths ? UnpackPaths(key.ToLowerInvariant(), put) : UnpackRoots(put);
                if (put == null) continue;
                settings.Set(key, put);
                // This PC's taskbar pins stay out
                if (paths && put.Length > 0 && (key.Equals("dockbar.pins", StringComparison.OrdinalIgnoreCase) || key.Equals("dockbar.groups", StringComparison.OrdinalIgnoreCase))) settings.Set("dockbar.imported", true);
                n++;
            }
            // Older export: zoom mode decided again
            if (mag && !mode) settings.Remove("dockbar.magmode");
            if (n > 0) settings.Save();
            return n;
        }

        public void ResetSettings()
        {
            if (settings.Get("notif.muted", "").Length > 0) RestoreWindowsBanners();
            foreach (var k in settings.Keys())
                if (Array.IndexOf(KeepOnReset, k) < 0) settings.Remove(k);
            // Missing would read as an old install
            settings.Set("capture.show", 1);
            settings.Save();
        }

        // New process waits for this one, like an update
        public void RestartTepi()
        {
            DiskQueue.Flush();
            try { Process.Start(new ProcessStartInfo(Application.ExecutablePath, "--after " + Process.GetCurrentProcess().Id) { UseShellExecute = false }); }
            catch (Exception ex) { Log.Write("restart: " + ex.Message); return; }
            Close();
        }
    }
}
