using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace Tepi
{
    // Ready-made profiles with one undo
    partial class Island
    {
        sealed class Profile
        {
            public string Id, Name, Note;
            public char Glyph;
            // Key, value, key, value
            public string[] Pairs;
        }

        static readonly Profile[] Profiles =
        {
            new Profile
            {
                Id = "minimal", Name = "Minimal", Glyph = '\uE8A0',
                Note = "Island saja, empat tab, tanpa Dock dan visualizer",
                Pairs = new[]
                {
                    "desk", "biasa", "dockbar.on", "0", "material", "solid", "accent", "", "visualizer", "0",
                    "island.follow", "0", "eyes.beat", "0", "idle.left", "", "idle.right", "", "idle.screen", "0", "clipboard", "0",
                    "panel.tabs", "home,music,shelf,control", "panel.first", "", "home.cards", "media,timer,messages,shelf", "mini", "auto",
                },
            },
            new Profile
            {
                Id = "kuliah", Name = "Kuliah", Glyph = '\uE7BE',
                Note = "Tab Kuliah dan Pengingat di depan, hitung mundur ujian",
                Pairs = new[]
                {
                    "panel.tabs", "home,class,remind,music,messages,shelf,control,convert,suara", "panel.first", "home",
                    "home.cards", "class,timer,messages,media,shelf", "class.island", "1", "idle.left", "date", "idle.right", "countdown", "accent", "#4C8DFF",
                },
            },
            new Profile
            {
                Id = "coding", Name = "Coding", Glyph = '\uE756',
                Note = "Tab Agen dibuka pertama, riwayat clipboard nyala",
                Pairs = new[]
                {
                    "panel.tabs", "home,agents,music,messages,shelf,control,convert,suara", "panel.first", "agents",
                    "home.cards", "agents,quota,timer,media,messages,shelf", "clipboard", "1", "accent", "#3DD68C",
                },
            },
            new Profile
            {
                Id = "lengkap", Name = "Lengkap", Glyph = '\uE90E',
                Note = "Dock dengan widget, semua tab dan kartu, visualizer",
                Pairs = new[]
                {
                    "dockbar.on", "1", "dockbar.w.clock", "1", "dockbar.w.media", "1", "dockbar.w.ai", "1", "dockbar.w.timer", "1", "dockbar.w.weather", "1", "dockbar.w.battery", "1",
                    "panel.tabs", DefaultTabs, "panel.first", "", "home.cards", "quota,media,agents,timer,class,messages,shelf,weather,battery,clips,pray",
                    "visualizer", "1", "lyrics", "1", "island.eyes", "1", "island.follow", "1", "material", "liquid", "clipboard", "1",
                },
            },
        };

        static Profile FindProfile(string id)
        {
            foreach (var p in Profiles) if (p.Id == id) return p;
            return null;
        }

        static string ProfilePath { get { return Path.Combine(Settings.Dir, "profil-sebelum.ini"); } }

        // Keys a profile may change
        HashSet<string> ProfileTouches()
        {
            var keys = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "desk", "desk.prev" };
            foreach (var k in DeskKeys) keys.Add(k);
            foreach (var p in Profiles)
                for (int i = 0; i < p.Pairs.Length; i += 2) keys.Add(p.Pairs[i]);
            foreach (var k in settings.Keys()) if (k.StartsWith("dockbar.", StringComparison.OrdinalIgnoreCase)) keys.Add(k);
            return keys;
        }

        public void ApplyProfile(string id)
        {
            var pr = FindProfile(id);
            if (pr == null) return;
            var touched = ProfileTouches();
            // Snapshot: export plus non-portable keys
            ExportSettings(ProfilePath);
            var sb = new StringBuilder();
            var absent = new List<string>();
            foreach (var k in touched)
            {
                if (settings.Get(k, null) == null) absent.Add(k);
                else if (!IsPortable(k)) sb.Append(k).Append('=').Append(settings.Get(k, "")).Append("\r\n");
            }
            sb.Append("# kosong ").Append(string.Join(",", absent.ToArray())).Append("\r\n");
            sb.Append("# profil ").Append(pr.Id).Append("\r\n");
            File.AppendAllText(ProfilePath, sb.ToString(), new UTF8Encoding(false));
            for (int i = 0; i < pr.Pairs.Length; i += 2)
            {
                string k = pr.Pairs[i], v = pr.Pairs[i + 1];
                // Desk switch restores its saved Dock
                if (k == "desk") { if (v != "bar" && TopBarOn) SetDesk(false); continue; }
                settings.Set(k, v);
            }
            settings.Save();
            ApplyProfileLive();
        }

        // Profile the undo file holds, or null
        string UndoProfileId()
        {
            try
            {
                if (!File.Exists(ProfilePath)) return null;
                foreach (var line in File.ReadAllLines(ProfilePath, Encoding.UTF8))
                    if (line.StartsWith("# profil ", StringComparison.Ordinal)) return line.Substring(9).Trim();
            }
            catch (Exception ex) { Log.Write("profil: " + ex.Message); }
            return null;
        }

        public void UndoProfile()
        {
            var saved = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            var absent = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                foreach (var raw in File.ReadAllLines(ProfilePath, Encoding.UTF8))
                {
                    if (raw.StartsWith("# kosong ", StringComparison.Ordinal))
                    {
                        foreach (var k in raw.Substring(9).Split(',')) if (k.Trim().Length > 0) absent.Add(k.Trim());
                        continue;
                    }
                    string key, value;
                    if (Settings.ParseLine(raw, out key, out value)) saved[key] = value;
                }
            }
            catch (Exception ex) { Log.Write("profil undo: " + ex.Message); return; }
            foreach (var k in ProfileTouches())
            {
                string v;
                if (saved.TryGetValue(k, out v)) settings.Set(k, v);
                else if (absent.Contains(k) || k.StartsWith("dockbar.", StringComparison.OrdinalIgnoreCase)) settings.Remove(k);
            }
            settings.Save();
            try { File.Delete(ProfilePath); } catch (Exception) { }
            ApplyProfileLive();
        }

        // Apply live without writing settings
        void ApplyProfileLive()
        {
            LoadLayout();
            Ink.SetAccent(settings.Get("accent", ""));
            albumAccentFor = null;
            albumTinted = false;
            AlbumAccent();
            ApplyGlass();
            ResetFrost();
            ApplyClips();
            miniForce = 0;
            miniPeek = false;
            CheckMiniAuto();
            ApplyDock();
            if (prefs != null && !prefs.IsDisposed) prefs.Relayout();
            Kick();
        }

        // Once, after the first-run tour
        void OfferProfiles()
        {
            if (settings.GetBool("profile.offered", false)) return;
            settings.Set("profile.offered", true);
            settings.Save();
            var card = new ProfileCard(this);
            IntPtr made = card.Handle;
            int cx = monitorPx.Left + monitorPx.Width / 2;
            int y = Math.Min(lastTop + (int)((shell.Y + Math.Max(sh.Target, 30) + 14) * scale), monitorPx.Bottom - card.Height - 60);
            card.Location = new Point(Math.Max(monitorPx.Left + 12, cx - card.Width / 2), y);
            card.Show();
            Native.SetForegroundWindow(made);
        }

        partial class PrefsWindow
        {
            // Dasar › Profil sub page
            void ProfileRows(Action<KitRow> add, Action<string> cap)
            {
                foreach (var pr in Profiles)
                {
                    var p = pr;
                    var r = Row(Lang.T(p.Name), Lang.T(p.Note), Button(Lang.T("Pakai"), false, delegate { island.ApplyProfile(p.Id); BeginInvoke(new Action(Relayout)); }));
                    r.Glyph = p.Glyph;
                    add(r);
                }
                string last = island.UndoProfileId();
                var was = last == null ? null : FindProfile(last);
                if (was == null) return;
                var undo = Row(Lang.T("Urungkan profil"), Lang.F("Kembali ke pengaturan sebelum profil {0}", Lang.T(was.Name)), Button(Lang.T("Urungkan"), false, delegate { island.UndoProfile(); BeginInvoke(new Action(Relayout)); }));
                undo.Glyph = '\uE7A7';
                add(undo);
                if (was.Id == "lengkap" && !island.TopBarOn)
                {
                    var bar = Row(Lang.T("Bar atas"), Lang.T("Menggantikan taskbar Windows: Start, tray, dan jam pindah ke Dock dan bar"), Button(Lang.T("Pakai bar atas"), false, delegate { island.SetDesk(true); BeginInvoke(new Action(Relayout)); }));
                    bar.Glyph = '\uE737';
                    add(bar);
                }
            }
        }

        // First-run choice under the island
        sealed class ProfileCard : KitWindow
        {
            readonly Island isle;
            readonly Label title = new Label(), body = new Label();
            readonly List<KitButton> picks = new List<KitButton>();
            readonly List<Label> notes = new List<Label>();
            readonly KitButton skip = new KitButton(), undo = new KitButton(), bar = new KitButton(), done = new KitButton();
            Profile chosen;
            bool barTaken;

            public ProfileCard(Island isle)
            {
                this.isle = isle;
                Text = Lang.T("Pilih profil");
                FormBorderStyle = FormBorderStyle.None;
                ShowInTaskbar = false;
                TopMost = true;
                StartPosition = FormStartPosition.Manual;
                foreach (var l in new[] { title, body }) { l.AutoSize = true; l.UseMnemonic = false; Controls.Add(l); }
                foreach (var pr in Profiles)
                {
                    var p = pr;
                    var b = new KitButton { Text = Lang.T(p.Name) };
                    b.Click += delegate { Pick(p); };
                    var n = new Label { AutoSize = true, UseMnemonic = false, Text = Lang.T(p.Note) };
                    picks.Add(b);
                    notes.Add(n);
                    Controls.Add(b);
                    Controls.Add(n);
                }
                skip.Click += delegate { Close(); };
                done.Click += delegate { Close(); };
                done.Primary = true;
                undo.Click += delegate { isle.UndoProfile(); chosen = null; Relayout(); };
                bar.Click += delegate { isle.SetDesk(true); barTaken = true; body.Text = Lang.T("Bar atas dipakai. Taskbar Windows kembali saat bar atas dimatikan di Pengaturan › Dock."); Relayout(); };
                foreach (var b in new[] { skip, undo, bar, done }) Controls.Add(b);
            }

            [DllImport("user32.dll")] static extern bool ReleaseCapture();
            [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr h, int msg, IntPtr w, IntPtr l);

            protected override CreateParams CreateParams
            {
                get { var cp = base.CreateParams; cp.ClassStyle |= 0x20000; return cp; }
            }

            protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); Relayout(); }

            protected override void OnMouseDown(MouseEventArgs e)
            {
                base.OnMouseDown(e);
                if (e.Button != MouseButtons.Left) return;
                ReleaseCapture();
                SendMessage(Handle, 0xA1, (IntPtr)2, IntPtr.Zero);
            }

            void Pick(Profile p)
            {
                isle.ApplyProfile(p.Id);
                chosen = p;
                body.Text = Lang.F("Profil {0} dipakai. Bisa diganti atau diurungkan di Pengaturan › Dasar › Profil.", Lang.T(p.Name));
                if (p.Id == "lengkap" && !isle.TopBarOn) body.Text += " " + Lang.T("Bar atas menggantikan taskbar Windows, jadi hanya dipasang kalau dipilih.");
                Relayout();
            }

            public override void Relayout()
            {
                float s = Ui;
                Func<float, int> u = v => (int)Math.Round(v * s);
                BackColor = KitInk.Window;
                Native.DarkFrame(Handle, !Ink.Light);
                int pad = u(24), w = u(460), inner = w - pad * 2;
                title.Text = chosen == null ? Lang.T("Pilih profil") : Lang.T(chosen.Name);
                if (chosen == null) body.Text = Lang.T("Tab, kartu Ringkasan, dan tampilan diatur sekaligus. Akun, integrasi, dan pintasan tidak diubah.");
                title.Font = UiFont(20f);
                title.ForeColor = KitInk.Text;
                body.Font = UiFont(13f);
                body.ForeColor = KitInk.Sub;
                body.MaximumSize = new Size(inner, 0);
                foreach (var l in new[] { title, body }) l.BackColor = KitInk.Window;
                title.Location = new Point(pad - u(2), u(22));
                body.Location = new Point(pad, title.Bottom + u(6));
                int y = body.Bottom + u(16), btnH = u(30), btnW = u(104);
                for (int i = 0; i < picks.Count; i++)
                {
                    var b = picks[i];
                    var n = notes[i];
                    b.Visible = n.Visible = chosen == null;
                    if (chosen != null) continue;
                    b.Font = UiFont(12.5f);
                    b.Size = new Size(btnW, btnH);
                    n.Font = UiFont(12f);
                    n.ForeColor = KitInk.Sub;
                    n.BackColor = KitInk.Window;
                    n.MaximumSize = new Size(inner - btnW - u(12), 0);
                    b.Location = new Point(pad, y);
                    n.Location = new Point(pad + btnW + u(12), y + u(6));
                    y = Math.Max(b.Bottom, n.Bottom) + u(10);
                }
                skip.Text = Lang.T("Lewati");
                undo.Text = Lang.T("Urungkan");
                bar.Text = Lang.T("Pakai bar atas");
                done.Text = Lang.T("Selesai");
                skip.Visible = chosen == null;
                undo.Visible = done.Visible = chosen != null;
                bar.Visible = !barTaken && chosen != null && chosen.Id == "lengkap" && !isle.TopBarOn;
                int by = y + u(10);
                foreach (var b in new[] { skip, undo, bar, done })
                {
                    b.Font = UiFont(12.5f);
                    b.Size = new Size(TextRenderer.MeasureText(b.Text, b.Font).Width + u(32), btnH);
                    b.Top = by;
                }
                skip.Left = pad;
                done.Left = w - u(16) - done.Width;
                undo.Left = done.Left - u(8) - undo.Width;
                bar.Left = pad;
                ClientSize = new Size(w, by + btnH + u(16));
                Invalidate(true);
            }
        }
    }
}
