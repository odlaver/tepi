using System;
using System.Collections.Generic;
using System.Windows.Forms;

namespace Tepi
{
    // Every Tepi feature, found from the capsule
    partial class Island
    {
        const int KindTool = 6;

        // Shortcut actions that can start from Settings
        static readonly int[] KeysTry = { SpotHotkey, KeysHotkey, SuruhHotkey, NoteHotkey, MiniHotkey, MirrorHotkey, PickerHotkey, ScreenTextHotkey, AskHotkey };
        // Guide entries whose shortcut does something else
        static readonly string[] GuideOnly = { "dikte", "teleprompter-kendali", "tata-jendela", "kapsul-cari" };

        // What each shortcut does, one line
        static string HotkeyUse(int id)
        {
            switch (id)
            {
                case HideHotkey: return "Island hilang dari layar sampai ditekan lagi";
                case KeysHotkey: return "Panel dibuka dan dipakai tanpa mouse";
                case MiniHotkey: return "Island mengecil jadi garis tipis";
                case MicHotkey: return "Mikrofon laptop mati atau menyala";
                case NoteHotkey: return "Satu baris catatan, lalu Enter";
                case MirrorHotkey: return "Melihat wajahmu sebelum rapat";
                case PickerHotkey: return "Klik satu titik di layar, kode warnanya disalin";
                case ScreenTextHotkey: return "Kotaki tulisan di gambar atau video, teksnya disalin";
                case DictPasteHotkey: return "Hasil dikte terbaru ditempel lagi";
                case PlainHotkey: return "Teks yang disalin ditempel tanpa warna dan huruf aslinya";
                case RapatHotkey: return "Percakapan panggilan ditulis jadi teks";
                case SuruhHotkey: return "Ketik perintah, misalnya timer 10 menit";
                case FixHotkey: return "Ejaan teks yang diblok dibetulkan di tempatnya";
                case TranslateHotkey: return "Teks yang diblok diterjemahkan di tempatnya";
                case SpotHotkey: return "Cari aplikasi, berkas, dan fitur Tepi";
                case AskHotkey: return "Kotaki bagian layar, AI menjelaskan tulisannya";
                case NextWindowHotkey: return "Misalnya dari satu dokumen Word ke dokumen lain";
                case ScreenRecHotkey: return "Mulai dan berhenti merekam layar";
                case TileHotkeys + 11: return "Jendela pindah ke tengah, ukurannya tetap";
                case TileHotkeys + 12: return "Jendela memenuhi layar tanpa dimaksimalkan";
            }
            if (id >= TileHotkeys && id < TileHotkeys + 4) return "Jendela yang dipakai mengisi separuh layar";
            if (id >= TileHotkeys + 4 && id < TileHotkeys + 7) return "Jendela yang dipakai mengisi sepertiga layar";
            if (id >= TileHotkeys + 7 && id < TileHotkeys + 11) return "Jendela yang dipakai mengisi seperempat layar";
            return "";
        }

        sealed class Alat
        {
            // Hotkey id; zero opens the guide
            public int Hot, Order;
            public string Id, Nama, Jelas;
        }

        // Works on the window behind the capsule
        static bool NeedsWindow(int hot)
        {
            return IsWindowHotkey(hot) || hot == FixHotkey || hot == TranslateHotkey || hot == PlainHotkey || hot == DictPasteHotkey;
        }

        void RunAlat(Alat a, IntPtr back)
        {
            if (a.Hot == 0)
            {
                OpenPrefs("panduan");
                prefs.OpenGuide(a.Id);
                return;
            }
            if (!NeedsWindow(a.Hot)) { BeginInvoke(new Action(delegate { RunHotkey(a.Hot); })); return; }
            if (!FocusHome.Usable(back)) { ShowInfo(Ink.IcoOpen, Lang.T("Buka dulu jendela yang mau dipakai"), a.Nama, true); return; }
            ShellApp.Activate(back);
            // Focus settles before keys are sent
            var wait = new Timer { Interval = 220 };
            wait.Tick += delegate { wait.Stop(); wait.Dispose(); RunHotkey(a.Hot); };
            wait.Start();
        }

        partial class PrefsWindow
        {
            internal void OpenGuide(string id) { ShowGuide(id); }
        }

        sealed partial class StartCard
        {
            const int ToolRows = 3;

            sealed class AlatIndex
            {
                public int Gen;
                public CariFitur Cari;
                public Dictionary<string, AppEntry> Entri;
            }

            // Built on first open, kept per language
            static volatile AlatIndex tools;
            static int toolBuilding;
            readonly List<AppEntry> toolHits = new List<AppEntry>();
            IntPtr toolTo;

            void PrimeTools()
            {
                toolTo = PasteTarget();
                int gen = Lang.Gen;
                if ((tools != null && tools.Gen == gen) || System.Threading.Interlocked.CompareExchange(ref toolBuilding, 1, 0) != 0) return;
                Background(delegate
                {
                    try { tools = BuildTools(gen); }
                    catch (Exception ex) { Log.Write("cari alat: " + ex.Message); }
                    finally { toolBuilding = 0; }
                    Post(delegate { if (!IsDisposed && Searching) Refilter(); });
                });
            }

            static AlatIndex BuildTools(int gen)
            {
                var hot = new Dictionary<string, string>(StringComparer.Ordinal);
                var words = new Dictionary<string, string>(StringComparer.Ordinal);
                var texts = new List<string[]>();
                foreach (var p in Naskah.Baca("mwf"))
                    if (p[0] == "m") hot[p[1]] = p[7];
                    else if (p[0] == "w") words[p[1]] = p[2];
                    else texts.Add(p);
                var made = new AlatIndex { Gen = gen, Entri = new Dictionary<string, AppEntry>(StringComparer.Ordinal) };
                var rows = new List<string[]>();
                foreach (var p in texts)
                {
                    string key, kata;
                    words.TryGetValue(p[1], out kata);
                    HotkeyDef d = Array.IndexOf(GuideOnly, p[1]) < 0 && hot.TryGetValue(p[1], out key) ? PintasanDari(key) : null;
                    // Both languages, plus the shortcut's own name
                    kata += " " + p[2] + " " + p[3] + (d != null ? " " + Lang.T(d.Name) : "");
                    Add(made, rows, new Alat { Id = p[1], Hot = d == null ? 0 : d.Id, Nama = Lang.Dua(p[2], p[3]), Jelas = Lang.Dua(p[4], p[5]) }, kata);
                }
                foreach (var d in Hotkeys)
                    if ((IsWindowHotkey(d.Id) && d.Id != NextWindowHotkey) || d.Id == DictPasteHotkey)
                        Add(made, rows, new Alat { Id = d.Key, Hot = d.Id, Nama = Lang.T(d.Name), Jelas = Lang.T(HotkeyUse(d.Id)) },
                            d.Id == DictPasteHotkey ? "dikte ulang paste dictation" : "tata jendela bagi layar snap split tile window");
                made.Cari = new CariFitur(rows);
                // Compiled before the first keystroke
                made.Cari.Nilai("timer 10");
                return made;
            }

            static void Add(AlatIndex into, List<string[]> rows, Alat a, string words)
            {
                a.Order = rows.Count;
                // First sentence fits the row
                int stop = a.Jelas.IndexOf(". ", StringComparison.Ordinal);
                a.Jelas = stop > 0 ? a.Jelas.Substring(0, stop) : a.Jelas.TrimEnd('.');
                rows.Add(new[] { a.Id, a.Nama, words ?? "", a.Jelas });
                into.Entri[a.Id] = new AppEntry { Name = a.Nama, Kind = KindTool, Glyph = a.Hot != 0 ? '\uE945' : '\uE736', Data = a, Asked = true };
            }

            void FindTools()
            {
                toolHits.Clear();
                string q = query.Trim();
                var index = tools;
                if (q.Length < 2 || (filter != 0 && filter != 3) || index == null || index.Gen != Lang.Gen) return;
                string flat = CariFitur.Norm(q);
                foreach (var hit in index.Cari.Nilai(q))
                {
                    var e = index.Entri[hit.Key];
                    var a = (Alat)e.Data;
                    string name = CariFitur.Norm(a.Nama);
                    // Everyday words stay below app matches
                    e.Score = hit.Value < 1000 ? AppMatch.Strong - 10 : name == flat ? AppMatch.Exact - 1
                        : name.StartsWith(flat, StringComparison.Ordinal) ? AppMatch.Prefix - 20 - Math.Min(40, name.Length - flat.Length) : AppMatch.Tokens;
                    string keys = a.Hot == 0 ? "" : isle.HotkeyText(a.Hot);
                    e.Sub = (a.Hot == 0 ? Lang.T("Panduan") : keys.Length > 0 ? keys : Lang.T("Jalankan")) + " · " + a.Jelas;
                    toolHits.Add(e);
                }
                toolHits.Sort((a, b) => a.Score != b.Score ? b.Score - a.Score : ((Alat)a.Data).Order - ((Alat)b.Data).Order);
            }

            float ToolRowsAt(float x, float y, float w)
            {
                if (filter != 0 && filter != 3) return y;
                return Rows(4, Lang.T("Fitur Tepi"), toolHits, filter == 0 ? ToolRows : 99, x, y, w);
            }
        }
    }
}
