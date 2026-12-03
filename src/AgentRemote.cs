using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;

namespace Tepi
{
    // Agents inside WSL call Tepi.exe through interop
    static class AgentWsl
    {
        public const string Key = "agent.wsl";

        // \\wsl$\<distro>; test runs use a folder
        static string Root(string distro)
        {
            string fake = Environment.GetEnvironmentVariable("TEPI_WSL_ROOT");
            if (Settings.FakeHome && !string.IsNullOrEmpty(fake)) return Path.Combine(fake, distro);
            return @"\\wsl$\" + distro;
        }

        public static bool ValidName(string d)
        {
            if (string.IsNullOrEmpty(d) || d.Length > 64 || d[0] == '.') return false;
            foreach (char c in d) if (!char.IsLetterOrDigit(c) && c != '.' && c != '-' && c != '_') return false;
            return true;
        }

        // Installed distros; runs wsl.exe, call off the UI thread
        public static List<string> Distros()
        {
            var list = new List<string>();
            string fake = Environment.GetEnvironmentVariable("TEPI_WSL_LIST");
            string text = null;
            if (Settings.FakeHome && fake != null) text = fake.Replace('|', '\n');
            else
            {
                string exe = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "wsl.exe");
                if (!File.Exists(exe)) return list;
                var psi = new ProcessStartInfo(exe, "-l -q") { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, StandardOutputEncoding = Encoding.Unicode };
                try
                {
                    using (var p = Process.Start(psi))
                    {
                        var read = p.StandardOutput.ReadToEndAsync();
                        if (!p.WaitForExit(5000)) { try { p.Kill(); } catch (Exception) { } return list; }
                        if (p.ExitCode != 0) return list;
                        text = read.Result;
                    }
                }
                catch (Exception ex) { Log.Write("wsl list: " + ex.Message); return list; }
            }
            foreach (var raw in text.Split('\n'))
            {
                string d = raw.Trim().Trim('\0');
                if (ValidName(d) && !d.StartsWith("docker-desktop", StringComparison.OrdinalIgnoreCase) && !list.Contains(d)) list.Add(d);
            }
            return list;
        }

        // One [section] key from /etc/wsl.conf
        static string Conf(string root, string section, string key)
        {
            string file = Path.Combine(root, @"etc\wsl.conf"), at = "";
            try
            {
                if (!File.Exists(file)) return null;
                foreach (var raw in File.ReadAllLines(file))
                {
                    string line = raw.Trim();
                    if (line.StartsWith("[") && line.EndsWith("]")) { at = line.Substring(1, line.Length - 2).Trim().ToLowerInvariant(); continue; }
                    int eq = line.IndexOf('=');
                    if (at == section && eq > 0 && line.Substring(0, eq).Trim().ToLowerInvariant() == key)
                        return line.Substring(eq + 1).Split('#')[0].Trim().Trim('"');
                }
            }
            catch (Exception) { }
            return null;
        }

        // Linux home: default user, else the only one
        static string Home(string root)
        {
            string user = Conf(root, "user", "default");
            if (user != null && ValidName(user) && Directory.Exists(Path.Combine(root, @"home\" + user))) return Path.Combine(root, @"home\" + user);
            string homes = Path.Combine(root, "home");
            var dirs = Directory.Exists(homes) ? Directory.GetDirectories(homes) : new string[0];
            if (dirs.Length == 1) return dirs[0];
            foreach (var d in dirs)
                foreach (var k in AgentKinds.All)
                    if (k.Linux && Directory.Exists(Path.Combine(d, k.Dir))) return d;
            return dirs.Length > 0 ? dirs[0] : null;
        }

        // C:\x\Tepi.exe -> '/mnt/c/x/Tepi.exe' --relay
        internal static string Prefix(string root, string exe)
        {
            if (exe.Length < 3 || exe[1] != ':' || exe[2] != '\\' || !char.IsLetter(exe[0]) || exe.IndexOf('\'') >= 0) return null;
            string mount = Conf(root, "automount", "root") ?? "/mnt/";
            if (!mount.EndsWith("/")) mount += "/";
            if (mount.IndexOf('\'') >= 0) return null;
            return "'" + mount + char.ToLowerInvariant(exe[0]) + exe.Substring(2).Replace('\\', '/') + "' --relay";
        }

        static string ExePath() { return System.Reflection.Assembly.GetEntryAssembly().Location; }

        public static List<string> Linked(Settings s)
        {
            var list = new List<string>();
            foreach (var d in s.Get(Key, "").Split('|')) if (ValidName(d)) list.Add(d);
            return list;
        }

        // Hooks for each agent found in the distro
        public static string Install(string distro, out string done)
        {
            done = "";
            if (!ValidName(distro)) return Lang.T("Nama distro tidak valid");
            string root = Root(distro);
            if (!Directory.Exists(root)) return Lang.F("{0} tidak bisa dibuka", distro);
            string on = Conf(root, "interop", "enabled");
            if (on != null && on.ToLowerInvariant() == "false") return Lang.F("Interop WSL mati di {0}", distro);
            string prefix = Prefix(root, ExePath());
            if (prefix == null) return Lang.T("Pindahkan Tepi.exe ke drive lokal tanpa tanda kutip");
            string home = Home(root);
            if (home == null) return Lang.F("Folder home di {0} tidak ditemukan", distro);
            var names = new List<string>();
            foreach (var k in AgentKinds.All)
            {
                if (!k.Linux || !Directory.Exists(Path.Combine(home, k.Dir))) continue;
                string err = AgentSetup.Write(k, Path.Combine(Path.Combine(home, k.Dir), k.File), prefix);
                if (err != null) return err;
                names.Add(k.Label);
            }
            if (names.Count == 0) return Lang.F("Tidak ada agent di {0}", distro);
            done = string.Join(", ", names.ToArray());
            return null;
        }

        public static void Remove(string distro)
        {
            if (!ValidName(distro)) return;
            string home = Home(Root(distro));
            if (home == null) return;
            foreach (var k in AgentKinds.All)
                if (k.Linux) AgentSetup.Erase(k, Path.Combine(Path.Combine(home, k.Dir), k.File));
        }

        // Agents whose WSL hooks are in place
        public static string Status(string distro)
        {
            string root = Root(distro), home = Directory.Exists(root) ? Home(root) : null, prefix = Prefix(root, ExePath());
            if (home == null || prefix == null) return "";
            var names = new List<string>();
            foreach (var k in AgentKinds.All)
                if (k.Linux && AgentSetup.Installed(k, Path.Combine(Path.Combine(home, k.Dir), k.File), prefix)) names.Add(k.Label);
            return string.Join(", ", names.ToArray());
        }
    }

    // Agents on another machine: sh relay over ssh -R
    static class AgentSsh
    {
        public static string Folder { get { return Path.Combine(Settings.Dir, "ssh"); } }

        const string Script =
            "#!/bin/sh\n" +
            "# Tepi relay: sh tepi-relay.sh <agent> [--reply] [--event NAME] < event.json\n" +
            "agent=$1\n" +
            "[ $# -gt 0 ] && shift\n" +
            "reply=\n" +
            "event=\n" +
            "while [ $# -gt 0 ]; do\n" +
            "  case $1 in\n" +
            "    --reply) reply=1 ;;\n" +
            "    --event) shift; event=$1 ;;\n" +
            "  esac\n" +
            "  [ $# -gt 0 ] && shift\n" +
            "done\n" +
            "case $agent in ''|*[!a-z]*) exit 0 ;; esac\n" +
            "case $event in *[!A-Za-z]*) exit 0 ;; esac\n" +
            "dir=$(dirname \"$0\")\n" +
            "[ -r \"$dir/tepi-header\" ] || exit 0\n" +
            "command -v curl >/dev/null 2>&1 || exit 0\n" +
            "body=$(cat)\n" +
            "[ -n \"$body\" ] || exit 0\n" +
            "if [ -n \"$event\" ]; then\n" +
            "  rest=${body#*\\{}\n" +
            "  case $(printf '%s' \"$rest\" | tr -d ' \\t\\r\\n' | cut -c1) in\n" +
            "    '}') body=\"{\\\"hook_event_name\\\":\\\"$event\\\"$rest\" ;;\n" +
            "    *) body=\"{\\\"hook_event_name\\\":\\\"$event\\\",$rest\" ;;\n" +
            "  esac\n" +
            "fi\n" +
            "max=3\n" +
            "[ -n \"$reply\" ] && max=125\n" +
            "# Token stays in a file, off the process list\n" +
            "out=$(printf '%s' \"$body\" | curl -s -m \"$max\" --connect-timeout 1 -H 'Expect:' -H @\"$dir/tepi-header\" -H 'Content-Type: application/json' --data-binary @- \"http://127.0.0.1:${TEPI_PORT:-@PORT@}/hook/$agent\" 2>/dev/null)\n" +
            "[ -n \"$reply\" ] && printf '%s' \"$out\"\n" +
            "exit 0\n";

        public static string ScriptFor(int port) { return Script.Replace("@PORT@", port.ToString()); }

        // Script, token header, hook files, and the commands
        public static string Make(int port, string token)
        {
            string dir = Folder, tepi = Path.Combine(dir, ".tepi");
            Directory.CreateDirectory(tepi);
            var utf8 = new UTF8Encoding(false);
            File.WriteAllText(Path.Combine(tepi, "tepi-relay.sh"), ScriptFor(port), utf8);
            File.WriteAllText(Path.Combine(tepi, "tepi-header"), "X-Tepi-Token: " + token + "\n", utf8);
            var made = new List<string>();
            foreach (var k in AgentKinds.All)
            {
                if (!k.Linux) continue;
                string sub = Path.Combine(Path.Combine(dir, "hooks"), k.Dir), file = Path.Combine(sub, k.File);
                if (File.Exists(file)) File.Delete(file);
                AgentSetup.Write(k, file, "sh ~/.tepi/tepi-relay.sh");
                string bak = file + ".bak-tepi";
                if (File.Exists(bak)) File.Delete(bak);
                made.Add("~/" + k.Dir + "/" + k.File);
            }
            var sb = new StringBuilder();
            sb.Append(Lang.T("1. Di laptop, salin folder .tepi ke server:")).Append("\r\n");
            sb.Append("   scp -r \"").Append(tepi).Append("\" user@server:~/\r\n");
            sb.Append("   ssh user@server \"chmod 700 ~/.tepi && chmod 600 ~/.tepi/tepi-header\"\r\n\r\n");
            sb.Append(Lang.T("2. Gabungkan hook dari folder hooks ke berkas yang sama di server:")).Append("\r\n");
            foreach (var m in made) sb.Append("   ").Append(m).Append("\r\n");
            sb.Append("\r\n").Append(Lang.T("3. Sambungkan dengan port Tepi diteruskan balik:")).Append("\r\n");
            sb.Append("   ssh -R ").Append(port).Append(":127.0.0.1:").Append(port).Append(" user@server\r\n\r\n");
            sb.Append(Lang.T("Tanpa ssh -R, skrip diam dan agent jalan seperti biasa. Port Tepi berganti: buat skrip lagi.")).Append("\r\n");
            File.WriteAllText(Path.Combine(dir, Lang.T("cara-pakai.txt")), sb.ToString(), new UTF8Encoding(true));
            return dir;
        }
    }
}
