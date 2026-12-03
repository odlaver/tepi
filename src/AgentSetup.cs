using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace Tepi
{
    // Relay hooks from the AgentKinds table
    static class AgentSetup
    {
        public static readonly string[] Ids = OfferedIds();

        static string[] OfferedIds()
        {
            var ids = new List<string>();
            foreach (var k in AgentKinds.All) if (k.Offered) ids.Add(k.Id);
            return ids.ToArray();
        }

        public static string Label(string id)
        {
            var k = AgentKinds.Find(id);
            return k != null ? k.Label : id;
        }

        static string Home { get { return Settings.Home; } }

        public static string ConfigFile(string id)
        {
            var k = AgentKinds.Find(id);
            if (k.HomeEnv != null)
            {
                string ch = Environment.GetEnvironmentVariable(k.HomeEnv);
                if (!string.IsNullOrEmpty(ch) && !Settings.FakeHome) return Path.Combine(ch, k.File);
            }
            return Path.Combine(Path.Combine(Home, k.Dir), k.File);
        }

        public static bool Present(string id)
        {
            var k = AgentKinds.Find(id);
            foreach (var p in k.Present)
            {
                if (p == "cfgdir" && Directory.Exists(Path.GetDirectoryName(ConfigFile(id)))) return true;
                if (p == "cfgfile" && File.Exists(ConfigFile(id))) return true;
                if (p.StartsWith("dir:") && Directory.Exists(Path.Combine(Home, p.Substring(4)))) return true;
                if (p.StartsWith("path:") && OnPath(p.Substring(5))) return true;
            }
            return false;
        }

        static bool OnPath(string name)
        {
            foreach (var dir in (Environment.GetEnvironmentVariable("PATH") ?? "").Split(';'))
            {
                if (dir.Trim().Length == 0) continue;
                foreach (var ext in new[] { ".cmd", ".exe", ".ps1" })
                {
                    try { if (File.Exists(Path.Combine(dir.Trim(), name + ext))) return true; }
                    catch (ArgumentException) { }
                }
            }
            return false;
        }

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
        static extern int GetShortPathName(string longPath, StringBuilder shortPath, int size);

        // 8.3 path: no quotes for Codex
        internal static string Exe()
        {
            string path = System.Reflection.Assembly.GetEntryAssembly().Location;
            if (path.IndexOf(' ') < 0) return path;
            var sb = new StringBuilder(520);
            if (GetShortPathName(path, sb, sb.Capacity) > 0 && sb.ToString().IndexOf(' ') < 0) return sb.ToString();
            return "\"" + path + "\"";
        }

        // linux: relay prefix on Linux; null: Windows
        internal static string Command(AgentKind k, AgentHook h, string linux)
        {
            return Fill(linux != null ? k.LinuxCmd : h.Cmd ?? k.Cmd, k, h, linux);
        }

        static string Fill(string template, AgentKind k, AgentHook h, string linux)
        {
            string exe = linux ?? Exe();
            var vars = new Dictionary<string, string>
            {
                { "exe", exe }, { "fwd", exe.Replace('\\', '/') }, { "id", k.Id }, { "ev", h.Event },
                { "relay", exe + " --relay " + k.Id }, { "reply", h.Reply ? " --reply" : "" },
            };
            return AgentKinds.Expand(template, vars);
        }

        // Rewrite stale Antigravity hooks
        public static void Refresh()
        {
            try
            {
                // Gemini CLI dropped: clear its old Tepi hooks
                string gem = ConfigFile("gemini");
                if (File.Exists(gem) && File.ReadAllText(gem).Contains("--relay gemini")) Remove("gemini");
                var root = HookSetup.Load(ConfigFile("antigravity"));
                if (root != null && root.ContainsKey("tepi") && !Installed("antigravity")) Install("antigravity");
                if (Installed("antigravity") && new Settings().GetBool(StatusSetup.AgentsKey, true)) StatusSetup.AgyInstall();
            }
            catch (Exception ex) { Log.Write("agent refresh: " + ex.Message); }
        }

        static Dictionary<string, object> Handler(AgentKind k, AgentHook h, string linux)
        {
            var d = new Dictionary<string, object>();
            for (int i = 0; i + 1 < k.Handler.Length; i += 2)
            {
                object v = k.Handler[i + 1];
                if ("$cmd".Equals(v)) v = Command(k, h, linux);
                else if ("$bash".Equals(v)) v = linux != null ? Command(k, h, linux) : Fill(k.Bash, k, h, null);
                else if ("$timeout".Equals(v)) v = h.Reply ? k.ReplyTimeout : k.Timeout;
                d[(string)k.Handler[i]] = v;
            }
            return d;
        }

        static bool IsOurs(object handler, string id)
        {
            foreach (var key in new[] { "command", "powershell", "bash" })
                if (Json.Str(handler, key).Contains(" --relay " + id)) return true;
            return false;
        }

        static Dictionary<string, object> Events(AgentKind k, Dictionary<string, object> root)
        {
            return k.Group.Length == 0 ? root : Json.Obj(root, k.Group);
        }

        public static bool Installed(string id) { return Installed(AgentKinds.Find(id), ConfigFile(id), null); }

        internal static bool Installed(AgentKind k, string file, string linux)
        {
            var root = HookSetup.Load(file);
            if (root == null) return false;
            var events = Events(k, root);
            if (events == null) return false;
            foreach (var h in k.Hooks)
            {
                bool found = false;
                foreach (var item in HookSetup.AsList(HookSetup.Get(events, h.Event)))
                {
                    bool flat = k.FlatAll || (k.FlatPlain && !h.Tool);
                    var handlers = flat ? new[] { item } : HookSetup.AsList(HookSetup.Get(item, "hooks"));
                    foreach (var x in handlers)
                        if (Json.Str(x, k.CmdKey) == Command(k, h, linux)) found = true;
                }
                if (!found) return false;
            }
            return true;
        }

        public static string Install(string id)
        {
            var k = AgentKinds.Find(id);
            string file = ConfigFile(id);
            if (k.NeedDir != null && !Directory.Exists(Path.GetDirectoryName(file))) return Lang.T(k.NeedDir);
            // cmd would read these as operators
            if (Exe().IndexOfAny("&|<>^%".ToCharArray()) >= 0) return Lang.T("Pindahkan Tepi.exe ke folder tanpa & | < > ^ %");
            if (k.NoQuote && Exe().IndexOf('"') >= 0) return Lang.T("Pindahkan Tepi.exe ke folder tanpa spasi");
            string err = Write(k, file, null);
            // Quota comes through its status line
            if (err == null && id == "antigravity" && new Settings().GetBool(StatusSetup.AgentsKey, true)) StatusSetup.AgyInstall();
            return err;
        }

        internal static string Write(AgentKind k, string file, string linux)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            var root = File.Exists(file) ? HookSetup.Load(file) : new Dictionary<string, object>();
            if (root == null) return Path.GetFileName(file) + Lang.T(" tidak terbaca");
            HookSetup.Backup(file);
            if (k.Seed != null)
                for (int i = 0; i + 1 < k.Seed.Length; i += 2)
                    if (!root.ContainsKey((string)k.Seed[i])) root[(string)k.Seed[i]] = k.Seed[i + 1];
            if (k.Whole)
            {
                // Named group: replaced whole
                var group = new Dictionary<string, object>();
                foreach (var h in k.Hooks)
                {
                    object handler = Handler(k, h, linux);
                    bool flat = k.FlatAll || (k.FlatPlain && !h.Tool);
                    group[h.Event] = new List<object> { flat ? handler : new Dictionary<string, object> { { "matcher", k.Matcher }, { "hooks", new List<object> { handler } } } };
                }
                root[k.Group] = group;
            }
            else
            {
                var hooks = Events(k, root);
                if (hooks == null) root[k.Group] = hooks = new Dictionary<string, object>();
                foreach (var h in k.Hooks)
                {
                    var groups = Strip(k, hooks, h.Event);
                    if (k.FlatAll) { groups.Add(Handler(k, h, linux)); hooks[h.Event] = groups; continue; }
                    var entry = new Dictionary<string, object>();
                    if (h.Tool && k.Matcher != null) entry["matcher"] = k.Matcher;
                    entry["hooks"] = new List<object> { Handler(k, h, linux) };
                    groups.Add(entry);
                    hooks[h.Event] = groups;
                }
            }
            HookSetup.Save(file, root);
            return null;
        }

        public static void Remove(string id)
        {
            var k = AgentKinds.Find(id);
            Erase(k, ConfigFile(id));
            if (id == "antigravity") StatusSetup.AgyRemove();
        }

        internal static void Erase(AgentKind k, string file)
        {
            var root = HookSetup.Load(file);
            if (root == null) return;
            HookSetup.Backup(file);
            if (k.Whole) root.Remove(k.Group);
            else
            {
                var hooks = Events(k, root);
                if (hooks == null) return;
                foreach (var h in k.Hooks)
                {
                    if (!hooks.ContainsKey(h.Event)) continue;
                    var groups = Strip(k, hooks, h.Event);
                    if (groups.Count == 0) hooks.Remove(h.Event);
                    else hooks[h.Event] = groups;
                }
                if (hooks.Count == 0 && k.Group.Length > 0) root.Remove(k.Group);
            }
            // Leave shared settings files in place
            if (OnlySeed(k, root) && !k.KeepFile) File.Delete(file);
            else HookSetup.Save(file, root);
        }

        static bool OnlySeed(AgentKind k, Dictionary<string, object> root)
        {
            int seeded = 0;
            if (k.Seed != null)
                for (int i = 0; i + 1 < k.Seed.Length; i += 2)
                    if (root.ContainsKey((string)k.Seed[i])) seeded++;
            return root.Count == seeded;
        }

        static List<object> Strip(AgentKind k, Dictionary<string, object> hooks, string ev)
        {
            var kept = new List<object>();
            foreach (var gr in HookSetup.AsList(HookSetup.Get(hooks, ev)))
            {
                bool ours = k.FlatAll && IsOurs(gr, k.Id);
                foreach (var x in HookSetup.AsList(HookSetup.Get(gr, "hooks")))
                    if (IsOurs(x, k.Id)) ours = true;
                if (!ours) kept.Add(gr);
            }
            return kept;
        }
    }
}
