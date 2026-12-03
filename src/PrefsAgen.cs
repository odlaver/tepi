using System;
using System.Collections.Generic;
using System.Threading;
using System.Windows.Forms;

namespace Tepi
{
    // Settings › Agen: history, WSL, SSH
    partial class Island
    {
        partial class PrefsWindow
        {
            List<string> wslFound;
            bool wslBusy;
            AgentHistory historyData;
            DateTime historyAt;

            void AgentHistoryRows(Action<KitRow> add)
            {
                var history = Row(Lang.T("Riwayat agent"), Lang.T("Sesi, lama kerja, berkas, dan kuota 7 hari dari log sesi; dibaca saat halaman ini dibuka, tidak disimpan"),
                    Switch("agent.history", false, on => { settings.Set("agent.history", on); settings.Save(); BeginInvoke(new Action(Relayout)); }));
                history.Glyph = '\uE81C';
                add(history);
                if (settings.GetBool("agent.history", false))
                {
                    // Rebuilds within 2 min reuse it; gone with the window
                    var ready = historyData != null && (DateTime.UtcNow - historyAt).TotalMinutes < 2 ? historyData : null;
                    add(new AgentHistoryRow(Settings.Home, ready, h => { historyData = h; historyAt = DateTime.UtcNow; }) { Height = (int)(284 * Ui) });
                }
                else historyData = null;
            }

            // Agen › WSL dan SSH
            void AgentRemoteRows(Action<KitRow> add)
            {
                var linked = AgentWsl.Linked(settings);
                foreach (var distro in linked)
                {
                    string d = distro, status = AgentWsl.Status(d);
                    var row = Row(d, status.Length > 0 ? Lang.F("WSL · {0}", status) : Lang.T("WSL · hook tidak ditemukan"), Button(Lang.T("Lepas"), false, delegate { WslRemove(d); }));
                    row.Glyph = '\uE756';
                    add(row);
                }
                if (wslFound != null)
                    foreach (var distro in wslFound)
                    {
                        if (linked.Contains(distro)) continue;
                        string d = distro;
                        var row = Row(d, Lang.T("Hook memanggil Tepi.exe lewat interop WSL"), Button(Lang.T("Pasang di WSL"), true, delegate { WslInstall(d); }));
                        row.Glyph = '\uE756';
                        add(row);
                    }
                string note = wslBusy ? Lang.T("Mencari distro…") : wslFound != null && wslFound.Count == 0 ? Lang.T("Tidak ada distro WSL") : Lang.T("Claude Code, Codex, dan Factory Droid di dalam distro");
                var find = Row(Lang.T("Agent di WSL"), note, Button(Lang.T("Cari distro"), false, WslFind));
                find.Glyph = '\uE756';
                find.Field.Enabled = !wslBusy;
                add(find);
                int port = island.hub != null ? island.hub.Port : settings.GetInt("agent.port", 47821);
                var ssh = Row(Lang.T("Agent lewat SSH"), Lang.F("Skrip relay dan perintah ssh -R ke port {0}", port), Button(Lang.T("Buat skrip"), false, delegate
                {
                    try { ShellApp.Open(AgentSsh.Make(port, settings.Get("agent.token", ""))); }
                    catch (Exception ex) { Log.Write("ssh relay: " + ex.Message); island.ShowFail(Ink.IcoTerminal, Lang.T("Skrip gagal dibuat"), Fmt.OneLine(ex.Message, 60), true); }
                }));
                ssh.Glyph = '\uE774';
                add(ssh);
            }

            // wsl.exe can take seconds: off the UI thread
            void WslFind()
            {
                if (wslBusy) return;
                wslBusy = true;
                Relayout();
                new Thread(delegate ()
                {
                    var list = AgentWsl.Distros();
                    try { BeginInvoke(new Action(delegate { wslFound = list; wslBusy = false; Relayout(); })); }
                    catch (InvalidOperationException) { }
                }) { IsBackground = true, Name = "wsl list" }.Start();
            }

            void WslInstall(string distro)
            {
                string done, err;
                try { err = AgentWsl.Install(distro, out done); }
                catch (Exception ex) { Log.Write("wsl install: " + ex.Message); err = Fmt.OneLine(ex.Message, 60); done = ""; }
                if (err != null) island.ShowFail(Ink.IcoTerminal, Lang.T("Belum terhubung"), err, true);
                else
                {
                    var list = AgentWsl.Linked(settings);
                    if (!list.Contains(distro)) list.Add(distro);
                    settings.Set(AgentWsl.Key, string.Join("|", list.ToArray()));
                    settings.Save();
                    island.ShowOk(Ink.IcoTerminal, Lang.F("{0} terhubung", distro), done, true);
                }
                Relayout();
            }

            void WslRemove(string distro)
            {
                try { AgentWsl.Remove(distro); }
                catch (Exception ex) { Log.Write("wsl remove: " + ex.Message); }
                var list = AgentWsl.Linked(settings);
                list.Remove(distro);
                settings.Set(AgentWsl.Key, string.Join("|", list.ToArray()));
                settings.Save();
                island.ShowInfo(Ink.IcoTerminal, distro + Lang.T(" dilepas"), Lang.T("hook Tepi dihapus"), true);
                Relayout();
            }
        }
    }
}
