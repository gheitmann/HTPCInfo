using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.ServiceProcess;
using System.Text;
using System.Collections.Generic;

namespace HTPCInfo
{
    internal sealed class DriveStat
    {
        internal string Name;
        internal double TotalGB;
        internal double FreeGB;
        internal int PercentUsed;
    }

    internal sealed class SystemSnapshot
    {
        internal string Cpu;
        internal string Memory;
        internal string Uptime;
        internal string Os;
        internal string Disks;
        internal string TvService;
        internal string Processes;
        internal List<DriveStat> Drives = new List<DriveStat>();
    }

    internal static class SystemInfo
    {
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
        private class MEMORYSTATUSEX
        {
            public uint dwLength;
            public uint dwMemoryLoad;
            public ulong ullTotalPhys;
            public ulong ullAvailPhys;
            public ulong ullTotalPageFile;
            public ulong ullAvailPageFile;
            public ulong ullTotalVirtual;
            public ulong ullAvailVirtual;
            public ulong ullAvailExtendedVirtual;

            public MEMORYSTATUSEX()
            {
                dwLength = (uint)Marshal.SizeOf(typeof(MEMORYSTATUSEX));
            }
        }

        [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern bool GlobalMemoryStatusEx([In, Out] MEMORYSTATUSEX buffer);

        internal static SystemSnapshot Read(PerformanceCounter cpuCounter, bool includeTvService)
        {
            SystemSnapshot snapshot = new SystemSnapshot();

            try
            {
                float value = cpuCounter == null ? 0f : cpuCounter.NextValue();
                snapshot.Cpu = Math.Round(value, 0) + " %";
            }
            catch
            {
                snapshot.Cpu = "n/a";
            }

            try
            {
                MEMORYSTATUSEX memory = new MEMORYSTATUSEX();
                if (GlobalMemoryStatusEx(memory))
                {
                    double total = memory.ullTotalPhys / 1024.0 / 1024.0 / 1024.0;
                    double free = memory.ullAvailPhys / 1024.0 / 1024.0 / 1024.0;
                    snapshot.Memory = string.Format("{0:0.0} / {1:0.0} GB ({2} % used)",
                        total - free, total, memory.dwMemoryLoad);
                }
                else
                {
                    snapshot.Memory = "n/a";
                }
            }
            catch
            {
                snapshot.Memory = "n/a";
            }

            TimeSpan uptime = TimeSpan.FromMilliseconds(Environment.TickCount);
            snapshot.Uptime = string.Format("{0}d {1:00}:{2:00}:{3:00}",
                uptime.Days, uptime.Hours, uptime.Minutes, uptime.Seconds);
            snapshot.Os = Environment.OSVersion.VersionString + " (" + (Environment.Is64BitOperatingSystem ? "x64" : "x86") + ")";
            snapshot.Processes = Process.GetProcesses().Length + " processes";

            StringBuilder disks = new StringBuilder();
            try
            {
                foreach (DriveInfo drive in DriveInfo.GetDrives())
                {
                    if (drive.DriveType != DriveType.Fixed || !drive.IsReady)
                    {
                        continue;
                    }
                    double total = drive.TotalSize / 1024.0 / 1024.0 / 1024.0;
                    double free = drive.AvailableFreeSpace / 1024.0 / 1024.0 / 1024.0;
                    disks.AppendLine(string.Format("{0}  {1:0.0} GB free of {2:0.0} GB",
                        drive.Name, free, total));
                    snapshot.Drives.Add(new DriveStat
                    {
                        Name = drive.Name,
                        TotalGB = total,
                        FreeGB = free,
                        PercentUsed = total <= 0 ? 0 : (int)Math.Round((total - free) / total * 100)
                    });
                }
            }
            catch
            {
                disks.AppendLine("n/a");
            }
            snapshot.Disks = disks.ToString().TrimEnd();

            if (includeTvService)
            {
                try
                {
                    using (ServiceController service = new ServiceController("TVService"))
                    {
                        snapshot.TvService = service.Status.ToString();
                    }
                }
                catch
                {
                    snapshot.TvService = "not available";
                }
            }
            else
            {
                snapshot.TvService = "hidden";
            }
            return snapshot;
        }
    }
}
