using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace Tepi
{
    // Keeps secrets out of clipboard history
    static class ClipGuard
    {
        const RegexOptions Opt = RegexOptions.CultureInvariant;

        // Well-known token shapes
        static readonly Regex Known = new Regex(
            @"-----BEGIN [A-Z ]*PRIVATE KEY-----|(?<![A-Za-z0-9])(gh[pousr]_[A-Za-z0-9]{30,}|github_pat_[A-Za-z0-9_]{40,}|glpat-[A-Za-z0-9_\-]{20,}|xox[abposr]-[A-Za-z0-9\-]{10,}" +
            @"|sk-[A-Za-z0-9_\-]{20,}|sk_(live|test)_[A-Za-z0-9]{20,}|rk_live_[A-Za-z0-9]{20,}|(AKIA|ASIA)[0-9A-Z]{16}|AIza[0-9A-Za-z_\-]{35}|ya29\.[0-9A-Za-z_\-]{20,}" +
            @"|npm_[A-Za-z0-9]{36}|pypi-[A-Za-z0-9_\-]{50,}|hf_[A-Za-z0-9]{30,}|(ntn|secret)_[A-Za-z0-9]{30,}|gsk_[A-Za-z0-9]{40,}|r8_[A-Za-z0-9]{30,}|shpat_[a-fA-F0-9]{32}" +
            @"|SG\.[A-Za-z0-9_\-]{16,}\.[A-Za-z0-9_\-]{16,}|eyJ[A-Za-z0-9_\-]{10,}\.eyJ[A-Za-z0-9_\-]{10,}\.[A-Za-z0-9_\-]{10,})", Opt);
        static readonly Regex UrlLogin = new Regex(@"(?<![a-z0-9+.\-])[a-z][a-z0-9+.\-]{0,15}://[^\s/:@]{1,200}:[^\s/@]{1,200}@", Opt | RegexOptions.IgnoreCase);
        static readonly Regex UrlKey = new Regex(@"[?&](access_token|id_token|refresh_token|api_?key|token|sig|signature|password|passwd|secret|client_secret|x-amz-signature)=[^&\s#]{8,}", Opt | RegexOptions.IgnoreCase);
        static readonly Regex Email = new Regex(@"^[^@\s]+@[^@\s]+\.[A-Za-z]{2,}$", Opt);
        static readonly Regex Bearer = new Regex(@"\b(bearer|basic)\s+[A-Za-z0-9\-._~+/]{20,}=*", Opt | RegexOptions.IgnoreCase);
        // KEY=value lines, as in .env files
        static readonly Regex Assign = new Regex(
            @"^[ \t]*(export[ \t]+|set[ \t]+)?[\w.\-]{0,40}(pass(word|wd)?|pwd|secret|token|api[_\-]?key|access[_\-]?key|private[_\-]?key|auth|credential)s?[\w.\-]{0,40}[""']?\s*[:=]\s*[""']?(?<v>[^\s""'()\[\]{}<>;,]{8,})[""']?\s*[;,]?\s*$",
            Opt | RegexOptions.IgnoreCase | RegexOptions.Multiline);

        public static bool Secret(string text)
        {
            if (string.IsNullOrEmpty(text)) return false;
            // Long text: only look at its start
            string s = text.Length > 20000 ? text.Substring(0, 20000) : text;
            if (Known.IsMatch(s) || UrlLogin.IsMatch(s) || UrlKey.IsMatch(s) || Bearer.IsMatch(s)) return true;
            foreach (Match m in Assign.Matches(s)) if (Randomish(m.Groups["v"].Value)) return true;
            string t = s.Trim();
            return t.Length >= 8 && t.Length <= 200 && t.IndexOfAny(new[] { ' ', '\t', '\r', '\n' }) < 0 && LoneSecret(t);
        }

        // One bare word: password or key shaped
        static bool LoneSecret(string t)
        {
            if (t.Contains("://") || t.Contains("\\") || t.StartsWith("/") || t.StartsWith("~") || Email.IsMatch(t)) return false;
            if (t.Length > 2 && t[1] == ':') return false;
            int lower = 0, upper = 0, digit = 0, symbol = 0, hex = 0, flips = 0;
            int last = -1;
            foreach (char ch in t)
            {
                int cls;
                if (ch >= 'a' && ch <= 'z') { lower++; cls = 0; }
                else if (ch >= 'A' && ch <= 'Z') { upper++; cls = 0; }
                else if (ch >= '0' && ch <= '9') { digit++; cls = 1; }
                else { if (ch != '_' && ch != '-' && ch != '.') symbol++; cls = 2; }
                if ((ch >= '0' && ch <= '9') || (ch >= 'a' && ch <= 'f') || (ch >= 'A' && ch <= 'F')) hex++;
                if (last >= 0 && cls != last && cls != 2 && last != 2) flips++;
                if (cls != 2) last = cls;
            }
            // Hashes, colours, numbers stay
            if (hex == t.Length || digit == t.Length) return false;
            if (t.Length <= 64 && lower > 0 && upper > 0 && digit > 0 && symbol > 0) return true;
            return t.Length >= 20 && t.IndexOf('.') < 0 && lower > 0 && upper > 0 && digit >= 3 && flips >= 4 && Entropy(t) >= 3.5;
        }

        static bool Randomish(string v)
        {
            bool letter = false, num = false;
            foreach (char ch in v)
            {
                if (char.IsLetter(ch)) letter = true;
                else if (char.IsDigit(ch)) num = true;
            }
            if (letter && num) return true;
            return v.Length >= 20 && v.IndexOf('.') < 0 && Entropy(v) >= 3.5;
        }

        static double Entropy(string s)
        {
            var count = new Dictionary<char, int>();
            foreach (char ch in s) { int n; count.TryGetValue(ch, out n); count[ch] = n + 1; }
            double e = 0;
            foreach (int n in count.Values) { double q = (double)n / s.Length; e -= q * Math.Log(q, 2); }
            return e;
        }

        // Bare key with a known start
        static readonly Regex Prefixed = new Regex(
            @"^(sk-|sk_|rk_|pk_live_|gh[pousr]_|github_pat_|glpat-|xox[a-z]?-|AKIA|ASIA|eyJ|AIza|ya29\.|hf_|npm_|gsk_)[A-Za-z0-9_\-.=+/]{8,}$", Opt);
        static readonly char[] Blank = { ' ', '\t', '\r', '\n' };

        // Stricter than history: anything key shaped stays on the laptop
        public static bool Risky(string text)
        {
            if (string.IsNullOrEmpty(text)) return false;
            if (Secret(text)) return true;
            string t = text.Trim();
            if (t.Length < 8 || t.Length > 128 || t.IndexOfAny(Blank) >= 0) return false;
            if (Prefixed.IsMatch(t)) return true;
            if (t.Length < 16) return false;
            if (t.Contains("://") || t.Contains("\\") || t.StartsWith("/") || t.StartsWith("~") || t.StartsWith("www.", StringComparison.OrdinalIgnoreCase) || Email.IsMatch(t)) return false;
            if (t.Length > 2 && t[1] == ':') return false;
            int lower = 0, upper = 0, digit = 0, hex = 0;
            foreach (char ch in t)
            {
                if (ch >= 'a' && ch <= 'z') lower++;
                else if (ch >= 'A' && ch <= 'Z') upper++;
                else if (ch >= '0' && ch <= '9') digit++;
                if ((ch >= '0' && ch <= '9') || (ch >= 'a' && ch <= 'f') || (ch >= 'A' && ch <= 'F') || ch == '-') hex++;
            }
            // Long hex: keys, UUIDs
            if (hex == t.Length) return t.Length >= 32 && digit > 0;
            if (lower + upper == 0 || digit == 0) return false;
            double e = Entropy(t);
            if (lower > 0 && upper > 0) return e >= 3.0;
            return t.Length >= 24 && e >= 3.5;
        }

        public const int OfferMax = 64 * 1024;

        static string Same(string s) { return s == null ? null : s.Replace("\r\n", "\n").Trim(); }

        // Worth offering to the phone: text, not too big, new, not a secret, not what came from it
        public static bool Offerable(string text, string lastOffered, string fromPhone)
        {
            if (string.IsNullOrWhiteSpace(text)) return false;
            if (text.Length > OfferMax || System.Text.Encoding.UTF8.GetByteCount(text) > OfferMax) return false;
            string s = Same(text);
            if (s == Same(lastOffered) || s == Same(fromPhone)) return false;
            return !Risky(text);
        }

        // Password managers mark their copies
        public static bool Excluded(IDataObject data)
        {
            if (data.GetDataPresent("ExcludeClipboardContentFromMonitorProcessing") || data.GetDataPresent("Clipboard Viewer Ignore")) return true;
            return Flag(data, "CanIncludeInClipboardHistory") == 0;
        }

        // DWORD format: -1 when absent
        static int Flag(IDataObject data, string format)
        {
            if (!data.GetDataPresent(format)) return -1;
            object raw = data.GetData(format);
            var ms = raw as MemoryStream;
            if (ms != null && ms.Length >= 4) return BitConverter.ToInt32(ms.ToArray(), 0);
            var bytes = raw as byte[];
            if (bytes != null && bytes.Length >= 4) return BitConverter.ToInt32(bytes, 0);
            return -1;
        }
    }
}
