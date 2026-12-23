using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace Tepi
{
    // Settings pages explaining themselves
    partial class Island
    {
        partial class PrefsWindow
        {
            const int JelasLangkah = 0, JelasAntara = 1, JelasCoba = 2;

            JelasCard jelas;
            KitRedup redup;
            // Groups lit by this step
            List<Sasaran> jelasSasaran;
            Control jelasWatch;
            List<NaskahGrup> jelasGrup;
            string jelasPage, jelasNext, jelasFold;
            int jelasAt, jelasFase;
            bool jelasAll, jelasScroll, jelasMuat, jelasJeda;
            string jelasBahasa;
            // Lit area, content coordinates
            Rectangle jelasArea;
            // Tried value, to take back
            string cobaKey, cobaLama, cobaBaru;

            // Where one step points
            sealed class Sasaran
            {
                public KitGroup Group;
                // Null lights the whole group
                public List<KitRow> Rows;
            }

            // Every page, children after parents
            static List<string> JelasUrutan()
            {
                var list = new List<string>();
                foreach (var s in Sections)
                {
                    list.Add(s[0]);
                    foreach (var sub in SubPages)
                        if (sub[3] == s[0] && sub[0] != "beban" && sub[0] != "sehat") list.Add(sub[0]);
                }
                return list;
            }

            // Offered on Quick setup and Help
            KitRow JelasRow()
            {
                Lang.LoadJelas();
                string at = settings.Get("prefs.tour.di", "").Split(':')[0];
                bool stopped = JelasUrutan().Contains(at);
                return Row(Lang.T("Tur Pengaturan"), stopped ? Lang.F("Lanjut dari {0}", PlaceName(at)) : Lang.T("Dari halaman pertama sampai terakhir"),
                    Button(stopped ? Lang.T("Lanjutkan") : Lang.T("Mulai"), false, StartJelasSemua));
            }

            // Head button; extra height when below
            int TombolJelas(PageHeader head, string page, int more)
            {
                Lang.LoadPanduan();
                // Chapter pages offer their tour instead
                string bab = GuideStage && page != "panduan" && IsGuide(page) ? page.Substring(8) : null;
                int stop = bab == null ? 0 : island.ChapterAt(bab);
                var b = new TombolTeks { Text = bab == null ? Lang.T("Jelaskan halaman ini") : stop > 0 ? Lang.F("Lanjut dari langkah {0}", stop) : Lang.T("Mulai tur bagian ini") };
                int bw, title, note, h = (int)(28 * Ui), gap = (int)(12 * Ui);
                using (var f = UiFont(13f)) bw = TextRenderer.MeasureText(b.Text, f).Width + (int)(20 * Ui);
                using (var f = UiFont(24f))
                    title = TextRenderer.MeasureText(head.Crumb != null ? head.Crumb + "    " + head.Title : head.Title, f).Width + (int)(68 * Ui);
                using (var f = UiFont(13f)) note = TextRenderer.MeasureText(head.Note, f).Width + (int)(68 * Ui);
                int extra = 0;
                // No note: the title sits lower
                bool bare = head.Note.Length == 0;
                var at = new Point(head.Width - bw - (int)(2 * Ui), (int)((bare ? 16 : 4) * Ui));
                if (title * 1.08f + gap > at.X)
                {
                    at.Y = (int)(32 * Ui);
                    if (bare || head.Below || note * 1.08f + gap > at.X)
                    {
                        at = new Point((int)(58 * Ui), (int)(60 * Ui) + more);
                        extra = h + (int)(4 * Ui);
                        head.Height += extra;
                    }
                }
                b.SetBounds(at.X, at.Y, bw, h);
                b.Fired += delegate { if (bab == null) StartJelas(page); else StartGuideChapter(bab); };
                head.Controls.Add(b);
                tabFocus[bab == null ? "jelas" : "start"] = b;
                return extra;
            }

            public void StartJelas(string page) { MulaiJelas(page, false, null); }

            // Resumes where it stopped
            public void StartJelasSemua()
            {
                var at = settings.Get("prefs.tour.di", "").Split(':');
                var order = JelasUrutan();
                bool known = order.Contains(at[0]);
                MulaiJelas(known ? at[0] : order[0], true, known && at.Length > 1 ? at[1] : null);
            }

            void MulaiJelas(string page, bool all, string grup)
            {
                EndJelas(false, false);
                Lang.LoadJelas();
                Naskah.Buka();
                jelasAll = all;
                jelas = new JelasCard(this);
                Controls.Add(jelas);
                jelas.BringToFront();
                if (!MuatJelas(page, grup)) EndJelas(false, true);
            }

            // False when nothing can be shown
            bool MuatJelas(string page, string grup)
            {
                jelasPage = page;
                jelasGrup = Naskah.Halaman(IsGuide(page) ? "panduan" : page);
                jelasBahasa = settings.Get("lang", "");
                jelasFase = JelasLangkah;
                jelasAt = 0;
                jelasScroll = true;
                jelasJeda = false;
                jelasMuat = true;
                Go(page);
                jelasMuat = false;
                jelasGrup = Berurutan(jelasGrup.FindAll(g => Cari(g).Count > 0));
                if (jelasGrup.Count == 0) return false;
                jelasAt = Math.Max(0, jelasGrup.FindIndex(g => g.Grup == grup));
                CatatDi();
                LightJelas();
                jelas.FocusNext();
                return true;
            }

            // Steps follow the page downwards
            List<NaskahGrup> Berurutan(List<NaskahGrup> steps)
            {
                var sorted = new List<NaskahGrup>();
                var tops = new List<int>();
                foreach (var g in steps)
                {
                    int top = Puncak(Cari(g)), i = sorted.Count;
                    while (i > 0 && tops[i - 1] > top) i--;
                    sorted.Insert(i, g);
                    tops.Insert(i, top);
                }
                return sorted;
            }

            // Folded rows count as their group's end
            static int Puncak(List<Sasaran> targets)
            {
                var t = targets[0];
                if (t.Rows == null) return t.Group.Top;
                int top = t.Group.Height;
                foreach (var r in t.Rows) if (r.Parent == t.Group) top = Math.Min(top, r.Top);
                return t.Group.Top + top;
            }

            void CatatDi()
            {
                if (!jelasAll) return;
                settings.Set("prefs.tour.di", jelasPage + ":" + jelasGrup[jelasAt].Grup);
                settings.Save();
            }

            void KeLangkah(int at)
            {
                if (jelas == null) return;
                BalikCoba(true);
                TutupLipatan();
                jelasAt = Math.Max(0, Math.Min(jelasGrup.Count - 1, at));
                jelasFase = JelasLangkah;
                jelasScroll = true;
                CatatDi();
                if (section != jelasPage) Go(jelasPage);
                else LightJelas();
                jelas.FocusNext();
            }

            void JelasMaju()
            {
                if (jelasFase == JelasAntara)
                {
                    if (!MuatJelas(jelasNext, null)) EndJelas(false, true);
                    return;
                }
                if (jelasAt + 1 < jelasGrup.Count) { KeLangkah(jelasAt + 1); return; }
                BalikCoba(true);
                TandaiSelesai(jelasPage);
                var order = JelasUrutan();
                int at = order.IndexOf(jelasPage) + 1;
                while (jelasAll && at < order.Count && Naskah.Halaman(IsGuide(order[at]) ? "panduan" : order[at]).Count == 0) at++;
                if (!jelasAll || at >= order.Count)
                {
                    if (jelasAll) settings.Remove("prefs.tour.di");
                    EndJelas(false, true);
                    return;
                }
                TutupLipatan();
                jelasNext = order[at];
                jelasFase = JelasAntara;
                settings.Set("prefs.tour.di", jelasNext);
                settings.Save();
                LightJelas();
                jelas.FocusNext();
            }

            void TandaiSelesai(string page)
            {
                var done = new List<string>(CommaList(settings.Get("prefs.tour.bab", "")));
                if (!done.Contains(page)) done.Add(page);
                settings.Set("prefs.tour.bab", string.Join(",", done.ToArray()));
                settings.Save();
            }

            // Closing keeps the window as is
            void EndJelas(bool closing, bool rebuild)
            {
                if (jelas == null) return;
                BalikCoba(!closing);
                if (!closing) TutupLipatan();
                Awasi(null);
                jelasSasaran = null;
                if (redup != null) { if (closing) redup.Dispose(); else redup.Redakan(true); redup = null; }
                var card = jelas;
                jelas = null;
                bool keys = card.ContainsFocus && !KitInk.ByMouse;
                Controls.Remove(card);
                card.Dispose();
                jelasGrup = null;
                Naskah.Lepas();
                if (closing || IsDisposed || !IsHandleCreated) return;
                Unlight();
                if (!rebuild) return;
                Fill(Soft);
                Control back;
                if (keys && tabFocus.TryGetValue("jelas", out back)) back.Focus();
                if (!settings.GetBool("support.asked", false)) MaybeSupport();
            }

            // Window closing or Tepi quitting
            public void JelasQuit() { EndJelas(true, false); }

            void Unlight()
            {
                foreach (Control c in content.Controls)
                {
                    var g = c as KitGroup;
                    if (g == null || !g.Lit) continue;
                    g.Lit = false;
                    g.Mark = Rectangle.Empty;
                    g.Invalidate(true);
                }
            }

            // Rows shown or folded away
            static List<KitRow> BarisDari(KitGroup g)
            {
                var list = new List<KitRow>();
                foreach (Control c in g.Controls)
                {
                    var r = c as KitRow;
                    if (r == null || r is KitTurunan) continue;
                    list.Add(r);
                    var fold = r as KitLipat;
                    if (fold == null || fold.Expanded) continue;
                    foreach (var b in fold.Body) if (b is KitRow) list.Add((KitRow)b);
                }
                return list;
            }

            // "{0}" stands for any number
            static bool Judul(string title, string pattern)
            {
                int k = pattern.IndexOf("{0}", StringComparison.Ordinal);
                if (k < 0) return title == pattern;
                string head = pattern.Substring(0, k), end = pattern.Substring(k + 3);
                return title.Length > head.Length + end.Length && title.StartsWith(head, StringComparison.Ordinal) && title.EndsWith(end, StringComparison.Ordinal);
            }

            static bool Diminta(string title, string[] wanted)
            {
                foreach (var w in wanted) if (Judul(title, Lang.T(w))) return true;
                return false;
            }

            // Rows, hidden rows' parent, then caption
            List<Sasaran> Cari(NaskahGrup step)
            {
                var found = new List<Sasaran>();
                var groups = new List<KitGroup>();
                var captions = new List<string>();
                string cap = null;
                foreach (Control c in content.Controls)
                {
                    var l = c as Label;
                    if (l != null) { cap = l.Text; continue; }
                    var g = c as KitGroup;
                    if (g == null) continue;
                    if (!(g.Controls.Count == 1 && g.Controls[0] is KitKaki)) { groups.Add(g); captions.Add(cap); }
                    cap = null;
                }
                bool whole = step.Rows.Length == 1 && step.Rows[0] == "*";
                if (!whole)
                {
                    // Repeated names keep their first group
                    var taken = new List<string>();
                    foreach (var g in groups)
                    {
                        var all = BarisDari(g);
                        var hits = all.FindAll(r => !taken.Contains(r.Title) && Diminta(r.Title, step.Rows));
                        if (hits.Count > 0) found.Add(new Sasaran { Group = g, Rows = hits });
                        foreach (var r in all) taken.Add(r.Title);
                        foreach (Control c in g.Controls) if (c is KitTurunan) taken.AddRange(((KitTurunan)c).Names);
                    }
                    if (found.Count > 0) return found;
                    foreach (var g in groups)
                        foreach (Control c in g.Controls)
                        {
                            var t = c as KitTurunan;
                            if (t != null && Array.Exists(t.Names, n => Diminta(n, step.Rows))) { found.Add(new Sasaran { Group = g }); return found; }
                        }
                }
                int at = captions.IndexOf(Lang.T(step.Grup));
                if (at < 0 && step.Grup == "Lanjutan") at = groups.FindIndex(g => BarisDari(g).Exists(r => r is KitLipat));
                if (at < 0 && whole && step.Grup == "Lainnya")
                    for (int i = groups.Count - 1; i > 0 && at < 0; i--)
                        if (captions[i] == null && !BarisDari(groups[i]).Exists(r => r is KitLipat)) at = i;
                // One step lights the whole page
                if (at < 0 && whole && Naskah.Halaman(step.Page).Count == 1) { foreach (var g in groups) found.Add(new Sasaran { Group = g }); return found; }
                if (at < 0 && whole && groups.Count > 0 && captions[0] == null) at = 0;
                if (at >= 0) found.Add(new Sasaran { Group = groups[at] });
                return found;
            }

            // Opens the fold the step needs
            void BukaLipatan(List<Sasaran> targets)
            {
                foreach (var t in targets)
                {
                    foreach (Control c in t.Group.Controls)
                    {
                        var fold = c as KitLipat;
                        if (fold == null || fold.Expanded || fold.Guide) continue;
                        if (t.Rows == null ? t.Group.Controls.Count > 1 : !t.Rows.Exists(r => fold.Body.Contains(r))) continue;
                        jelasFold = fold.Id;
                        SetFold(fold, true, false);
                        return;
                    }
                }
            }

            // Only folds this opened
            void TutupLipatan()
            {
                if (jelasFold == null) return;
                string id = jelasFold;
                jelasFold = null;
                foreach (Control g in content.Controls)
                    foreach (Control c in g.Controls)
                    {
                        var fold = c as KitLipat;
                        if (fold != null && fold.Id == id && fold.Expanded) { SetFold(fold, false, false); return; }
                    }
                openFolds.Remove(id);
            }

            // Ring the step, after each build
            void LightJelas()
            {
                if (jelas == null || jelasMuat) return;
                Unlight();
                Awasi(null);
                jelasArea = Rectangle.Empty;
                jelasJeda = jelasFase != JelasAntara && section != jelasPage;
                // Coming back scrolls to the step
                if (jelasJeda) jelasScroll = true;
                var targets = new List<Sasaran>();
                if (jelasFase != JelasAntara && !jelasJeda)
                {
                    var step = jelasGrup[jelasAt];
                    targets = Cari(step);
                    BukaLipatan(targets);
                    foreach (var t in targets)
                    {
                        var part = Rectangle.Empty;
                        if (t.Rows != null)
                            foreach (var r in t.Rows)
                                if (r.Parent == t.Group) part = part.IsEmpty ? r.Bounds : Rectangle.Union(part, r.Bounds);
                        t.Group.Lit = true;
                        t.Group.Mark = part.Height >= t.Group.Height ? Rectangle.Empty : part;
                        t.Group.Invalidate(true);
                    }
                }
                TeksJelas();
                if (targets.Count == 0) { if (redup != null) redup.Redakan(false); PlaceJelas(); return; }
                PlaceJelas();
                jelasArea = Daerah(targets);
                GulirJelas(jelasScroll);
                jelasScroll = false;
                jelasArea = Daerah(targets);
                jelasSasaran = targets;
                Awasi(targets[targets.Count - 1].Group);
                Redupkan(false);
            }

            // The card stays above a page change
            KitVeil Selubung(KitVeil running)
            {
                var v = KitVeil.Begin(content, running);
                if (jelas != null) jelas.BringToFront();
                return v;
            }

            // Lit rows end up above the card
            void GulirJelas(bool move)
            {
                int now = -content.AutoScrollPosition.Y, top = jelasArea.Top + now, high = jelasArea.Height;
                int free = jelas.Top - content.Top - (int)(12 * Ui), to = 0;
                if (top + high > free)
                {
                    to = top + high - free;
                    // Barely too tall: drop the caption
                    if (to > top - (int)(8 * Ui)) to = Math.Max(0, top - (int)((high - free < (int)(40 * Ui) ? 8 : 46) * Ui));
                }
                if (tail != null && !tail.IsDisposed)
                    tail.Height = Math.Max(jelas.Height + (int)(40 * Ui), to + content.ClientSize.Height - (tail.Top + now));
                content.AutoScrollPosition = new Point(0, move ? to : now);
            }

            static Rectangle Bagian(Sasaran t)
            {
                var r = t.Group.Mark;
                if (r.IsEmpty) return t.Group.Bounds;
                r.Offset(t.Group.Location);
                return r;
            }

            static Rectangle Daerah(List<Sasaran> targets)
            {
                var all = Rectangle.Empty;
                foreach (var t in targets) all = all.IsEmpty ? Bagian(t) : Rectangle.Union(all, Bagian(t));
                return all;
            }

            // Last lit group: the others moved first
            void Awasi(Control c)
            {
                if (jelasWatch != null) jelasWatch.LocationChanged -= Bergeser;
                jelasWatch = c;
                if (c != null) c.LocationChanged += Bergeser;
            }

            // The hole scrolls with its rows
            void Bergeser(object sender, EventArgs e)
            {
                if (redup == null) return;
                if (jelas == null) { StageDim(true); return; }
                if (jelasSasaran == null) return;
                jelasArea = Daerah(jelasSasaran);
                Redupkan(true);
            }

            // Window dimmed around step and card
            void Redupkan(bool follow)
            {
                if (jelas == null || jelasSasaran == null || jelasArea.IsEmpty || !KitRedup.Aktif || SystemInformation.HighContrast || !Visible) { if (redup != null) redup.Padam(); return; }
                var holes = jelasSasaran.ConvertAll(t =>
                {
                    var r = Rectangle.Intersect(Bagian(t), new Rectangle(Point.Empty, content.ClientSize));
                    r.Offset(content.Location);
                    return r;
                });
                holes.Add(jelas.Bounds);
                KitRedup.Sorot(ref redup, this, holes.ToArray(), (int)(12 * Ui), follow);
            }

            // Bottom; over the sidebar if narrow
            void PlaceJelas()
            {
                if (jelas == null) return;
                int m = (int)(16 * Ui), right = content.Left + (int)(28 * Ui) + rowW;
                int w = Math.Min(right - m, Math.Max((int)(560 * Ui), Math.Min((int)(720 * Ui), rowW))), h = jelas.Wanted(w);
                jelas.Bounds = new Rectangle(right - w, ClientSize.Height - h - m, w, h);
            }

            protected override void OnMove(EventArgs e)
            {
                base.OnMove(e);
                if (redup == null || !redup.Visible) return;
                if (jelas == null) StageDim(); else Redupkan(false);
            }

            protected override void OnFormClosing(FormClosingEventArgs e)
            {
                base.OnFormClosing(e);
                if (!e.Cancel) JelasQuit();
            }

            // Card text, current language
            void TeksJelas()
            {
                if (jelas == null || jelasGrup == null) return;
                // Steps follow a language switch
                if (jelasBahasa != settings.Get("lang", ""))
                {
                    jelasBahasa = settings.Get("lang", "");
                    var old = jelasGrup;
                    var fresh = Naskah.Halaman(IsGuide(jelasPage) ? "panduan" : jelasPage);
                    jelasGrup = old.ConvertAll(o => fresh.Find(g => g.Grup == o.Grup && string.Join(";", g.Rows) == string.Join(";", o.Rows)));
                }
                var v = new JelasView();
                if (jelasFase == JelasAntara)
                {
                    v.Count = PlaceName(jelasPage);
                    v.Title = Lang.T("Halaman ini selesai");
                    v.Body = Lang.F("Halaman berikutnya: {0}.", PlaceName(jelasNext));
                    v.Left = Lang.T("Cukup dulu");
                    v.Next = Lang.T("Lanjut");
                }
                else if (jelasJeda)
                {
                    v.Count = PlaceName(jelasPage);
                    v.Title = Lang.F("Penjelasan halaman {0} dijeda.", PlaceName(jelasPage));
                    v.Left = Lang.T("Tutup");
                    v.Next = Lang.T("Lanjutkan");
                }
                else
                {
                    var step = jelasGrup[jelasAt];
                    v.Count = PlaceName(jelasPage) + " · " + Lang.F("{0} dari {1}", jelasAt + 1, jelasGrup.Count);
                    v.Title = island.IsiNaskah(step.Judul);
                    v.Left = Lang.T("Tutup");
                    v.Back = Lang.T("Kembali");
                    v.CanBack = jelasAt > 0;
                    v.Next = jelasAt + 1 < jelasGrup.Count || jelasAll ? Lang.T("Lanjut") : Lang.T("Selesai");
                    if (jelasFase == JelasCoba)
                    {
                        v.Body = Lang.F("{0} sekarang {1}.", Lang.T(NamaCoba(step)), NilaiCoba());
                        v.First = Lang.T("Urungkan");
                        v.Second = Lang.T("Biarkan");
                    }
                    else
                    {
                        v.Body = island.IsiNaskah(step.Untuk) + " " + island.IsiNaskah(step.Kapan);
                        if (step.Dibiarkan.Length > 0 && MasihBawaan(step)) v.Rest = island.IsiNaskah(step.Dibiarkan);
                        string target;
                        if (BisaCoba(step, out target) != null) v.First = Lang.T("Coba sekarang");
                    }
                }
                jelas.Show(v);
            }

            static string NamaCoba(NaskahGrup step) { return step.Coba.Split(':')[0]; }

            // Key and value, null when pointless
            string BisaCoba(NaskahGrup step, out string value)
            {
                value = null;
                if (step.Coba.Length == 0) return null;
                string key = null;
                switch (NamaCoba(step))
                {
                    case "Tema": key = "theme"; value = island.ThemeLight() ? "gelap" : "terang"; break;
                    case "Warna aksen": if (!island.CustomOn) { key = "accent"; value = "#4C8DFF"; } break;
                    case "Mode mini": key = "mini"; value = "mini"; break;
                    case "Tampilan saat diam": if (settings.GetBool("island.eyes", true)) { key = "idle.face"; value = "clock"; } break;
                    case "Isi kiri": key = "idle.left"; value = "date"; break;
                    // Never moves the Windows taskbar
                    case "Dock": if (!settings.GetBool("dockbar.on", false) && !settings.GetBool("dockbar.replace", false)) { key = "dockbar.on"; value = "1"; } break;
                    case "Tampilkan isi pesan": if (settings.GetBool("notif", true) && settings.GetBool("notif.content", true)) { key = "notif.content"; value = "0"; } break;
                }
                return key == null || settings.Get(key, "") == value ? null : key;
            }

            string NilaiCoba()
            {
                switch (cobaKey)
                {
                    case "theme": return cobaBaru == "terang" ? Lang.T("Terang") : Lang.T("Gelap");
                    case "accent": return Lang.T("Biru");
                    case "mini": return Lang.T("Mini");
                    case "idle.face": return Lang.T("Jam");
                    case "idle.left": return Lang.T("Tanggal");
                    case "dockbar.on": return Lang.T("Nyala");
                }
                return Lang.T("Mati");
            }

            // Same path the control takes
            void Pasang(string key, string value)
            {
                switch (key)
                {
                    case "theme": island.SetThemeMode(value ?? "gelap"); break;
                    case "accent": island.SetAccentHex(value ?? ""); break;
                    case "mini": island.SetMiniMode(value ?? "auto"); break;
                    case "idle.face": island.SetChoice(key, value ?? "eyes"); break;
                    case "idle.left": island.SetChoice(key, value ?? ""); break;
                    case "dockbar.on": island.SetFlag(key, value == "1"); break;
                    case "notif.content": island.SetFlag(key, value != "0"); break;
                }
                // Untouched keys stay absent
                if (value == null) { settings.Remove(key); settings.Save(); }
            }

            void Coba()
            {
                string value, key = BisaCoba(jelasGrup[jelasAt], out value);
                if (key == null) return;
                cobaKey = key;
                cobaLama = settings.Get(key, null);
                cobaBaru = value;
                jelasFase = JelasCoba;
                Pasang(key, value);
                Relayout();
                jelas.FocusFirst();
            }

            // A later change by hand stays
            void BalikCoba(bool redraw)
            {
                if (cobaKey == null) return;
                string key = cobaKey;
                cobaKey = null;
                if (settings.Get(key, "") != cobaBaru) return;
                Pasang(key, cobaLama);
                if (redraw) Relayout();
            }

            void JawabCoba(bool keep)
            {
                if (keep) cobaKey = null;
                else BalikCoba(true);
                jelasFase = JelasLangkah;
                LightJelas();
                jelas.FocusNext();
            }

            // Escape closes the card, not the window
            bool JelasEscape(Keys keys)
            {
                if (keys != Keys.Escape || jelas == null) return false;
                EndJelas(false, true);
                return true;
            }

            sealed class JelasView
            {
                public string Count = "", Title = "", Body = "", Rest, Left, Back, Next, First, Second;
                public bool CanBack;
            }

            // Floating step card; buttons take Tab
            sealed class JelasCard : Control
            {
                readonly PrefsWindow owner;
                readonly KitButton left, back, next, first, second;
                JelasView v = new JelasView();
                // Two text columns from this width
                const float Pad = 16, Wide = 520;

                public JelasCard(PrefsWindow owner)
                {
                    this.owner = owner;
                    SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
                    BackColor = KitInk.Group;
                    AccessibleRole = AccessibleRole.Grouping;
                    first = owner.Button(" ", false, delegate { if (owner.jelasFase == JelasCoba) owner.JawabCoba(false); else owner.Coba(); });
                    second = owner.Button(" ", false, delegate { owner.JawabCoba(true); });
                    left = owner.Button(" ", false, delegate { owner.EndJelas(false, true); });
                    back = owner.Button(" ", false, delegate { owner.KeLangkah(owner.jelasAt - 1); });
                    next = owner.Button(" ", true, delegate
                    {
                        if (owner.jelasJeda) owner.KeLangkah(owner.jelasAt);
                        else owner.JelasMaju();
                    });
                    Controls.AddRange(new Control[] { first, second, left, back, next });
                }

                public void FocusNext() { if (next.CanFocus) next.Focus(); }
                public void FocusFirst() { if (first.CanFocus) first.Focus(); }

                void Label_(KitButton b, string text)
                {
                    b.Visible = text != null;
                    if (text == null) return;
                    b.Text = text;
                    b.Width = TextRenderer.MeasureText(text, b.Font).Width + (int)(28 * owner.Ui);
                }

                public void Show(JelasView view)
                {
                    v = view;
                    BackColor = KitInk.Group;
                    Label_(first, v.First);
                    Label_(second, v.Second);
                    Label_(left, v.Left);
                    Label_(back, v.Back);
                    Label_(next, v.Next);
                    back.Enabled = v.CanBack;
                    AccessibleName = v.Title;
                    AccessibleDescription = v.Count + ". " + v.Body + (v.Rest != null ? " " + Lang.T("Kalau dibiarkan") + ": " + v.Rest : "");
                    next.AccessibleDescription = v.Title + ". " + AccessibleDescription;
                    Visible = true;
                    Place();
                    Invalidate();
                }

                // Draws, or only measures, in DIPs
                float Text_(Graphics g, bool draw, float w)
                {
                    float x = Pad, y = 14, inner = w - 2 * Pad, col = inner;
                    bool wide = w >= Wide;
                    Action<string, Font, Color, float> line = (s, f, c, gap) =>
                    {
                        if (string.IsNullOrEmpty(s)) return;
                        float h = (float)Math.Ceiling(g.MeasureString(s, f, (int)col).Height);
                        if (draw) using (var br = new SolidBrush(c)) g.DrawString(s, f, br, new RectangleF(x, y, col, h + 2));
                        y += h + gap;
                    };
                    line(v.Count, Ink.Small(12f), KitInk.Sub, 4);
                    if (wide) col = v.Rest != null ? inner * 0.62f - 14 : Math.Min(inner, 540);
                    float head = y;
                    line(v.Title, Ink.Semi(15f), KitInk.Text, 6);
                    float body = y;
                    line(v.Body, Ink.Text(12.5f), KitInk.Text, 8);
                    if (v.Rest != null)
                    {
                        float left = y;
                        if (wide) { x += inner * 0.62f + 14; col = inner * 0.38f - 14; y = head + 3; }
                        line(Lang.T("Kalau dibiarkan"), Ink.Small(12f), KitInk.Sub, 2);
                        if (wide) y = Math.Max(y, body);
                        line(v.Rest, Ink.Text(12.5f), KitInk.Text, 8);
                        if (wide) y = Math.Max(y, left);
                    }
                    return y;
                }

                public int Wanted(int width)
                {
                    float s = owner.Ui, y;
                    using (var bmp = new Bitmap(1, 1))
                    using (var g = Graphics.FromImage(bmp)) y = Text_(g, false, width / s);
                    return (int)((y + (v.First != null && width / s < Wide ? 38 : 0) + 4 + 30 + 14) * s);
                }

                void Place()
                {
                    float s = owner.Ui;
                    int y = Height - (int)(14 * s) - next.Height, pad = (int)(Pad * s), gap = (int)(8 * s);
                    next.Location = new Point(Width - pad - next.Width, y);
                    back.Location = new Point(next.Left - gap - back.Width, y);
                    left.Location = new Point(pad, y);
                    bool wide = Width / s >= Wide;
                    first.Location = wide ? new Point(left.Right + 3 * gap, y) : new Point(pad, y - gap - first.Height);
                    second.Location = new Point(first.Right + gap, first.Top);
                    // Tab follows the eye
                    int at = 0;
                    foreach (var b in wide ? new[] { left, first, second, back, next } : new[] { first, second, left, back, next }) b.TabIndex = at++;
                }

                protected override void OnResize(EventArgs e) { base.OnResize(e); Place(); Invalidate(); }

                protected override void OnPaint(PaintEventArgs e)
                {
                    var g = e.Graphics;
                    float s = owner.Ui;
                    KitInk.Smooth(g);
                    g.Clear(KitInk.Window);
                    using (var path = Ink.Round(new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f), 12 * s))
                    {
                        using (var b = new SolidBrush(KitInk.Group)) g.FillPath(b, path);
                        using (var pen = new Pen(KitInk.Sub, 1f)) g.DrawPath(pen, path);
                    }
                    g.ScaleTransform(s, s);
                    Text_(g, true, Width / s);
                }
            }
        }
    }
}
