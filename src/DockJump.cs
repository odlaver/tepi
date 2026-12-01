using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using System.Text;

namespace Tepi
{
    // Jump List of an app: recent files and its own tasks
    sealed class JumpItem
    {
        public string Title = "", Group = "", File = "";
        public object Link;
    }

    static partial class ShellApp
    {
        [ComImport, Guid("3c594f9f-9f30-47a1-979a-c9e83d3d0a06"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IAppDocLists
        {
            [PreserveSig] int SetAppID([MarshalAs(UnmanagedType.LPWStr)] string id);
            [PreserveSig] int GetList(int type, uint want, ref Guid iid, [MarshalAs(UnmanagedType.Interface)] out IObjArray list);
        }

        [ComImport, Guid("92CA9DCD-5622-4bba-A805-5E9F541BD8C9"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IObjArray
        {
            [PreserveSig] int GetCount(out uint n);
            [PreserveSig] int GetAt(uint i, ref Guid iid, [MarshalAs(UnmanagedType.Interface)] out object item);
        }

        [ComImport, Guid("00000109-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IPersistStreamW
        {
            [PreserveSig] int GetClassID(out Guid id);
            [PreserveSig] int IsDirty();
            [PreserveSig] int Load(IStream s);
            [PreserveSig] int Save(IStream s, bool clear);
            [PreserveSig] int GetSizeMax(out long size);
        }

        [DllImport("shlwapi.dll")] static extern IntPtr SHCreateMemStream(byte[] data, uint size);
        [DllImport("shlwapi.dll", CharSet = CharSet.Unicode)] static extern int SHLoadIndirectString(string src, StringBuilder buf, int cch, IntPtr reserved);

        static readonly Guid LinkClsid = new Guid("00021401-0000-0000-C000-000000000046");
        static readonly PKey TitleKey = new PKey("F29F85E0-4FF9-1068-AB91-08002B27B3D9", 2);
        static readonly PKey SeparatorKey = new PKey("9F4C2855-9F79-4B39-A8D0-E1D42DE1D5F3", 6);
        static readonly string[] KnownRoots =
        {
            "{1AC14E77-02E7-4E5D-B744-2EB1AE5198B7}", "{F38BF404-1D43-42F2-9305-67DE0B28FC23}",
            "{6D809377-6AF0-444B-8957-A3773F02200E}", "{7C5A40EF-A0FB-4BFC-874A-C0F2E0B9FA8E}",
            "{F1B32785-6FBA-4FCF-9D55-7B8E7F157091}", "{3EB685DB-65F9-4CF6-A03A-E3EF65729F3D}",
        };

        // App id the shell files jump lists under
        public static string JumpAppId(string appId, string exe)
        {
            if (appId.Length > 0) return appId;
            if (exe.Length == 0) return "";
            foreach (var root in KnownRoots)
            {
                string dir = ExpandKnown(root);
                if (dir != root && exe.StartsWith(dir + "\\", StringComparison.OrdinalIgnoreCase)) return root + exe.Substring(dir.Length);
            }
            return exe;
        }

        // Destination file name: CRC-64 of the upper-case id
        static string JumpHash(string id)
        {
            ulong crc = ulong.MaxValue;
            foreach (byte b in Encoding.Unicode.GetBytes(id.ToUpperInvariant()))
            {
                crc ^= b;
                for (int i = 0; i < 8; i++) crc = (crc & 1) != 0 ? (crc >> 1) ^ 0x92C64265D32139A4UL : crc >> 1;
            }
            return crc.ToString("x");
        }

        static string RecentDir { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), @"Microsoft\Windows\Recent"); } }

        public static List<JumpItem> JumpRecent(string id, int max)
        {
            var list = new List<JumpItem>();
            if (id.Length == 0) return list;
            object o = null;
            try
            {
                o = Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("86bec222-30f2-47e0-9f25-60d11cd75c28")));
                var adl = (IAppDocLists)o;
                adl.SetAppID(id);
                var iid = typeof(IObjArray).GUID;
                IObjArray arr;
                if (adl.GetList(0, (uint)max, ref iid, out arr) != 0 || arr == null) return list;
                uint n;
                arr.GetCount(out n);
                var si = typeof(IShellItem).GUID;
                for (uint i = 0; i < n && list.Count < max; i++)
                {
                    object item;
                    if (arr.GetAt(i, ref si, out item) != 0 || item == null) continue;
                    IntPtr p;
                    if (((IShellItem)item).GetDisplayName(unchecked((int)0x80058000), out p) != 0 || p == IntPtr.Zero) continue;
                    string path = Marshal.PtrToStringUni(p);
                    Marshal.FreeCoTaskMem(p);
                    if (!File.Exists(path) && !Directory.Exists(path)) continue;
                    string name = Path.GetFileName(path.TrimEnd('\\'));
                    list.Add(new JumpItem { Title = name.Length > 0 ? name : path, File = path });
                }
            }
            catch (Exception ex) { Log.Write("jump recent: " + ex.Message); }
            finally { if (o != null) Marshal.ReleaseComObject(o); }
            return list;
        }

        // Tasks and custom groups the app wrote for itself
        public static List<JumpItem> JumpTasks(string id)
        {
            string dir = Path.Combine(RecentDir, "CustomDestinations");
            string file = id.Length > 0 ? Path.Combine(dir, JumpHash(id) + ".customDestinations-ms") : "";
            return file.Length > 0 && File.Exists(file) ? ReadTasks(file) : new List<JumpItem>();
        }

        // Header, then categories: 0 named, 1 known, 2 tasks; links stored by IPersistStream
        static List<JumpItem> ReadTasks(string file)
        {
            var list = new List<JumpItem>();
            IStream s = null;
            try
            {
                byte[] data = File.ReadAllBytes(file);
                if (data.Length < 12) return list;
                IntPtr ps = SHCreateMemStream(data, (uint)data.Length);
                if (ps == IntPtr.Zero) return list;
                s = (IStream)Marshal.GetObjectForIUnknown(ps);
                Marshal.Release(ps);
                Int(s);
                int cats = Int(s);
                Int(s);
                for (int c = 0; c < cats && c < 32; c++)
                {
                    int type = Int(s);
                    string group = "";
                    if (type == 1) { Int(s); Int(s); continue; }
                    if (type == 0)
                    {
                        int len = Short(s);
                        if (len < 0 || len > 260) break;
                        group = Resolve(Encoding.Unicode.GetString(Bytes(s, len * 2)));
                    }
                    else if (type != 2) break;
                    int n = Int(s);
                    for (int i = 0; i < n && i < 64; i++)
                    {
                        var clsid = new Guid(Bytes(s, 16));
                        if (clsid != LinkClsid) return list;
                        var link = new ShellLinkObject();
                        if (((IPersistStreamW)link).Load(s) != 0) return list;
                        var item = FromLink(link, group);
                        if (item != null) list.Add(item);
                    }
                    Int(s);
                }
            }
            catch (Exception ex) { Log.Write("jump tasks " + Path.GetFileName(file) + ": " + ex.Message); }
            finally { if (s != null) Marshal.ReleaseComObject(s); }
            return list;
        }

        static JumpItem FromLink(object link, string group)
        {
            var store = link as IPropStore;
            if (store != null)
            {
                PVar v;
                var key = SeparatorKey;
                if (store.GetValue(ref key, out v) == 0)
                {
                    bool sep = v.Vt == 11 && v.Ptr != IntPtr.Zero;
                    PropVariantClear(ref v);
                    if (sep) return null;
                }
            }
            string title = store != null ? Resolve(Text(store, TitleKey)) : "";
            if (title.Length == 0)
            {
                var sb = new StringBuilder(260);
                if (((IShellLinkW)link).GetPath(sb, sb.Capacity, IntPtr.Zero, 0) == 0) title = Path.GetFileNameWithoutExtension(sb.ToString());
            }
            return title.Length == 0 ? null : new JumpItem { Title = title, Group = group, Link = link };
        }

        // "@dll,-id" and ms-resource titles
        static string Resolve(string s)
        {
            if (string.IsNullOrEmpty(s) || s[0] != '@') return s ?? "";
            var sb = new StringBuilder(260);
            return SHLoadIndirectString(s, sb, sb.Capacity, IntPtr.Zero) == 0 ? sb.ToString() : s;
        }

        // LPWSTR or BSTR
        static string Text(IPropStore store, PKey key)
        {
            PVar v;
            if (store.GetValue(ref key, out v) != 0) return "";
            try { return (v.Vt == 31 || v.Vt == 8) && v.Ptr != IntPtr.Zero ? Marshal.PtrToStringUni(v.Ptr) ?? "" : ""; }
            finally { PropVariantClear(ref v); }
        }

        public static void RunJump(JumpItem j)
        {
            if (j.File.Length > 0) { Launch(j.File, false); return; }
            if (j.Link == null) return;
            try
            {
                string tmp = Path.Combine(Path.GetTempPath(), "Tepi");
                Directory.CreateDirectory(tmp);
                string lnk = Path.Combine(tmp, "jump.lnk");
                ((IPersistFile)j.Link).Save(lnk, true);
                Launch(lnk, false);
            }
            catch (Exception ex) { Log.Write("jump run: " + ex.Message); }
        }

        static int Int(IStream s) { return BitConverter.ToInt32(Bytes(s, 4), 0); }
        static int Short(IStream s) { return BitConverter.ToUInt16(Bytes(s, 2), 0); }

        static byte[] Bytes(IStream s, int n)
        {
            var b = new byte[n];
            IntPtr got = Marshal.AllocCoTaskMem(4);
            try
            {
                s.Read(b, n, got);
                if (Marshal.ReadInt32(got) != n) throw new EndOfStreamException();
            }
            finally { Marshal.FreeCoTaskMem(got); }
            return b;
        }
    }
}
