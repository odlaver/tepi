using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net;
using System.Security.Cryptography;
using System.Text;

namespace Tepi
{
    // Pages served to the phone, no scripts
    static class KirimPage
    {
        // LF only: browsers hash it that way
        static readonly string Css = @"
html{-webkit-text-size-adjust:100%;text-size-adjust:100%}
body{margin:0;background:#f2f2f7;color:#1c1c1e;font:16px/1.45 -apple-system,system-ui,'Segoe UI',Roboto,sans-serif}
main{display:block;max-width:560px;margin:0 auto;padding:28px 16px 40px}
h1{font-size:22px;line-height:1.25;margin:0 0 6px;word-wrap:break-word}
p{margin:0 0 20px;color:#5c5c61;font-size:15px}
ul{list-style:none;margin:0 0 20px;padding:0}
li{display:-webkit-box;display:-webkit-flex;display:flex;-webkit-box-align:center;-webkit-align-items:center;align-items:center;background:#fff;border-radius:14px;padding:12px 12px 12px 16px;margin:0 0 10px}
.t{-webkit-box-flex:1;-webkit-flex:1 1 0%;flex:1 1 0%;min-width:0;padding-right:12px}
.n{display:block;font-weight:600;word-wrap:break-word;word-break:break-word;overflow-wrap:anywhere}
.m{display:block;color:#5c5c61;font-size:14px}
a{display:inline-block;padding:13px 18px;border-radius:12px;background:#0a5fd0;color:#fff;font-weight:600;line-height:22px;text-align:center;text-decoration:none;white-space:nowrap}
a:active{background:#084ca8}
a:focus{outline:3px solid #1c1c1e;outline-offset:2px}
@media (prefers-color-scheme:dark){
body{background:#000;color:#f2f2f7}
p,.m{color:#aeaeb2}
li{background:#1c1c1e}
a{background:#2f6fe4}
a:active{background:#2259c0}
a:focus{outline-color:#f2f2f7}
}
".Replace("\r\n", "\n");

        // Own style by hash, nothing else runs
        public static readonly string Policy = "default-src 'none'; style-src 'sha256-" + Hash(Css) + "'; img-src data:; base-uri 'none'; form-action 'none'; frame-ancestors 'none'";

        static string Hash(string s)
        {
            using (var sha = SHA256.Create()) return Convert.ToBase64String(sha.ComputeHash(Encoding.UTF8.GetBytes(s)));
        }

        static string Html(string s) { return WebUtility.HtmlEncode(s); }

        static string Shell(bool en, string title, string body)
        {
            return "<!doctype html>\n<html lang=\"" + (en ? "en" : "id") + "\"><head><meta charset=\"utf-8\"><meta name=\"viewport\" content=\"width=device-width,initial-scale=1\">"
                + "<meta name=\"color-scheme\" content=\"light dark\"><meta name=\"referrer\" content=\"no-referrer\"><meta name=\"format-detection\" content=\"telephone=no\"><link rel=\"icon\" href=\"data:,\">\n"
                + "<title>" + Html(title) + "</title>\n<style>" + Css + "</style></head><body><main>\n<h1>" + Html(title) + "</h1>\n" + body + "</main></body></html>\n";
        }

        public static string List(IList<OutFile> files, string root, DateTime until, bool en)
        {
            var sb = new StringBuilder();
            string hour = until.ToString(en ? "HH:mm" : "HH.mm", CultureInfo.InvariantCulture), get = Html(Lang.In(en, "Unduh"));
            sb.Append("<p>").Append(Html(string.Format(CultureInfo.InvariantCulture, Lang.In(en, "Ketuk Unduh untuk menyimpan ke HP. Halaman ini berlaku sampai pukul {0}, atau sampai kartu di laptop ditutup."), hour))).Append("</p>\n<ul>\n");
            for (int i = 0; i < files.Count; i++)
            {
                string name = Html(QrOutbox.PhoneName(files[i].Name)), ext = Path.GetExtension(files[i].Name).TrimStart('.').ToUpperInvariant(), size = Size(files[i].Size, en);
                sb.Append("<li><div class=\"t\"><span class=\"n\" dir=\"auto\"><bdi>").Append(name).Append("</bdi></span><span class=\"m\">");
                sb.Append(Html(ext.Length > 0 && ext.Length <= 5 ? ext + ", " + size : size)).Append("</span></div>");
                sb.Append("<a href=\"").Append(root).Append('/').Append(i + 1).Append("\" aria-label=\"").Append(get).Append(' ').Append(name).Append("\">").Append(get).Append("</a></li>\n");
            }
            sb.Append("</ul>\n<p>").Append(Html(Lang.In(en, "Kalau unduhan tidak mulai, buka alamat ini di browser utama HP, bukan dari dalam aplikasi lain."))).Append("</p>\n");
            string title = files.Count == 1 ? Lang.In(en, "1 berkas dari laptop") : string.Format(CultureInfo.InvariantCulture, Lang.In(en, "{0} berkas dari laptop"), files.Count);
            return Shell(en, title, sb.ToString());
        }

        // What happened and what to do
        public static string Note(int code, string back, bool en)
        {
            string title, line;
            if (code == 404)
            {
                title = "Tautan ini tidak berlaku";
                line = "Kartu di laptop mungkin sudah ditutup. Buat QR baru di laptop, lalu pindai lagi.";
            }
            else if (code == 410)
            {
                title = "Berkas ini tidak bisa dibaca";
                line = "Di laptop, berkasnya mungkin sudah dipindah, dihapus, atau sedang dipakai program lain.";
            }
            else
            {
                title = "Permintaan ini tidak bisa dilayani";
                line = "Pindai lagi QR di laptop dengan kamera HP.";
            }
            string body = "<p>" + Html(Lang.In(en, line)) + "</p>\n";
            if (back != null) body += "<a href=\"" + back + "\">" + Html(Lang.In(en, "Kembali ke daftar")) + "</a>\n";
            return Shell(en, Lang.In(en, title), body);
        }

        static string Size(long n, bool en)
        {
            var c = CultureInfo.GetCultureInfo(en ? "en-US" : "id-ID");
            if (n < 1024) return n + " B";
            if (n < 1024 * 1024) return (n / 1024.0).ToString("0", c) + " KB";
            if (n < 1024L * 1024 * 1024) return (n / 1048576.0).ToString("0.0", c) + " MB";
            return (n / 1073741824.0).ToString("0.00", c) + " GB";
        }

        // Indonesian and its neighbours
        static readonly string[] Near = { "id", "in", "ms", "jv", "jw", "su", "min", "ban", "ace", "bug", "mad" };

        // Accept-Language: the most wanted tag decides
        public static bool WantsEnglish(string accept, bool fallback)
        {
            bool en = fallback;
            double best = 0;
            int seen = 0;
            foreach (var part in (accept ?? "").Split(','))
            {
                if (++seen > 12) break;
                var bits = part.Split(';');
                string tag = bits[0].Trim().ToLowerInvariant();
                double q = 1;
                for (int i = 1; i < bits.Length; i++)
                {
                    string b = bits[i].Trim();
                    if (b.StartsWith("q=", StringComparison.OrdinalIgnoreCase)) double.TryParse(b.Substring(2), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out q);
                }
                if (tag.Length == 0 || tag == "*" || q <= best) continue;
                best = q;
                int cut = tag.IndexOf('-');
                en = Array.IndexOf(Near, cut < 0 ? tag : tag.Substring(0, cut)) < 0;
            }
            return en;
        }
    }
}
