using System;

namespace Tepi
{
    // Offline commands: parsed now, run later
    partial class Island
    {
        sealed class OfflinePlan
        {
            public char Glyph;
            public string Title = "";
            // Sums and conversions: Enter copies this
            public string Answer;
            public Func<ChatMsg> Run;
        }

        static OfflinePlan Plan(char glyph, string title, Func<ChatMsg> run) { return new OfflinePlan { Glyph = glyph, Title = title, Run = run }; }

        // Copy the number, not the unit
        static OfflinePlan AnswerPlan(string answer)
        {
            string num = answer.StartsWith("= ") ? answer.Substring(2) : answer;
            int space = num.IndexOf(' ');
            if (space > 0) num = num.Substring(0, space);
            return new OfflinePlan { Glyph = '\uE8EF', Title = answer, Answer = num, Run = () => Said(answer) };
        }

        // Device and music command labels
        static string CmdLabel(string key, int n)
        {
            switch (key)
            {
                case "play": return Lang.T("Putar musik");
                case "pause": return Lang.T("Jeda musik");
                case "next": return n <= 1 ? Lang.T("Lagu berikutnya") : Lang.F("Maju {0} lagu", n);
                case "prev": return n <= 1 ? Lang.T("Lagu sebelumnya") : Lang.F("Mundur {0} lagu", n);
                case "volup": return Lang.T("Naikkan volume");
                case "voldown": return Lang.T("Turunkan volume");
                case "vol": return Lang.F("Volume {0}%", Math.Max(0, Math.Min(100, n)));
                case "volmax": return Lang.F("Volume {0}%", 100);
                case "mute": return Lang.T("Matikan suara");
                case "unmute": return Lang.T("Nyalakan suara");
                case "wifi.on": return Lang.T("Nyalakan Wi-Fi");
                case "wifi.off": return Lang.T("Matikan Wi-Fi");
                case "bt.on": return Lang.T("Nyalakan Bluetooth");
                case "bt.off": return Lang.T("Matikan Bluetooth");
                case "dark.on": return Lang.T("Mode gelap");
                case "dark.off": return Lang.T("Mode terang");
                case "bright.up": return Lang.T("Naikkan kecerahan");
                case "bright.down": return Lang.T("Turunkan kecerahan");
                case "bright": return Lang.F("Kecerahan {0}%", Math.Max(0, Math.Min(100, n)));
                case "mic.off": return Lang.T("Matikan mikrofon");
                case "mic.on": return Lang.T("Nyalakan mikrofon");
                case "lock": return Lang.T("Kunci layar");
                case "quiet.on": return Lang.T("Nyalakan Senyap");
                case "quiet.off": return Lang.T("Matikan Senyap");
                case "awake.on": return Lang.T("Laptop tetap terjaga");
                case "awake.off": return Lang.T("Laptop boleh tidur lagi");
            }
            return null;
        }

        static char CmdGlyph(string key)
        {
            switch (key)
            {
                case "play": return IcoPlaySong;
                case "pause": return IcoPauseSong;
                case "next": return IcoNextSong;
                case "prev": return IcoPrevSong;
                case "mute": return Ink.IcoMute;
                case "wifi.on": case "wifi.off": return Ink.IcoWifi;
                case "bt.on": case "bt.off": return Ink.IcoBluetooth;
                case "dark.on": case "dark.off": return IcoDarkMode;
                case "bright.up": case "bright.down": case "bright": return Ink.IcoSun;
                case "mic.off": return IcoMicOff;
                case "mic.on": return Ink.IcoMic;
                case "lock": return Ink.IcoLock;
                case "quiet.on": case "quiet.off": return Ink.IcoQuiet;
                case "awake.on": case "awake.off": return IcoAwake;
            }
            return Ink.IcoVol2;
        }

        // Tepi intent labels; null when invalid
        static string IntentLabel(string intent)
        {
            int colon = intent.IndexOf(':');
            string what = colon < 0 ? intent : intent.Substring(0, colon), arg = colon < 0 ? "" : intent.Substring(colon + 1);
            bool yes = arg == "on";
            switch (what)
            {
                case "lyric": return yes ? Lang.T("Buka jendela lirik") : Lang.T("Kembalikan lirik ke island");
                case "chat": return Lang.T("Buka chat Suruh Tepi");
                case "prefs": return arg.Length == 0 ? Lang.T("Buka Pengaturan Tepi") : Lang.F("Pengaturan Tepi › {0}", SectionName(arg));
                case "barhide": return yes ? Lang.T("Bar atas sembunyi otomatis") : Lang.T("Bar atas selalu tampil");
                case "bar": return yes ? Lang.T("Tampilan bar atas") : Lang.T("Tampilan biasa");
                case "dock": return yes ? Lang.T("Nyalakan Dock") : Lang.T("Matikan Dock");
                case "docksize":
                    int px;
                    if (arg == "+") return Lang.T("Perbesar ikon Dock");
                    if (arg == "-") return Lang.T("Perkecil ikon Dock");
                    return int.TryParse(arg, out px) ? Lang.F("Ikon Dock {0} px", Math.Max(28, Math.Min(64, px))) : null;
                case "dockhide": return arg == "auto" ? Lang.T("Dock sembunyi otomatis") : arg == "smart" ? Lang.T("Dock menyingkir saat tertutup jendela") : Lang.T("Dock selalu tampil");
                case "dockmag": return yes ? Lang.T("Ikon Dock membesar saat disorot") : Lang.T("Ikon Dock tidak membesar");
                case "dockstyle": return arg == "full" ? Lang.T("Dock selebar layar") : Lang.T("Dock mengambang");
                case "dockpos": return arg == "left" ? Lang.T("Dock di kiri") : arg == "right" ? Lang.T("Dock di kanan") : Lang.T("Dock di bawah");
                case "dockreplace": return yes ? Lang.T("Dock menggantikan taskbar") : Lang.T("Taskbar Windows kembali");
                case "mini": return yes ? Lang.T("Mode Mini") : Lang.T("Island ukuran biasa");
                case "prompter": return Lang.T("Buka teleprompter");
                case "tab":
                    int pg;
                    return int.TryParse(arg, out pg) && pg >= 0 && pg < PageNames.Length ? Lang.F("Buka tab {0}", Lang.T(PageNames[pg])) : null;
                case "panel": return yes ? Lang.T("Buka panel") : Lang.T("Tutup panel");
                case "island": return yes ? Lang.T("Tampilkan island") : Lang.T("Sembunyikan island");
            }
            return null;
        }

        // Capsule result shown on the island
        void CapsuleRan(ChatMsg reply)
        {
            if (reply == null) return;
            string said = Fmt.OneLine(ChatSummary(reply), 200);
            bool ok = reply.Acts.Count > 0 && reply.Acts[0].Glyph != IcoFail;
            if (ok) ShowOk(reply.Acts[0].Glyph, said, "", true);
            else ShowInfo(Ink.IcoOpen, said, "", true);
        }
    }
}
