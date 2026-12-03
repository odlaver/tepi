using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Threading;

namespace Tepi
{
    // Upload-only LAN inbox behind a QR code
    class QrInbox
    {
        readonly object sync = new object();
        readonly string token, dir;
        readonly bool english;
        readonly List<TcpClient> live = new List<TcpClient>();
        Semaphore slots;
        TcpListener listener;
        string host;
        long reserved;
        int files, misses, ids, busy;
        volatile bool closed;

        public readonly IPAddress Bind;
        public int Port;
        public long FileCap = 500L * 1024 * 1024, TotalCap = 2048L * 1024 * 1024;
        public int CountCap = 50, HeadCap = 8 * 1024, SlotCap = 4, MissCap = 30;
        // Whole head, one read, slow body
        public int HeadMs = 10000, ReadMs = 15000, StallMs = 30000, MinRate = 4096;
        public volatile bool KeepOpen;

        // Id, name, bytes so far, size
        public event Action<int, string, long, long> Moved;
        public event Action<int, string, string> Received;
        public event Action<int, string> Failed;
        public event Action Batch;
        public event Action Abused;

        public QrInbox(IPAddress bind, string dir, bool english)
        {
            Bind = bind;
            this.dir = dir;
            this.english = english;
            var b = new byte[16];
            using (var rng = RandomNumberGenerator.Create()) rng.GetBytes(b);
            token = Convert.ToBase64String(b).TrimEnd('=').Replace('+', '-').Replace('/', '_');
        }

        public string Url { get { return "http://" + host + "/t/" + token; } }
        public int Busy { get { return Thread.VolatileRead(ref busy); } }

        public bool Start(int port)
        {
            try
            {
                slots = new Semaphore(SlotCap, SlotCap);
                listener = new TcpListener(Bind, port) { ExclusiveAddressUse = true };
                listener.Start(8);
                Port = ((IPEndPoint)listener.LocalEndpoint).Port;
                host = Bind + ":" + Port;
            }
            catch (Exception ex) { Log.Write("terima listen: " + ex.Message); return false; }
            new Thread(Prof.Wrap(Accept)) { IsBackground = true, Name = "terima" }.Start();
            return true;
        }

        // No new requests; running uploads finish
        public void StopAccepting()
        {
            try { if (listener != null) listener.Stop(); }
            catch (Exception ex) { Log.Write("terima stop: " + ex.Message); }
        }

        // Everything ends, half files deleted
        public void Close()
        {
            closed = true;
            StopAccepting();
            lock (sync) foreach (var c in live) try { c.Client.Close(0); } catch (Exception) { }
        }

        void Accept()
        {
            var own = listener;
            while (!closed)
            {
                TcpClient c;
                try { c = own.AcceptTcpClient(); }
                catch (InvalidOperationException) { return; }
                catch (SocketException ex)
                {
                    if (ex.SocketErrorCode == SocketError.Interrupted || closed) return;
                    Log.Write("terima accept: " + ex.Message);
                    Thread.Sleep(300);
                    continue;
                }
                var peer = c.Client.RemoteEndPoint as IPEndPoint;
                if (closed || peer == null || !IsPrivate(peer.Address) || !slots.WaitOne(0)) { Drop(c); continue; }
                lock (sync) live.Add(c);
                Interlocked.Increment(ref busy);
                new Thread(delegate ()
                {
                    try { Serve(c); }
                    finally
                    {
                        lock (sync) live.Remove(c);
                        Interlocked.Decrement(ref busy);
                        slots.Release();
                    }
                }) { IsBackground = true, Name = "terima req" }.Start();
            }
        }

        static void Drop(TcpClient c)
        {
            try { c.Client.Close(0); } catch (Exception) { }
        }

        // RFC 1918, link-local, ULA, loopback
        public static bool IsPrivate(IPAddress a)
        {
            if (a == null) return false;
            if (a.IsIPv4MappedToIPv6) a = a.MapToIPv4();
            var b = a.GetAddressBytes();
            if (a.AddressFamily == AddressFamily.InterNetwork)
                return b[0] == 10 || (b[0] == 172 && b[1] >= 16 && b[1] <= 31) || (b[0] == 192 && b[1] == 168) || (b[0] == 169 && b[1] == 254) || b[0] == 127;
            if (a.AddressFamily == AddressFamily.InterNetworkV6)
                return IPAddress.IsLoopback(a) || a.IsIPv6LinkLocal || (b[0] & 0xFE) == 0xFC;
            return false;
        }

        // First up interface with a gateway and a private IPv4
        public static IPAddress LanAddress()
        {
            foreach (var s in PhoneLink.Addresses())
            {
                IPAddress a;
                if (!IPAddress.TryParse(s, out a) || IPAddress.IsLoopback(a)) continue;
                var b = a.GetAddressBytes();
                if (IsPrivate(a) && b[0] != 169) return a;
            }
            return null;
        }

        class Req
        {
            public string Method, Path, Query = "";
            public readonly Dictionary<string, string> Head = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            public byte[] Early;
        }

        void Serve(TcpClient c)
        {
            try
            {
                c.NoDelay = true;
                c.SendTimeout = ReadMs;
                c.ReceiveTimeout = Math.Min(ReadMs, 5000);
                var s = c.GetStream();
                Req r;
                int bad = Read(s, out r);
                if (bad != 0) { Reply(s, bad, null); return; }
                string rest;
                if (!r.Path.StartsWith("/t/", StringComparison.Ordinal)) { Reply(s, 404, null); return; }
                if (!Owns(r.Path.Substring(3), out rest))
                {
                    bool abuse;
                    lock (sync) abuse = ++misses == MissCap;
                    if (abuse) Raise(Abused);
                    Reply(s, 404, null);
                    return;
                }
                if (r.Method == "GET" && rest.Length == 0 && r.Query.Length == 0)
                {
                    Reply(s, 200, Encoding.UTF8.GetBytes(TerimaPage.Html(english, FileCap)), "text/html; charset=utf-8");
                    return;
                }
                string origin;
                if (r.Method != "POST" || (r.Head.TryGetValue("Origin", out origin) && !string.Equals(origin, "http://" + host, StringComparison.OrdinalIgnoreCase))) { Reply(s, r.Method == "POST" ? 403 : 404, null); return; }
                if (rest == "/f") { Upload(c, s, r); return; }
                if (rest == "/done" && r.Query.Length == 0 && Length(r) == 0)
                {
                    Reply(s, 200, Encoding.ASCII.GetBytes(KeepOpen ? "{\"ok\":true,\"open\":true}" : "{\"ok\":true,\"open\":false}"));
                    Raise(Batch);
                    return;
                }
                Reply(s, 404, null);
            }
            catch (Exception ex) { if (!closed) Log.Write("terima serve: " + ex.GetType().Name); }
            finally { try { c.Close(); } catch (Exception) { } }
        }

        // Token segment, constant time; rest after it
        bool Owns(string after, out string rest)
        {
            int slash = after.IndexOf('/');
            string got = slash < 0 ? after : after.Substring(0, slash);
            rest = slash < 0 ? "" : after.Substring(slash);
            if (got.Length != token.Length) return false;
            int d = 0;
            for (int i = 0; i < got.Length; i++) d |= got[i] ^ token[i];
            return d == 0;
        }

        static long Length(Req r)
        {
            string v;
            if (!r.Head.TryGetValue("Content-Length", out v)) return 0;
            long n;
            return long.TryParse(v, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out n) ? n : -1;
        }

        // Strict HTTP/1.1 head; 0 when fine
        int Read(NetworkStream s, out Req r)
        {
            r = null;
            int started = Environment.TickCount, end = -1, have = 0;
            var buf = new byte[HeadCap + 1];
            while (end < 0)
            {
                if (Environment.TickCount - started > HeadMs) return 408;
                if (have >= buf.Length) return 431;
                int n;
                try { n = s.Read(buf, have, buf.Length - have); }
                catch (IOException) { return 408; }
                if (n <= 0) return 400;
                int from = Math.Max(0, have - 3);
                have += n;
                for (int i = from; i + 3 < have; i++)
                    if (buf[i] == 13 && buf[i + 1] == 10 && buf[i + 2] == 13 && buf[i + 3] == 10) { end = i; break; }
                if (end < 0 && have > HeadCap) return 431;
            }
            for (int i = 0; i < end; i++)
            {
                byte b = buf[i];
                if (b == 13 && i + 1 < end && buf[i + 1] == 10) { i++; continue; }
                if (b < 32 && b != 9 || b > 126) return 400;
            }
            var lines = Encoding.ASCII.GetString(buf, 0, end).Split(new[] { "\r\n" }, StringSplitOptions.None);
            var parts = lines[0].Split(' ');
            if (parts.Length != 3 || parts[2] != "HTTP/1.1" || (parts[0] != "GET" && parts[0] != "POST")) return 400;
            if (parts[1].Length == 0 || parts[1].Length > 2048 || parts[1][0] != '/') return 400;
            r = new Req { Method = parts[0] };
            int q = parts[1].IndexOf('?');
            r.Path = q < 0 ? parts[1] : parts[1].Substring(0, q);
            if (q >= 0) r.Query = parts[1].Substring(q + 1);
            for (int i = 1; i < lines.Length; i++)
            {
                string l = lines[i];
                int colon = l.IndexOf(':');
                if (colon <= 0 || !Token(l, colon)) return 400;
                string name = l.Substring(0, colon), value = l.Substring(colon + 1).Trim(' ', '\t');
                if (r.Head.ContainsKey(name)) { if (name.Equals("Host", StringComparison.OrdinalIgnoreCase) || name.Equals("Content-Length", StringComparison.OrdinalIgnoreCase)) return 400; continue; }
                r.Head[name] = value;
            }
            string h;
            if (!r.Head.TryGetValue("Host", out h) || !string.Equals(h, host, StringComparison.OrdinalIgnoreCase)) return 400;
            if (r.Head.ContainsKey("Transfer-Encoding")) return 501;
            if (Length(r) < 0) return 400;
            r.Early = new byte[have - end - 4];
            Array.Copy(buf, end + 4, r.Early, 0, r.Early.Length);
            return 0;
        }

        // Header names: RFC 9110 token characters
        static bool Token(string l, int colon)
        {
            for (int i = 0; i < colon; i++)
            {
                char ch = l[i];
                if (!(char.IsLetterOrDigit(ch) && ch < 128) && "!#$%&'*+-.^_`|~".IndexOf(ch) < 0) return false;
            }
            return true;
        }

        static string Param(string query, string key)
        {
            foreach (var pair in query.Split('&'))
            {
                int eq = pair.IndexOf('=');
                if (eq > 0 && pair.Substring(0, eq) == key)
                    try { return Uri.UnescapeDataString(pair.Substring(eq + 1).Replace('+', ' ')); }
                    catch (Exception) { return null; }
            }
            return null;
        }

        void Upload(TcpClient c, NetworkStream s, Req r)
        {
            long size = Length(r), said;
            string raw = Param(r.Query, "n"), sz = Param(r.Query, "s");
            if (!r.Head.ContainsKey("Content-Length") || raw == null || raw.Length > 1024 || sz == null || !long.TryParse(sz, out said) || said != size) { Reply(s, 400, Err("bad")); return; }
            if (size > FileCap) { Reply(s, 413, Err("big")); return; }
            string name = CleanName(raw);
            int id;
            lock (sync)
            {
                if (closed) { Reply(s, 404, null); return; }
                if (files >= CountCap) { Reply(s, 429, Err("many")); return; }
                if (reserved + size > TotalCap) { Reply(s, 413, Err("total")); return; }
                files++;
                reserved += size;
                id = ++ids;
            }
            bool ok = false;
            string part = null;
            FileStream fs = null;
            try
            {
                Directory.CreateDirectory(dir);
                if (!Room(size)) { Reply(s, 507, Err("disk")); return; }
                string str;
                if (r.Head.TryGetValue("Expect", out str))
                {
                    if (!str.Equals("100-continue", StringComparison.OrdinalIgnoreCase)) { Reply(s, 417, null); return; }
                    var go = Encoding.ASCII.GetBytes("HTTP/1.1 100 Continue\r\n\r\n");
                    s.Write(go, 0, go.Length);
                }
                part = Path.Combine(dir, ".tepi-" + Guid.NewGuid().ToString("N") + ".part");
                fs = new FileStream(part, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920);
                File.SetAttributes(part, FileAttributes.Hidden);
                Raise(Moved, id, name, 0, size);
                c.ReceiveTimeout = ReadMs;
                long got = Math.Min(size, r.Early.Length);
                fs.Write(r.Early, 0, (int)got);
                var buf = new byte[65536];
                int start = Environment.TickCount, told = start;
                while (got < size)
                {
                    if (closed) return;
                    int n = s.Read(buf, 0, (int)Math.Min(buf.Length, size - got));
                    if (n <= 0) return;
                    fs.Write(buf, 0, n);
                    got += n;
                    int now = Environment.TickCount, ms = now - start;
                    // Trickling clients lose their slot
                    if (ms > StallMs && got * 1000 / ms < MinRate) return;
                    if (now - told >= 150) { told = now; Raise(Moved, id, name, got, size); }
                }
                fs.Dispose();
                fs = null;
                string final = Place(part, name);
                part = null;
                MarkDownloaded(final);
                ok = true;
                Reply(s, 200, Encoding.ASCII.GetBytes("{\"ok\":true}"));
                var h = Received;
                if (h != null) h(id, final, Path.GetFileName(final));
            }
            catch (IOException) { }
            catch (Exception ex) { Log.Write("terima upload: " + ex.GetType().Name); }
            finally
            {
                if (fs != null) fs.Dispose();
                if (part != null) try { File.Delete(part); } catch (Exception) { }
                if (!ok)
                {
                    lock (sync) { files--; reserved -= size; }
                    var f = Failed;
                    if (f != null) f(id, name);
                }
            }
        }

        bool Room(long size)
        {
            try { return new DriveInfo(Path.GetPathRoot(Path.GetFullPath(dir))).AvailableFreeSpace > size + 256L * 1024 * 1024; }
            catch (Exception) { return true; }
        }

        static readonly object placing = new object();

        // Temp file to a free name inside dir
        string Place(string part, string name)
        {
            string root = Path.GetFullPath(dir).TrimEnd('\\');
            lock (placing)
            {
                string final = Unique(root, name);
                if (!string.Equals(Path.GetDirectoryName(Path.GetFullPath(final)), root, StringComparison.OrdinalIgnoreCase)) throw new IOException("outside");
                File.Move(part, final);
                File.SetAttributes(final, FileAttributes.Normal);
                return final;
            }
        }

        public static string Unique(string dir, string name)
        {
            string path = Path.Combine(dir, name), stem = Path.GetFileNameWithoutExtension(name), ext = Path.GetExtension(name);
            for (int i = 2; File.Exists(path) || Directory.Exists(path); i++) path = Path.Combine(dir, stem + " (" + i + ")" + ext);
            return path;
        }

        static readonly string[] Reserved = { "CON", "PRN", "AUX", "NUL", "CONIN$", "CONOUT$", "CLOCK$" };

        // Last segment, safe characters, no device names
        public static string CleanName(string raw)
        {
            string n = raw ?? "";
            n = n.Substring(Math.Max(n.LastIndexOf('/'), n.LastIndexOf('\\')) + 1);
            var sb = new StringBuilder(n.Length);
            foreach (char ch in n)
            {
                bool bidi = (ch >= '‪' && ch <= '‮') || (ch >= '⁦' && ch <= '⁩') || ch == '‎' || ch == '‏';
                sb.Append(ch < 32 || ch == 127 || bidi || "<>:\"/\\|?*".IndexOf(ch) >= 0 ? '_' : ch);
            }
            n = sb.ToString().Trim().TrimEnd('.', ' ');
            if (n.Length == 0 || n.Trim('.').Length == 0) n = "berkas";
            int dot = n.IndexOf('.');
            string stem = (dot < 0 ? n : n.Substring(0, dot)).TrimEnd(' ').ToUpperInvariant();
            bool device = Array.IndexOf(Reserved, stem) >= 0 || (stem.Length == 4 && (stem.StartsWith("COM") || stem.StartsWith("LPT")) && "0123456789¹²³".IndexOf(stem[3]) >= 0);
            if (device) n = "_" + n;
            if (n.Length > 120)
            {
                string ext = Path.GetExtension(n);
                if (ext.Length > 16) ext = "";
                int keep = 120 - ext.Length;
                if (char.IsHighSurrogate(n[keep - 1])) keep--;
                n = n.Substring(0, keep).TrimEnd('.', ' ') + ext;
            }
            return n;
        }

        [System.Runtime.InteropServices.DllImport("kernel32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode, SetLastError = true)]
        static extern Microsoft.Win32.SafeHandles.SafeFileHandle CreateFile(string name, uint access, uint share, IntPtr sec, uint mode, uint flags, IntPtr template);

        // Mark of the web: SmartScreen still checks
        static void MarkDownloaded(string path)
        {
            using (var h = CreateFile(path + ":Zone.Identifier", 0x40000000, 0, IntPtr.Zero, 2, 0, IntPtr.Zero))
            {
                if (h.IsInvalid) return;
                using (var fs = new FileStream(h, FileAccess.Write))
                {
                    var b = Encoding.ASCII.GetBytes("[ZoneTransfer]\r\nZoneId=3\r\n");
                    fs.Write(b, 0, b.Length);
                }
            }
        }

        static byte[] Err(string code) { return Encoding.ASCII.GetBytes("{\"ok\":false,\"e\":\"" + code + "\"}"); }

        static string Reason(int code)
        {
            switch (code)
            {
                case 200: return "OK";
                case 400: return "Bad Request";
                case 403: return "Forbidden";
                case 404: return "Not Found";
                case 408: return "Request Timeout";
                case 413: return "Content Too Large";
                case 417: return "Expectation Failed";
                case 429: return "Too Many Requests";
                case 431: return "Request Header Fields Too Large";
                case 501: return "Not Implemented";
                default: return "Insufficient Storage";
            }
        }

        static void Reply(NetworkStream s, int code, byte[] body, string type = "application/json")
        {
            if (body == null) body = new byte[0];
            var sb = new StringBuilder();
            sb.Append("HTTP/1.1 ").Append(code).Append(' ').Append(Reason(code)).Append("\r\n");
            sb.Append("Content-Type: ").Append(type).Append("\r\nContent-Length: ").Append(body.Length).Append("\r\n");
            sb.Append("Cache-Control: no-store\r\nX-Content-Type-Options: nosniff\r\nReferrer-Policy: no-referrer\r\nX-Frame-Options: DENY\r\n");
            sb.Append("Content-Security-Policy: default-src 'none'; script-src 'unsafe-inline'; style-src 'unsafe-inline'; connect-src 'self'; img-src data:; base-uri 'none'; form-action 'none'; frame-ancestors 'none'\r\n");
            sb.Append("Connection: close\r\n\r\n");
            try
            {
                var head = Encoding.ASCII.GetBytes(sb.ToString());
                s.Write(head, 0, head.Length);
                s.Write(body, 0, body.Length);
                s.Flush();
            }
            catch (Exception) { }
        }

        void Raise(Action a) { if (a != null) a(); }

        void Raise(Action<int, string, long, long> a, int id, string name, long got, long size) { if (a != null) a(id, name, got, size); }
    }
}
