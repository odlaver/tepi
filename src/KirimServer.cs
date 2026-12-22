using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text;
using System.Threading;

namespace Tepi
{
    // One offered file, known by number
    class OutFile
    {
        public string Path, Name;
        public long Size;
    }

    // What the card shows per file
    struct OutState
    {
        public int Times, Live;
        public float Part;
    }

    // Laptop address the phone can reach
    class NetSpot
    {
        public IPAddress Address;
        // Adapter, address and gateway together
        public string Key;

        // Wi-Fi first: the phone is there
        public static NetSpot Find()
        {
            NetSpot best = null;
            int top = 0;
            try
            {
                foreach (var ni in NetworkInterface.GetAllNetworkInterfaces())
                {
                    var kind = ni.NetworkInterfaceType;
                    if (ni.OperationalStatus != OperationalStatus.Up || kind == NetworkInterfaceType.Loopback || kind == NetworkInterfaceType.Tunnel || kind == NetworkInterfaceType.Ppp) continue;
                    var props = ni.GetIPProperties();
                    string gates = "";
                    foreach (var gw in props.GatewayAddresses)
                        if (gw.Address.AddressFamily == AddressFamily.InterNetwork && !gw.Address.Equals(IPAddress.Any)) gates += gw.Address + " ";
                    bool wifi = kind == NetworkInterfaceType.Wireless80211;
                    int rank = gates.Length > 0 ? (wifi ? 3 : 2) : wifi ? 1 : 0;
                    if (rank <= top) continue;
                    foreach (var ua in props.UnicastAddresses)
                    {
                        if (!Usable(ua.Address)) continue;
                        best = new NetSpot { Address = ua.Address, Key = ni.Id + "|" + ua.Address + "|" + gates };
                        top = rank;
                        break;
                    }
                }
            }
            catch (Exception ex) { Log.Write("kirim network: " + ex.GetType().Name); }
            return best;
        }

        // Private IPv4, not self-assigned
        public static bool Usable(IPAddress a)
        {
            return a.AddressFamily == AddressFamily.InterNetwork && QrInbox.IsPrivate(a) && !IPAddress.IsLoopback(a) && a.GetAddressBytes()[0] != 169;
        }
    }

    // Download-only LAN server behind a QR code
    class QrOutbox
    {
        // One connection and what it sends
        class Link
        {
            public TcpClient Client;
            public IPAddress Peer;
            public Take Take;
            // From, to, ended cleanly
            public long[] Span;
        }

        // What one phone has of one file
        class Take
        {
            public IPAddress Peer;
            public int File, Live;
            public long Size;
            public readonly List<long[]> Spans = new List<long[]>();
        }

        class Req
        {
            public string Method, Path;
            public readonly Dictionary<string, string> Head = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            public string Get(string name)
            {
                string v;
                return Head.TryGetValue(name, out v) ? v : null;
            }
        }

        const int Silent = -1, Block = 65536, Stack = 262144;
        readonly object sync = new object();
        readonly string token;
        readonly bool english;
        readonly OutFile[] files;
        readonly int[] times;
        readonly List<Link> live = new List<Link>();
        readonly List<Take> takes = new List<Take>();
        readonly Dictionary<IPAddress, int> misses = new Dictionary<IPAddress, int>();
        TcpListener listener;
        Timer expiry;
        Stopwatch age;
        DateTime until;
        string host;
        int life, downloads;
        volatile bool open, accepting, seen;

        public readonly IPAddress Bind;
        public int Port;
        // Head, connections, wrong tokens per address
        public int HeadCap = 8 * 1024, SlotCap = 16, PeerCap = 8, MissCap = 20;
        // Head, small answer, stalled, last downloads
        public int HeadMs = 10000, ReplyMs = 15000, StallMs = 120000, DrainMs = 30 * 60000;

        // First visit, download starts and ends, expiry
        public event Action Changed;

        public QrOutbox(IPAddress bind, IList<OutFile> offered, bool english)
        {
            if (!QrInbox.IsPrivate(bind)) throw new ArgumentException("bind");
            Bind = bind;
            this.english = english;
            files = new OutFile[offered.Count];
            offered.CopyTo(files, 0);
            times = new int[files.Length];
            var b = new byte[16];
            using (var rng = RandomNumberGenerator.Create()) rng.GetBytes(b);
            token = Convert.ToBase64String(b).TrimEnd('=').Replace('+', '-').Replace('/', '_');
        }

        public string Url { get { return "http://" + host + "/k/" + token; } }
        public bool Accepting { get { return accepting; } }
        public bool Seen { get { return seen; } }
        public int Busy { get { lock (sync) return live.Count; } }
        public int Sending { get { lock (sync) return live.FindAll(x => x.Take != null).Count; } }
        public int Downloads { get { lock (sync) return downloads; } }
        public double Age { get { return age == null ? 0 : age.Elapsed.TotalSeconds; } }
        public double Left { get { return Math.Max(0, life / 1000.0 - Age); } }

        public void Snapshot(OutState[] into)
        {
            lock (sync)
            {
                for (int i = 0; i < into.Length && i < files.Length; i++) into[i] = new OutState { Times = times[i] };
                foreach (var t in takes)
                {
                    if (t.Live == 0 || t.File >= into.Length) continue;
                    into[t.File].Live += t.Live;
                    into[t.File].Part = Math.Max(into[t.File].Part, t.Size > 0 ? (float)((double)Covered(t) / t.Size) : 0);
                }
            }
        }

        public bool Start(int port, int lifeMs)
        {
            try
            {
                listener = new TcpListener(Bind, port) { ExclusiveAddressUse = true };
                listener.Start(16);
                Port = ((IPEndPoint)listener.LocalEndpoint).Port;
                host = Bind + ":" + Port;
            }
            catch (Exception ex) { Log.Write("kirim listen: " + ex.GetType().Name); return false; }
            life = lifeMs;
            age = Stopwatch.StartNew();
            until = DateTime.Now.AddMilliseconds(lifeMs);
            open = accepting = true;
            expiry = new Timer(delegate { Expire(); }, null, lifeMs, Timeout.Infinite);
            new Thread(Prof.Wrap(Accept), Stack) { IsBackground = true, Name = "kirim" }.Start();
            Log.Write("kirim: open, " + files.Length + " files");
            return true;
        }

        // Time is up, later the last downloads
        void Expire()
        {
            if (accepting)
            {
                StopAccepting();
                try { expiry.Change(DrainMs, Timeout.Infinite); } catch (ObjectDisposedException) { }
            }
            else Close();
            Tell();
        }

        // No new requests; running downloads finish
        public void StopAccepting()
        {
            accepting = false;
            try { if (listener != null) listener.Stop(); }
            catch (Exception ex) { Log.Write("kirim stop: " + ex.GetType().Name); }
            lock (sync) foreach (var l in live) if (l.Take == null) Cut(l.Client);
        }

        // Everything ends now
        public void Close()
        {
            bool was = open;
            open = false;
            StopAccepting();
            if (expiry != null) expiry.Dispose();
            lock (sync) foreach (var l in live) Cut(l.Client);
            if (was) Log.Write("kirim: closed, " + Downloads + " downloads");
        }

        void Tell()
        {
            var h = Changed;
            if (h != null) h();
        }

        static void Cut(TcpClient c)
        {
            try { c.Client.Close(0); } catch (Exception) { }
        }

        void Accept()
        {
            var own = listener;
            while (accepting)
            {
                TcpClient c;
                try { c = own.AcceptTcpClient(); }
                catch (InvalidOperationException) { return; }
                catch (SocketException ex)
                {
                    if (ex.SocketErrorCode == SocketError.Interrupted || !accepting) return;
                    Log.Write("kirim accept: " + ex.SocketErrorCode);
                    Thread.Sleep(300);
                    continue;
                }
                Link l = null;
                try
                {
                    var peer = c.Client.RemoteEndPoint as IPEndPoint;
                    l = Admit(c, peer == null ? null : peer.Address);
                    if (l == null) { Cut(c); continue; }
                    var mine = l;
                    new Thread(delegate () { Serve(mine); }, Stack) { IsBackground = true, Name = "kirim req" }.Start();
                }
                catch (Exception ex)
                {
                    Log.Write("kirim admit: " + ex.GetType().Name);
                    Cut(c);
                    if (l != null) lock (sync) live.Remove(l);
                }
            }
        }

        // Private addresses, slots, no token guessers
        Link Admit(TcpClient c, IPAddress a)
        {
            if (a == null || !QrInbox.IsPrivate(a)) return null;
            lock (sync)
            {
                int bad, mine = 0;
                if (!accepting || live.Count >= SlotCap || (misses.TryGetValue(a, out bad) && bad >= MissCap)) return null;
                foreach (var x in live) if (x.Peer.Equals(a)) mine++;
                if (mine >= PeerCap) return null;
                var l = new Link { Client = c, Peer = a };
                live.Add(l);
                return l;
            }
        }

        void Miss(IPAddress a)
        {
            lock (sync)
            {
                int n;
                misses.TryGetValue(a, out n);
                if (n > 0 || misses.Count < 256) misses[a] = n + 1;
            }
        }

        void Serve(Link l)
        {
            try
            {
                var c = l.Client;
                c.NoDelay = true;
                c.SendTimeout = ReplyMs;
                var s = c.GetStream();
                Req r;
                int bad = Read(c, s, out r);
                if (bad == Silent) return;
                bool en = KirimPage.WantsEnglish(r == null ? null : r.Get("Accept-Language"), english), body = r == null || r.Method != "HEAD";
                if (bad != 0) { Note(s, bad, en, null, body); Linger(c, 2000); return; }
                int n = Route(r.Path, l.Peer);
                // Time ran out during the head
                if (!accepting) { Cut(c); return; }
                if (n < 0) { Note(s, 404, en, null, body); Linger(c, 2000); return; }
                if (!seen) { seen = true; Tell(); }
                if (n > 0) { SendFile(l, s, r, n, en, body); return; }
                Reply(s, 200, Encoding.UTF8.GetBytes(KirimPage.List(files, "/k/" + token, until, en)), body, null);
                Linger(c, 2000);
            }
            catch (IOException) { }
            catch (Exception ex) { if (open) Log.Write("kirim serve: " + ex.GetType().Name); }
            finally
            {
                try { l.Client.Close(); } catch (Exception) { }
                lock (sync) live.Remove(l);
                if (l.Take != null || !accepting) Tell();
            }
        }

        // 0 page, 1+ file, -1 neither
        int Route(string path, IPAddress peer)
        {
            if (!path.StartsWith("/k/", StringComparison.Ordinal)) return -1;
            string after = path.Substring(3);
            int slash = after.IndexOf('/');
            if (!Same(slash < 0 ? after : after.Substring(0, slash), token)) { Miss(peer); return -1; }
            return slash < 0 ? 0 : Number(after.Substring(slash + 1));
        }

        // Constant time for equal lengths
        [MethodImpl(MethodImplOptions.NoInlining | MethodImplOptions.NoOptimization)]
        static bool Same(string got, string want)
        {
            if (got.Length != want.Length) return false;
            int d = 0;
            for (int i = 0; i < want.Length; i++) d |= got[i] ^ want[i];
            return d == 0;
        }

        // Plain digits inside the list
        int Number(string s)
        {
            if (s.Length == 0 || s.Length > 3 || s[0] == '0') return -1;
            int n = 0;
            foreach (char ch in s)
            {
                if (ch < '0' || ch > '9') return -1;
                n = n * 10 + ch - '0';
            }
            return n <= files.Length ? n : -1;
        }

        static readonly string[] Once = { "Host", "Content-Length", "Transfer-Encoding", "Range", "If-Range", "If-Match" };

        // Strict HTTP/1.1 head; 0 when fine
        int Read(TcpClient c, NetworkStream s, out Req r)
        {
            r = null;
            var clock = Stopwatch.StartNew();
            var buf = new byte[HeadCap];
            int have = 0, end = -1;
            while (end < 0)
            {
                int left = HeadMs - (int)clock.ElapsedMilliseconds, n;
                if (left <= 0) return have == 0 ? Silent : 408;
                if (have == buf.Length) return 431;
                c.ReceiveTimeout = left;
                try { n = s.Read(buf, have, buf.Length - have); }
                catch (IOException ex)
                {
                    var so = ex.InnerException as SocketException;
                    return have > 0 && so != null && so.SocketErrorCode == SocketError.TimedOut ? 408 : Silent;
                }
                if (n <= 0) return Silent;
                int from = Math.Max(0, have - 3);
                have += n;
                // TLS or another tongue: hang up
                if (buf[0] < 'A' || buf[0] > 'Z') return Silent;
                for (int i = from; i + 3 < have; i++)
                    if (buf[i] == 13 && buf[i + 1] == 10 && buf[i + 2] == 13 && buf[i + 3] == 10) { end = i; break; }
            }
            bool first = true;
            for (int i = 0; i < end; i++)
            {
                byte b = buf[i];
                if (b == 13 && i + 1 < end && buf[i + 1] == 10) { first = false; i++; continue; }
                if ((b < 32 && b != 9) || b == 127 || (b > 127 && first)) return 400;
            }
            var lines = Encoding.GetEncoding(28591).GetString(buf, 0, end).Split(new[] { "\r\n" }, StringSplitOptions.None);
            var parts = lines[0].Split(' ');
            if (parts.Length != 3 || !Word(parts[0])) return 400;
            if (parts[2] != "HTTP/1.1") return parts[2].StartsWith("HTTP/", StringComparison.Ordinal) ? 505 : 400;
            if (parts[1].Length > 1024) return 414;
            if (parts[1].Length == 0 || parts[1][0] != '/') return 400;
            if (lines.Length > 100) return 431;
            var q = new Req { Method = parts[0], Path = parts[1] };
            for (int i = 1; i < lines.Length; i++)
            {
                int colon = lines[i].IndexOf(':');
                if (colon <= 0) return 400;
                string name = lines[i].Substring(0, colon);
                if (!Word(name)) return 400;
                if (!q.Head.ContainsKey(name)) q.Head[name] = lines[i].Substring(colon + 1).Trim(' ', '\t');
                else if (Array.Exists(Once, x => x.Equals(name, StringComparison.OrdinalIgnoreCase))) return 400;
            }
            r = q;
            if (!string.Equals(q.Get("Host"), host, StringComparison.OrdinalIgnoreCase)) return 400;
            if (q.Method != "GET" && q.Method != "HEAD") return 405;
            if (q.Get("Transfer-Encoding") != null) return 501;
            return (q.Get("Content-Length") ?? "0") == "0" ? 0 : 400;
        }

        // RFC 9110 token characters
        static bool Word(string s)
        {
            foreach (char ch in s)
                if (!((ch >= 'a' && ch <= 'z') || (ch >= 'A' && ch <= 'Z') || (ch >= '0' && ch <= '9')) && "!#$%&'*+-.^_`|~".IndexOf(ch) < 0) return false;
            return s.Length > 0;
        }

        // Listed files only, straight from disk
        void SendFile(Link l, NetworkStream s, Req r, int n, bool en, bool body)
        {
            var f = files[n - 1];
            FileStream fs = null;
            string tag;
            long size, from, to;
            int part = 0, have = 0;
            byte[] buf = null;
            try
            {
                fs = new FileStream(f.Path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete, 1, FileOptions.SequentialScan);
                size = fs.Length;
                tag = Tag(n, size, File.GetLastWriteTimeUtc(f.Path).Ticks);
                from = 0;
                to = size - 1;
                string match = r.Get("If-Match"), range = r.Get("Range"), only = r.Get("If-Range");
                if (match != null && match != "*" && match.IndexOf(tag, StringComparison.Ordinal) < 0) part = 412;
                else if (body && range != null && (only == null || only == tag)) part = Slice(range, size, out from, out to);
                // Read before answering: errors get a page
                if (body && size > 0 && part < 400)
                {
                    fs.Position = from;
                    buf = new byte[Block];
                    have = fs.Read(buf, 0, (int)Math.Min(Block, to - from + 1));
                    if (have <= 0) throw new EndOfStreamException();
                }
            }
            catch (Exception ex)
            {
                if (fs != null) fs.Dispose();
                Log.Write("kirim read: " + ex.GetType().Name + " " + (ex.HResult & 0xFFFF));
                Note(s, 410, en, "/k/" + token, body);
                Linger(l.Client, 2000);
                return;
            }
            using (fs)
            {
                if (part >= 400)
                {
                    Reply(s, part, new byte[0], body, part == 416 ? "Content-Range: bytes */" + size + "\r\n" : null);
                    Linger(l.Client, 2000);
                    return;
                }
                string more = "Content-Disposition: " + Disposition(f.Name, n) + "\r\nAccept-Ranges: bytes\r\nETag: " + tag + "\r\n";
                if (part == 206) more += "Content-Range: bytes " + from + "-" + to + "/" + size + "\r\n";
                long left = size == 0 ? 0 : to - from + 1;
                var head = Head(part == 206 ? 206 : 200, Mime(f.Name), left, more);
                s.Write(head, 0, head.Length);
                if (!body) { Linger(l.Client, 2000); return; }
                Begin(l, n - 1, size, from);
                bool whole = false;
                try
                {
                    l.Client.SendTimeout = StallMs;
                    while (left > 0)
                    {
                        // Shrunk meanwhile: never pretend it is whole
                        if (have <= 0) return;
                        s.Write(buf, 0, have);
                        left -= have;
                        lock (sync) l.Span[1] += have;
                        if (left > 0) have = fs.Read(buf, 0, (int)Math.Min(Block, left));
                    }
                    whole = Linger(l.Client, StallMs);
                }
                finally
                {
                    if (!whole) Cut(l.Client);
                    End(l, whole);
                }
            }
        }

        void Begin(Link l, int file, long size, long from)
        {
            lock (sync)
            {
                var t = takes.Find(x => x.File == file && x.Size == size && x.Peer.Equals(l.Peer));
                if (t == null)
                {
                    if (takes.Count >= 200) takes.RemoveAll(x => x.Live == 0);
                    t = new Take { Peer = l.Peer, File = file, Size = size };
                    takes.Add(t);
                }
                if (t.Spans.Count >= 200) t.Spans.RemoveAt(0);
                l.Span = new[] { from, from, 0L };
                t.Spans.Add(l.Span);
                t.Live++;
                l.Take = t;
            }
            Tell();
        }

        // Pieces of one download count once
        void End(Link l, bool whole)
        {
            lock (sync)
            {
                var t = l.Take;
                t.Live--;
                if (whole) l.Span[2] = 1;
                if (Covered(t) < t.Size || !t.Spans.Exists(x => x[2] == 1)) return;
                times[t.File]++;
                downloads++;
                t.Spans.Clear();
            }
        }

        // Bytes covered by the pieces together
        static long Covered(Take t)
        {
            if (t.Spans.Count == 1) return t.Spans[0][1] - t.Spans[0][0];
            var list = new List<long[]>(t.Spans);
            list.Sort((a, b) => a[0].CompareTo(b[0]));
            long sum = 0, at = 0;
            foreach (var x in list)
            {
                if (x[1] <= at) continue;
                sum += x[1] - Math.Max(at, x[0]);
                at = x[1];
            }
            return sum;
        }

        // 0 whole, 206 part, 416 outside
        static int Slice(string v, long size, out long from, out long to)
        {
            from = 0;
            to = size - 1;
            if (!v.StartsWith("bytes=", StringComparison.OrdinalIgnoreCase) || v.IndexOf(',') >= 0) return 0;
            string s = v.Substring(6).Trim();
            int dash = s.IndexOf('-');
            if (dash < 0) return 0;
            long a, b;
            string left = s.Substring(0, dash), right = s.Substring(dash + 1);
            if (left.Length == 0)
            {
                if (!Digits(right, out b)) return 0;
                if (b == 0 || size == 0) return 416;
                from = Math.Max(0, size - b);
                return 206;
            }
            if (!Digits(left, out a)) return 0;
            if (right.Length > 0)
            {
                if (!Digits(right, out b) || b < a) return 0;
                to = Math.Min(b, size - 1);
            }
            if (a >= size) { to = size - 1; return 416; }
            from = a;
            return 206;
        }

        static bool Digits(string s, out long n) { return long.TryParse(s, NumberStyles.None, CultureInfo.InvariantCulture, out n); }

        // Changes when the file does
        string Tag(int n, long size, long ticks)
        {
            using (var sha = SHA256.Create())
            {
                var h = sha.ComputeHash(Encoding.ASCII.GetBytes(token + "|" + n + "|" + size + "|" + ticks));
                return "\"" + BitConverter.ToString(h, 0, 12).Replace("-", "") + "\"";
            }
        }

        // Phone hangs up; false after reset
        static bool Linger(TcpClient c, int ms)
        {
            try
            {
                c.Client.Shutdown(SocketShutdown.Send);
                var junk = new byte[4096];
                var clock = Stopwatch.StartNew();
                for (int got = 0; got < 65536; )
                {
                    int left = ms - (int)clock.ElapsedMilliseconds;
                    if (left <= 0) break;
                    c.ReceiveTimeout = left;
                    int n = c.Client.Receive(junk);
                    if (n == 0) break;
                    got += n;
                }
                return true;
            }
            catch (SocketException ex) { return ex.SocketErrorCode == SocketError.TimedOut; }
            catch (ObjectDisposedException) { return false; }
        }

        static void Note(NetworkStream s, int code, bool en, string back, bool body)
        {
            Reply(s, code, Encoding.UTF8.GetBytes(KirimPage.Note(code, back, en)), body, code == 405 ? "Allow: GET, HEAD\r\n" : null);
        }

        static void Reply(NetworkStream s, int code, byte[] page, bool body, string more)
        {
            var head = Head(code, "text/html; charset=utf-8", page.Length, more);
            if (!body) { s.Write(head, 0, head.Length); return; }
            var all = new byte[head.Length + page.Length];
            head.CopyTo(all, 0);
            page.CopyTo(all, head.Length);
            s.Write(all, 0, all.Length);
        }

        static byte[] Head(int code, string type, long length, string more)
        {
            var sb = new StringBuilder("HTTP/1.1 ");
            sb.Append(code).Append(' ').Append(Reason(code)).Append("\r\nDate: ").Append(DateTime.UtcNow.ToString("R", CultureInfo.InvariantCulture));
            sb.Append("\r\nContent-Type: ").Append(type).Append("\r\nContent-Length: ").Append(length).Append("\r\n").Append(more);
            sb.Append("Cache-Control: no-store\r\nX-Content-Type-Options: nosniff\r\nReferrer-Policy: no-referrer\r\nX-Frame-Options: DENY\r\nCross-Origin-Resource-Policy: same-origin\r\n");
            sb.Append("Content-Security-Policy: ").Append(KirimPage.Policy).Append("\r\nConnection: close\r\n\r\n");
            return Encoding.ASCII.GetBytes(sb.ToString());
        }

        static string Reason(int code)
        {
            switch (code)
            {
                case 200: return "OK";
                case 206: return "Partial Content";
                case 400: return "Bad Request";
                case 404: return "Not Found";
                case 405: return "Method Not Allowed";
                case 408: return "Request Timeout";
                case 410: return "Gone";
                case 412: return "Precondition Failed";
                case 414: return "URI Too Long";
                case 416: return "Range Not Satisfiable";
                case 431: return "Request Header Fields Too Large";
                case 501: return "Not Implemented";
                default: return "HTTP Version Not Supported";
            }
        }

        // File name for phones

        // No hidden characters, 180 bytes, extension kept
        public static string PhoneName(string raw)
        {
            string n = Fmt.StripHidden(raw);
            var sb = new StringBuilder(n.Length);
            for (int i = 0; i < n.Length; i++)
            {
                char ch = n[i];
                if (char.IsHighSurrogate(ch) && i + 1 < n.Length && char.IsLowSurrogate(n[i + 1])) { sb.Append(ch).Append(n[++i]); continue; }
                sb.Append(char.IsSurrogate(ch) || ch < 32 || ch == 0x2028 || ch == 0x2029 || "<>:\"/\\|?*".IndexOf(ch) >= 0 ? '_' : ch);
            }
            n = sb.ToString().Trim().TrimEnd('.', ' ');
            if (n.Trim('.').Length == 0) return "berkas";
            string ext = Path.GetExtension(n);
            if (ext.Length > 16) ext = "";
            string stem = n.Substring(0, n.Length - ext.Length);
            int room = 180 - Encoding.UTF8.GetByteCount(ext);
            if (Encoding.UTF8.GetByteCount(stem) <= room) return n;
            int keep = stem.Length;
            while (keep > 1 && Encoding.UTF8.GetByteCount(stem.Substring(0, keep)) > room) keep -= char.IsLowSurrogate(stem[keep - 1]) ? 2 : 1;
            return stem.Substring(0, keep).TrimEnd('.', ' ') + ext;
        }

        // RFC 6266 plain and exact name
        public static string Disposition(string name, int n)
        {
            string safe = PhoneName(name), plain = Plain(safe, n), v = "attachment; filename=\"" + plain + "\"";
            if (plain == safe) return v;
            var sb = new StringBuilder(v).Append("; filename*=UTF-8''");
            foreach (byte b in Encoding.UTF8.GetBytes(safe))
            {
                if ((b >= 'a' && b <= 'z') || (b >= 'A' && b <= 'Z') || (b >= '0' && b <= '9') || b == '-' || b == '.' || b == '_' || b == '~') sb.Append((char)b);
                else sb.Append('%').Append(b.ToString("X2"));
            }
            return sb.ToString();
        }

        // ASCII stand-in for old browsers
        static string Plain(string name, int n)
        {
            var sb = new StringBuilder(name.Length);
            bool letters = false;
            string ext = Path.GetExtension(name);
            foreach (char ch in name.Normalize(NormalizationForm.FormD))
            {
                if (CharUnicodeInfo.GetUnicodeCategory(ch) == UnicodeCategory.NonSpacingMark) continue;
                sb.Append(ch >= 32 && ch < 127 && ch != '"' && ch != '\\' && ch != '%' && ch != ';' ? ch : '_');
            }
            string s = sb.ToString();
            for (int i = 0; i < s.Length - ext.Length; i++) letters |= char.IsLetterOrDigit(s[i]);
            return letters ? s : "berkas-" + n + (Word(ext.TrimStart('.')) ? ext : "");
        }

        // Known types only, never anything active
        static string Mime(string name)
        {
            switch (Path.GetExtension(name).ToLowerInvariant())
            {
                case ".pdf": return "application/pdf";
                case ".doc": return "application/msword";
                case ".docx": return "application/vnd.openxmlformats-officedocument.wordprocessingml.document";
                case ".xls": return "application/vnd.ms-excel";
                case ".xlsx": return "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
                case ".ppt": return "application/vnd.ms-powerpoint";
                case ".pptx": return "application/vnd.openxmlformats-officedocument.presentationml.presentation";
                case ".odt": return "application/vnd.oasis.opendocument.text";
                case ".epub": return "application/epub+zip";
                case ".txt": return "text/plain";
                case ".csv": return "text/csv";
                case ".zip": return "application/zip";
                case ".rar": return "application/vnd.rar";
                case ".7z": return "application/x-7z-compressed";
                case ".apk": return "application/vnd.android.package-archive";
                case ".jpg":
                case ".jpeg": return "image/jpeg";
                case ".png": return "image/png";
                case ".gif": return "image/gif";
                case ".webp": return "image/webp";
                case ".heic": return "image/heic";
                case ".mp4": return "video/mp4";
                case ".mov": return "video/quicktime";
                case ".mkv": return "video/x-matroska";
                case ".webm": return "video/webm";
                case ".mp3": return "audio/mpeg";
                case ".m4a": return "audio/mp4";
                case ".wav": return "audio/wav";
                case ".ogg": return "audio/ogg";
                default: return "application/octet-stream";
            }
        }
    }
}
