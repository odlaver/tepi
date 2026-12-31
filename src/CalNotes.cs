using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace Tepi
{
    // Date notes: "yyyy-MM-dd<TAB>text" per line
    static class CalNotes
    {
        public const int MaxText = 500;
        const long MaxBytes = 4 << 20;

        static readonly List<KeyValuePair<DateTime, string>> notes = new List<KeyValuePair<DateTime, string>>();
        static readonly HashSet<DateTime> days = new HashSet<DateTime>();

        // Bad lines found; file unsafe to write
        public static bool Damaged, Locked;
        public static int Version;

        public static string FilePath { get { return Path.Combine(Settings.Dir, "kalender-catatan.txt"); } }

        public static bool Has(DateTime day) { return days.Contains(day); }

        public static List<string> On(DateTime day)
        {
            var list = new List<string>();
            if (days.Contains(day))
                foreach (var n in notes) if (n.Key == day) list.Add(n.Value);
            return list;
        }

        public static void Load()
        {
            notes.Clear();
            days.Clear();
            Locked = false;
            Version++;
            try
            {
                var file = new FileInfo(FilePath);
                if (!file.Exists) return;
                if (file.Length > MaxBytes) { Locked = true; return; }
                var bytes = File.ReadAllBytes(FilePath);
                bool bad = false;
                string text;
                // Never logged: message would quote content
                try { text = new UTF8Encoding(false, true).GetString(bytes); }
                catch (DecoderFallbackException) { bad = true; text = Encoding.UTF8.GetString(bytes); }
                foreach (var raw in text.TrimStart('\uFEFF').Split('\n'))
                {
                    var line = raw.TrimEnd('\r');
                    if (line.Trim().Length == 0) continue;
                    DateTime day;
                    if (line.Length < 12 || line[10] != '\t' || line.IndexOf('\0') >= 0
                        || !DateTime.TryParseExact(line.Substring(0, 10), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out day)) { bad = true; continue; }
                    notes.Add(new KeyValuePair<DateTime, string>(day, line.Substring(11)));
                    days.Add(day);
                }
                if (!bad) return;
                Damaged = true;
                Spare(file);
            }
            catch (Exception ex) { Locked = true; Log.Write("kalender load: " + ex.Message); }
        }

        // Untouched copy before any rewrite
        static void Spare(FileInfo file)
        {
            string copy = Path.Combine(Settings.Dir, "kalender-catatan.rusak-" + file.LastWriteTime.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture) + ".txt");
            if (!File.Exists(copy)) File.Copy(file.FullName, copy);
        }

        public static string Clean(string text)
        {
            var b = new StringBuilder(text.Length);
            foreach (char c in text) b.Append(char.IsControl(c) ? ' ' : c);
            return b.ToString().Trim();
        }

        // old null adds; text null removes
        public static bool Change(DateTime day, string old, string text)
        {
            Load();
            if (Locked) return false;
            int at = old == null ? -1 : notes.FindIndex(n => n.Key == day && n.Value == old);
            if (text == null) { if (at < 0) return true; notes.RemoveAt(at); }
            else if (at < 0) notes.Add(new KeyValuePair<DateTime, string>(day, text));
            else notes[at] = new KeyValuePair<DateTime, string>(day, text);
            bool ok = Save();
            Load();
            return ok;
        }

        // Temp file first, then swap in
        static bool Save()
        {
            try
            {
                var all = new StringBuilder();
                foreach (var n in notes) all.Append(n.Key.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)).Append('\t').Append(n.Value).Append("\r\n");
                var data = new UTF8Encoding(false).GetBytes(all.ToString());
                string path = FilePath, tmp = path + ".tmp";
                Directory.CreateDirectory(Settings.Dir);
                using (var fs = new FileStream(tmp, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    fs.Write(data, 0, data.Length);
                    fs.Flush(true);
                }
                for (int i = 0; ; i++)
                {
                    try
                    {
                        if (File.Exists(path)) File.Replace(tmp, path, null);
                        else File.Move(tmp, path);
                        return true;
                    }
                    catch (IOException)
                    {
                        if (i >= 2) throw;
                        System.Threading.Thread.Sleep(20);
                    }
                }
            }
            catch (Exception ex) { Log.Write("kalender save: " + ex.Message); return false; }
        }
    }

    partial class Island
    {
        // Empty text keeps the old note
        void KeepDateNote(DateTime day, string old, string text)
        {
            text = text == null ? null : CalNotes.Clean(text);
            if (text != null && text.Length == 0) return;
            if (!CalNotes.Change(day, old, text)) ShowFail(IcoShelf, Lang.T("Catatan gagal disimpan"), "", true);
        }

        // Quick note window, bound to one date
        sealed class DateNoteBox : NoteBox
        {
            readonly KitButton remove = new KitButton();
            readonly string day;
            // Closed by its own keys or buttons
            public bool Answered;

            public DateNoteBox(string day, string old, Action<string> keep, Action drop)
                : base(new List<string> { "rak" }, "rak", (text, to) => keep(text))
            {
                this.day = day;
                Text = Lang.T(old == null ? "Tulis catatan" : "Ubah catatan");
                box.MaxLength = CalNotes.MaxText;
                box.Text = old ?? "";
                box.AccessibleName = day;
                box.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) Answered = true; };
                save.Click += delegate { Answered = true; };
                remove.Text = Lang.T("Hapus");
                remove.Visible = old != null;
                remove.Click += delegate { Answered = true; Close(); drop(); };
                Controls.Add(remove);
            }

            protected override string Footer { get { return day; } }

            public override void Relayout()
            {
                base.Relayout();
                float s = Ui;
                remove.Font = save.Font;
                remove.Size = new Size(TextRenderer.MeasureText(remove.Text, remove.Font).Width + (int)(32 * s), save.Height);
                remove.Location = new Point(save.Left - remove.Width - (int)(8 * s), save.Top);
            }

            protected override bool ProcessDialogKey(Keys key)
            {
                if (key == Keys.Escape) Answered = true;
                return base.ProcessDialogKey(key);
            }
        }
    }
}
