using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace Tepi
{
    // Page defaults: check and restore
    partial class Island
    {
        // Foot row of a page
        sealed class KitKaki : KitRow { }

        partial class PrefsWindow
        {
            // Data, accounts, files: never restored
            static readonly string[] Tetap =
            {
                "clipboard", "clip.save", "agent.quota", "agent.port", "agent.wsl", "lang", "capture.show",
                "dockbar.pins", "dockbar.stacks", "panel.tabs", "island.except", "ibadah.count",
                "tanggal.count", "pray.city", "pray.place",
                "notif.muted", "notif.apps", "notif.vip", "terima.dir", "fav.music", "ai.custom.url",
            };

            string kembaliPage;
            // Key: before and after restore
            Dictionary<string, string[]> kembali;
            KitRow kakiRow;
            KitButton kakiButton;

            // Entries of one page, by row
            static IEnumerable<string[]> KunciDari(string page)
            {
                foreach (var line in Kunci)
                {
                    var p = line.Split('|');
                    if (p[0] == page) yield return new[] { p[1], p[2] };
                }
            }

            bool Bawaan(string spec)
            {
                foreach (var pair in spec.Split(' '))
                {
                    int eq = pair.IndexOf('=');
                    string key = pair.Substring(0, eq), def = pair.Substring(eq + 1);
                    if (key.StartsWith("@", StringComparison.Ordinal)) { if (!Kosong(key)) return false; continue; }
                    string value = settings.Get(key, "");
                    if (value.Length == 0) continue;
                    if (def == "@bar") def = island.TopBarOn ? "1" : "0";
                    if (def == "@widget") def = DockWidgetDefault(key.Substring(10)) ? "1" : "0";
                    if (def == "@libur") def = Libur.DefaultOn ? "1" : "0";
                    if (value == def || (def == "1" && value == "true") || (def == "0" && value == "false")) continue;
                    return false;
                }
                return true;
            }

            // Nothing linked or added yet
            bool Kosong(string what)
            {
                var hub = island.sources;
                try
                {
                    switch (what)
                    {
                        case "@kulia": return !island.KuliaOn;
                        case "@notion": return hub == null || hub.Notion == null;
                        case "@todoist": return hub == null || hub.Todoist == null;
                        case "@ical": return hub == null || hub.Feeds.Count == 0;
                        case "@spotify": return !SpotifyLink.Connected;
                        case "@startup": return !AutoStart.Enabled;
                        case "@agen":
                            if (island.hooksOn) return false;
                            foreach (var id in AgentSetup.Ids) if (AgentSetup.Present(id) && AgentSetup.Installed(id)) return false;
                            return true;
                    }
                }
                catch (Exception) { }
                return true;
            }

            static IEnumerable<HotkeyDef> PintasanHalaman(string page)
            {
                if (page != "keys" && page != "keys-win" && page != "keys-prompter") yield break;
                foreach (var d in Hotkeys)
                {
                    bool here = page == "keys-win" ? IsWindowHotkey(d.Id) : page == "keys-prompter" ? d.Prompter : !d.Prompter && !IsWindowHotkey(d.Id);
                    if (here) yield return d;
                }
            }

            // True while the lit rows are untouched
            bool MasihBawaan(NaskahGrup step)
            {
                var titles = new List<string>();
                foreach (var t in Cari(step))
                    foreach (var r in t.Rows ?? BarisDari(t.Group)) titles.Add(r.Title);
                // Hidden rows count too
                if (step.Rows[0] != "*") foreach (var w in step.Rows) titles.Add(Lang.T(w));
                foreach (var title in titles)
                {
                    foreach (var d in PintasanHalaman(section))
                        if (Lang.T(d.Name) == title && settings.Get(d.Key, d.Fallback) != d.Fallback) return false;
                    foreach (var e in KunciDari(section))
                        if (Judul(title, Lang.T(e[0])) && !Bawaan(e[1])) return false;
                    // Opener rows stand for their page
                    foreach (var sub in SubPages)
                        if (sub[3] == section && Lang.T(sub[1]) == title)
                            foreach (var e in KunciDari(sub[0])) if (!Bawaan(e[1])) return false;
                }
                return true;
            }

            // Restorable keys of a page
            List<string> KunciHalaman(string page)
            {
                var list = new List<string>();
                if (page == "mulai") return list;
                foreach (var e in KunciDari(page))
                    foreach (var pair in e[1].Split(' '))
                    {
                        string key = pair.Substring(0, pair.IndexOf('='));
                        if (key[0] != '@' && Array.IndexOf(Tetap, key) < 0 && !list.Contains(key)) list.Add(key);
                    }
                foreach (var d in PintasanHalaman(page)) list.Add(d.Key);
                return list;
            }

            bool Berubah(string page)
            {
                foreach (var e in KunciDari(page))
                    foreach (var pair in e[1].Split(' '))
                    {
                        string key = pair.Substring(0, pair.IndexOf('='));
                        if (key[0] != '@' && Array.IndexOf(Tetap, key) < 0 && !Bawaan(pair)) return true;
                    }
                foreach (var d in PintasanHalaman(page))
                    if (settings.Get(d.Key, d.Fallback) != d.Fallback) return true;
                return false;
            }

            // Last group of a page with keys
            void Kaki()
            {
                kakiRow = null;
                kakiButton = null;
                if (section != kembaliPage) { kembali = null; kembaliPage = null; }
                if (KunciHalaman(section).Count == 0) return;
                Lang.LoadJelas();
                kakiButton = Button(Lang.T("Kembalikan"), false, delegate
                {
                    if (kembali == null) Kembalikan(); else Urung();
                });
                var row = new KitKaki { Title = Lang.T("Kembalikan halaman ini"), Height = (int)(62 * Ui), Glyph = '\uE7A7', Field = kakiButton };
                kakiRow = row;
                TeksKaki();
                y += 8 * Ui;
                Group(new List<KitRow> { row });
                // Controls above refresh the foot
                foreach (Control g in content.Controls)
                    foreach (Control r in g.Controls)
                    {
                        var kit = r as KitRow;
                        if (kit != null && kit != row && kit.Field != null) Ikuti(kit.Field);
                    }
            }

            void Ikuti(Control field)
            {
                Action later = () => { if (IsHandleCreated && !building) BeginInvoke(new Action(TeksKaki)); };
                var sw = field as KitSwitch;
                var seg = field as KitSegmented;
                var pop = field as KitPopup;
                var bar = field as KitSlider;
                if (sw != null) sw.CheckedChanged += delegate { later(); };
                if (seg != null) seg.Changed += delegate { later(); };
                if (pop != null) pop.Changed += delegate { later(); };
                if (bar != null) bar.Changed += delegate { later(); };
            }

            void TeksKaki()
            {
                if (kakiRow == null || kakiRow.IsDisposed) return;
                // A changed row ends the offer
                if (kembali != null)
                    foreach (var k in kembali)
                        if (settings.Get(k.Key, null) != k.Value[1]) { kembali = null; kembaliPage = null; break; }
                bool undo = kembali != null;
                kakiRow.Detail = undo ? Lang.T("Halaman dikembalikan ke default") : Lang.T("Pilihan di halaman ini kembali ke default. Bisa diurungkan.");
                kakiButton.Text = undo ? Lang.T("Urungkan") : Lang.T("Kembalikan");
                kakiButton.Width = TextRenderer.MeasureText(kakiButton.Text, kakiButton.Font).Width + (int)(32 * Ui);
                kakiButton.Enabled = undo || Berubah(section);
                kakiButton.AccessibleName = undo ? kakiButton.Text : kakiRow.Title;
                kakiButton.AccessibleDescription = kakiRow.Detail;
                if (kakiRow.Parent != null) PlaceField(kakiRow);
                kakiRow.Invalidate();
            }

            Dictionary<string, string> Potret()
            {
                var all = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                foreach (var k in settings.Keys()) all[k] = settings.Get(k, "");
                return all;
            }

            void Tulis(Dictionary<string, string> values)
            {
                foreach (var v in values)
                    if (v.Value == null) settings.Remove(v.Key); else settings.Set(v.Key, v.Value);
                settings.Save();
            }

            void Kembalikan()
            {
                if (jelas != null) BalikCoba(false);
                string page = section;
                var gone = new Dictionary<string, string>();
                foreach (var key in KunciHalaman(page)) if (settings.Get(key, null) != null) gone[key] = null;
                var before = Potret();
                // Gives the Dock and taskbar back first
                if (gone.ContainsKey("desk")) island.SetDesk(false);
                Tulis(gone);
                island.Terapkan(gone.Keys);
                // Setters write defaults back
                Tulis(gone);
                var after = Potret();
                var changed = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);
                foreach (var k in before) if (!after.ContainsKey(k.Key)) changed[k.Key] = new[] { k.Value, null };
                foreach (var k in after)
                {
                    string was;
                    before.TryGetValue(k.Key, out was);
                    if (was != k.Value) changed[k.Key] = new[] { was, k.Value };
                }
                changed.Remove("prefs.last");
                kembali = changed;
                kembaliPage = page;
                Relayout();
                TeksKaki();
            }

            void Urung()
            {
                var old = new Dictionary<string, string>();
                foreach (var k in kembali) if (settings.Get(k.Key, null) == k.Value[1]) old[k.Key] = k.Value[0];
                kembali = null;
                kembaliPage = null;
                Tulis(old);
                island.Terapkan(old.Keys);
                Tulis(old);
                Relayout();
                TeksKaki();
            }
        }

        // Live effects after keys change
        void Terapkan(ICollection<string> keys)
        {
            Func<string, bool> any = prefix =>
            {
                foreach (var k in keys) if (k.StartsWith(prefix, StringComparison.Ordinal)) return true;
                return false;
            };
            Func<string, bool> has = key => keys.Contains(key);
            foreach (var k in new List<string>(keys))
            {
                // Switches with their own apply path
                if (k == "notif" || k == "lyrics.online") SetFlag(k, settings.GetBool(k, true));
                else if (k == "lyrics.win" || k == "lyrics.latin" || k == "lyrics.translate" || k == "screen.corners") SetFlag(k, settings.GetBool(k, false));
                else if (k == "downloads" || k == "shelf" || k == "convert" || k == "power.follow") SetFlag(k, settings.GetBool(k, true));
                else if (k == "tidy" || k == "power.eco" || k == "screenrec") SetFlag(k, settings.GetBool(k, false));
                else if (k == "terima" && !settings.GetBool(k, false)) CloseTerima();
                else if (k == "kirimqr" && !settings.GetBool(k, false)) KirimOff();
            }
            if (has("shelf.keep")) SaveShelf();
            if (has("desk")) SetDesk(settings.Get("desk", "biasa") != "biasa");
            if (has("island.on")) SetIslandOn(settings.GetBool("island.on", true));
            if (any("motion.")) { Anim.Read(settings); Retune(); }
            if (has("material")) GlassCameOrWent();
            if (any("glass.")) LiquidLook.Read(settings);
            if (any("text.")) ApplyText();
            if (has("notif.tint")) AppTint.Mode = settings.Get("notif.tint", "penuh");
            if (has("share.mode")) ApplyShare();
            if (has("theme.pack")) ApplyPack();
            if (any("look.")) RefreshColors();
            if (has("theme")) ApplyThemeMode();
            if (any("theme.auto")) { AutoDarkSoon(); AutoDarkTick(); }
            if (has("monitor")) UseMonitor(settings.Get("monitor", ""));
            if (any("place") || has("position")) LoadPlace();
            if (has("reserve.top")) ApplyReserve();
            if (any("corners.")) ApplyHotCorners();
            if (has("bar.hide")) SetBarHide(settings.GetBool("bar.hide", false));
            if (has("bar.desktops")) ApplyDesktops();
            if (has("clock.24")) SetClock24(settings.GetBool("clock.24", true));
            if (any("listen")) ApplyHear();
            if (has("dictate") || has("dictate.key")) ApplyDictate();
            if (has("mcp.on")) SetMcp(settings.GetBool("mcp.on", false));
            if (has("activity.on")) SetScriptActs(settings.GetBool("activity.on", false));
            if (has("items.on")) SetScriptItems(settings.GetBool("items.on", false));
            if (has("phone")) { if (settings.GetBool("phone", false)) StartPhone(); else StopPhone(); }
            if (any("pray") || has("weather")) PrayChanged();
            if (any("notif.apps") || has("notif.vip")) ApplyNotifLists();
            if (any("key.")) PasangPintasan();
            ApplyProfileLive();
        }

        // Registers what settings now say
        void PasangPintasan()
        {
            foreach (var d in Hotkeys) UnregisterOne(d);
            hotkeysTaken.Clear();
            foreach (var d in Hotkeys) if (!d.Prompter || PrompterOn) RegisterOne(d);
        }
    }
}
