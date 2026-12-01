using System;
using System.Text;

namespace Tepi
{
    // Hangul (Revised Romanization) and kana (Hepburn) to Latin; kanji stays
    static class Latin
    {
        static readonly string[] Lead = { "g", "kk", "n", "d", "tt", "r", "m", "b", "pp", "s", "ss", "", "j", "jj", "ch", "k", "t", "p", "h" };
        static readonly string[] Vowel = { "a", "ae", "ya", "yae", "eo", "e", "yeo", "ye", "o", "wa", "wae", "oe", "yo", "u", "wo", "we", "wi", "yu", "eu", "ui", "i" };
        // Final as heard at a syllable's end, and as carried to a silent next start
        static readonly string[] Tail = { "", "k", "k", "k", "n", "n", "n", "t", "l", "k", "m", "l", "l", "l", "p", "l", "m", "p", "p", "t", "t", "ng", "t", "t", "k", "t", "p", "t" };
        static readonly string[] Carry = { "", "g", "kk", "ks", "n", "nj", "n", "d", "r", "lg", "lm", "lb", "ls", "lt", "lp", "r", "m", "b", "bs", "s", "ss", "", "j", "ch", "k", "t", "p", "" };

        // U+3041..U+3094 in order
        static readonly string[] Kana =
        {
            "a", "a", "i", "i", "u", "u", "e", "e", "o", "o",
            "ka", "ga", "ki", "gi", "ku", "gu", "ke", "ge", "ko", "go",
            "sa", "za", "shi", "ji", "su", "zu", "se", "ze", "so", "zo",
            "ta", "da", "chi", "ji", "", "tsu", "zu", "te", "de", "to", "do",
            "na", "ni", "nu", "ne", "no",
            "ha", "ba", "pa", "hi", "bi", "pi", "fu", "bu", "pu", "he", "be", "pe", "ho", "bo", "po",
            "ma", "mi", "mu", "me", "mo",
            "ya", "ya", "yu", "yu", "yo", "yo",
            "ra", "ri", "ru", "re", "ro",
            "wa", "wa", "i", "e", "o", "n", "vu",
        };

        static bool IsHangul(char c) { return c >= 0xAC00 && c <= 0xD7A3; }

        static bool IsKanji(char c) { return (c >= 0x4E00 && c <= 0x9FFF) || (c >= 0x3400 && c <= 0x4DBF) || c == '々'; }

        // Katakana folds onto hiragana
        static int KanaAt(char c)
        {
            if (c >= 0x30A1 && c <= 0x30F4) c = (char)(c - 0x60);
            return c >= 0x3041 && c <= 0x3094 ? c - 0x3041 : -1;
        }

        public static bool Has(string s)
        {
            foreach (char c in s) if (IsHangul(c) || KanaAt(c) >= 0) return true;
            return false;
        }

        public static string Of(string s)
        {
            if (string.IsNullOrEmpty(s) || !Has(s)) return s ?? "";
            var sb = new StringBuilder(s.Length * 3);
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if (IsHangul(c)) { i = Syllables(s, i, sb) - 1; continue; }
                if (KanaAt(c) >= 0 || c == 'ー')
                {
                    // Space where kana meets kanji
                    if (sb.Length > 0 && IsKanji(sb[sb.Length - 1])) sb.Append(' ');
                    i = KanaRun(s, i, sb) - 1;
                    if (i + 1 < s.Length && IsKanji(s[i + 1])) sb.Append(' ');
                    continue;
                }
                sb.Append(c);
            }
            return sb.ToString();
        }

        // A run of Hangul; returns where it ends
        static int Syllables(string s, int i, StringBuilder sb)
        {
            string carried = null;
            for (; i < s.Length && IsHangul(s[i]); i++)
            {
                int n = s[i] - 0xAC00, lead = n / 588, vowel = n % 588 / 28, tail = n % 28;
                sb.Append(carried ?? Lead[lead]).Append(Vowel[vowel]);
                carried = null;
                bool silentNext = i + 1 < s.Length && IsHangul(s[i + 1]) && (s[i + 1] - 0xAC00) / 588 == 11;
                // Final slides onto a silent start; ㅎ goes quiet
                if (tail != 0 && tail != 21 && silentNext) carried = Carry[tail];
                else sb.Append(Tail[tail]);
            }
            return i;
        }

        static int KanaRun(string s, int i, StringBuilder sb)
        {
            bool doubleNext = false;
            for (; i < s.Length; i++)
            {
                char c = s[i];
                if (c == 'ー') { if (sb.Length > 0) sb.Append(LastVowel(sb)); continue; }
                int k = KanaAt(c);
                if (k < 0) break;
                if (c == 'っ' || c == 'ッ') { doubleNext = true; continue; }
                string r = Kana[k];
                // Small ya/yu/yo and small vowels join the kana before
                if (i + 1 < s.Length)
                {
                    int nk = KanaAt(s[i + 1]);
                    char small = nk >= 0 ? (char)(0x3041 + nk) : '\0';
                    if (small == 'ゃ' || small == 'ゅ' || small == 'ょ')
                    {
                        string y = Kana[nk];
                        r = r == "shi" || r == "chi" || r == "ji" ? r.Substring(0, r.Length - 1) + y.Substring(1) : r.EndsWith("i") ? r.Substring(0, r.Length - 1) + y : r + y;
                        i++;
                    }
                    else if (small == 'ぁ' || small == 'ぃ' || small == 'ぇ' || small == 'ぉ')
                    {
                        string stem = r == "fu" ? "f" : r == "vu" ? "v" : r.Length > 1 ? r.Substring(0, r.Length - 1) : r;
                        r = stem + Kana[nk];
                        i++;
                    }
                }
                if (doubleNext && r.Length > 0 && "aiueon".IndexOf(r[0]) < 0) sb.Append(r.StartsWith("ch") ? 't' : r[0]);
                doubleNext = false;
                sb.Append(r);
            }
            return i;
        }

        static char LastVowel(StringBuilder sb)
        {
            for (int i = sb.Length - 1; i >= 0; i--) if ("aiueo".IndexOf(sb[i]) >= 0) return sb[i];
            return '-';
        }
    }
}
