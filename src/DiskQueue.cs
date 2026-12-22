using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;

namespace Tepi
{
    // Settings and log writes, off the caller
    static class DiskQueue
    {
        const int DelayMs = 250, StuckMs = 3000;
        static readonly object gate = new object(), io = new object();
        static readonly Dictionary<string, byte[]> files = new Dictionary<string, byte[]>(StringComparer.OrdinalIgnoreCase);
        static readonly StringBuilder log = new StringBuilder();
        static bool running;
        // Closing down: write on the caller
        static volatile bool direct;

        static DiskQueue() { AppDomain.CurrentDomain.ProcessExit += delegate { Close(); }; }

        // Newest content per path wins
        public static void Replace(string path, byte[] data)
        {
            lock (gate) { files[path] = data; Wake(); }
            if (direct) Flush();
        }

        public static void Append(string line)
        {
            lock (gate) { log.Append(line); Wake(); }
            if (direct) Flush();
        }

        // Writer lives only while work waits
        static void Wake()
        {
            if (running || direct) return;
            try
            {
                // Foreground: a normal exit waits
                new Thread(Run) { Name = "disk writes" }.Start();
                running = true;
            }
            catch (Exception) { direct = true; }
        }

        static void Run()
        {
            while (true)
            {
                lock (gate) if (!direct) Monitor.Wait(gate, DelayMs);
                Flush();
                lock (gate)
                    if (direct || (files.Count == 0 && log.Length == 0)) { running = false; return; }
            }
        }

        // Everything pending, before returning
        public static void Flush()
        {
            if (!Monitor.TryEnter(io, StuckMs)) return;
            try
            {
                while (true)
                {
                    KeyValuePair<string, byte[]>[] take;
                    string lines;
                    lock (gate)
                    {
                        if (files.Count == 0 && log.Length == 0) { Monitor.PulseAll(gate); return; }
                        take = new List<KeyValuePair<string, byte[]>>(files).ToArray();
                        files.Clear();
                        lines = log.ToString();
                        log.Length = 0;
                    }
                    foreach (var f in take) Put(f.Key, f.Value);
                    if (lines.Length > 0) Log.Commit(lines);
                }
            }
            finally { Monitor.Exit(io); }
        }

        // Exit, crash, session end
        public static void Close()
        {
            direct = true;
            Flush();
        }

        // Session end called off
        public static void Reopen() { direct = false; }

        static void Put(string path, byte[] data)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                AtomicFile.Write(path, data);
            }
            catch (Exception ex) { Log.Write("write " + Path.GetFileName(path) + ": " + ex.Message); }
        }
    }
}
