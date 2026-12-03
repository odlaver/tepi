using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net.NetworkInformation;

namespace Tepi
{
    // Download and upload speed, shared by Dock, top bar and island
    sealed class NetMeter
    {
        public double Down = -1, Up;
        // Last minute of download speed for the sparkline
        public readonly float[] Hist = new float[30];
        public int HistAt;

        NetworkInterface[] nets;
        volatile bool netsStale = true;
        NetworkAddressChangedEventHandler netsWatch;
        long in0 = -1, out0, at0;
        long lastSample;

        // Adapters listed again only when the network changes; counters at most every 1.5 s
        public void Sample()
        {
            long now = Stopwatch.GetTimestamp();
            if (lastSample != 0 && (now - lastSample) < Stopwatch.Frequency * 3 / 2) return;
            lastSample = now;
            try
            {
                if (netsWatch == null)
                {
                    netsWatch = delegate { netsStale = true; };
                    NetworkChange.NetworkAddressChanged += netsWatch;
                }
                if (nets == null || netsStale)
                {
                    netsStale = false;
                    var up = new List<NetworkInterface>();
                    foreach (var n in NetworkInterface.GetAllNetworkInterfaces())
                    {
                        var t = n.NetworkInterfaceType;
                        if (n.OperationalStatus == OperationalStatus.Up && t != NetworkInterfaceType.Loopback && t != NetworkInterfaceType.Tunnel) up.Add(n);
                    }
                    nets = up.ToArray();
                    in0 = -1;
                }
                long rx = 0, tx = 0;
                foreach (var n in nets)
                {
                    var st = n.GetIPStatistics();
                    rx += st.BytesReceived;
                    tx += st.BytesSent;
                }
                if (in0 >= 0)
                {
                    double secs = (double)(now - at0) / Stopwatch.Frequency;
                    if (secs > 0.2)
                    {
                        Down = Math.Max(0, (rx - in0) / secs);
                        Up = Math.Max(0, (tx - out0) / secs);
                        Hist[HistAt] = (float)Down;
                        HistAt = (HistAt + 1) % Hist.Length;
                    }
                }
                else if (Down < 0) Down = Up = 0;
                in0 = rx;
                out0 = tx;
                at0 = now;
            }
            catch (Exception ex) { nets = null; Log.Write("net: " + ex.Message); }
        }

        // Nobody shows it: stop and forget
        public void Reset()
        {
            Down = -1;
            nets = null;
            in0 = -1;
            lastSample = 0;
        }

        public static string Text(double perSec)
        {
            if (perSec < 1024) return "0 KB/s";
            if (perSec < 1048576) return (int)(perSec / 1024) + " KB/s";
            double mb = perSec / 1048576;
            return mb.ToString(mb >= 10 ? "0" : "0.0", Fmt.Id) + " MB/s";
        }
    }
}
