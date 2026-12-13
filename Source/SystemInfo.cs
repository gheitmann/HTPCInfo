using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Management;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.ServiceProcess;
using System.Text;

namespace HTPCInfo
{
    internal sealed class DriveStatEx
    {
        internal string Name = string.Empty;
        internal string Model = string.Empty;
        internal string InterfaceType = string.Empty;
        internal string DriveType = string.Empty;
        internal long TotalBytes;
        internal long FreeBytes;
        internal int PercentUsed;
        internal int PartitionCount = 1;
    }

    internal sealed class TvDeviceStat
    {
        internal string Name = string.Empty;
        internal string Type = string.Empty;
        internal string Channel = string.Empty;
        internal string State = string.Empty;
        internal bool Enabled;
        internal int SignalLevel;
        internal int SignalQuality;
        internal bool Recording;
        internal bool TimeShifting;
        internal bool GrabbingEpg;
    }

    internal sealed class TvClientStat
    {
        internal string Name = string.Empty;
        internal string IpAddress = string.Empty;
        internal string State = string.Empty;
        internal bool Active;
        internal string Stream = string.Empty;
    }

    internal sealed class SystemSnapshot
    {
        internal string MachineName = string.Empty;
        internal string Manufacturer = string.Empty;
        internal string Model = string.Empty;
        internal string SystemType = string.Empty;
        internal string BiosManufacturer = string.Empty;
        internal string BiosDescription = string.Empty;
        internal string MotherboardManufacturer = string.Empty;

        internal string OsDescription = string.Empty;
        internal string OsVersionName = string.Empty;
        internal string OsVersionImage = "htpcinfo_system.png";
        internal string OsVersion = string.Empty;
        internal string OsArchitecture = string.Empty;
        internal DateTime LastBootTime = DateTime.MinValue;

        internal string ProcessorName = string.Empty;
        internal string ProcessorManufacturer = string.Empty;
        internal string ProcessorDescription = string.Empty;
        internal int ProcessorCores;
        internal int ProcessorLogical;
        internal int ProcessorCount;
        internal double ProcessorUsage;

        internal double MemoryTotalGB;
        internal double MemoryAvailableGB;
        internal int MemoryPercentUsed;
        internal int PagefilePercentUsed;

        internal string SoundDeviceName = string.Empty;
        internal string SoundDeviceManufacturer = string.Empty;
        internal string DisplayDeviceDescription = string.Empty;
        internal string DisplayDeviceDriverVersion = string.Empty;
        internal string KeyboardDeviceName = string.Empty;
        internal string PointingDeviceName = string.Empty;
        internal string OpticalDrive1Description = string.Empty;
        internal string OpticalDrive1Type = string.Empty;
        internal string OpticalDrive2Description = string.Empty;
        internal string OpticalDrive2Type = string.Empty;

        internal string NetworkIPv4Address1 = string.Empty;
        internal string NetworkExternalIPAddress = string.Empty;
        internal string NetworkWorkgroup = string.Empty;
        internal bool NetworkServerMode;
        internal bool NetworkIPv6Enabled;
        internal long NetworkTotalSent;
        internal long NetworkTotalReceived;

        internal double DiskReadBytesPerSecond;
        internal double DiskWriteBytesPerSecond;

        internal List<DriveStatEx> Drives = new List<DriveStatEx>();
        internal List<TvDeviceStat> TvDevices = new List<TvDeviceStat>();
        internal List<TvClientStat> TvClients = new List<TvClientStat>();

        internal bool TvServerConnected;
        internal string TvServerDescription = string.Empty;
        internal string TvServerIpAddress = string.Empty;
        internal int TvActiveStreams;
        internal string TvClientConnectionState = "Disconnected";

        internal string SensorTemperatureCPU1 = string.Empty;
        internal string SensorTemperatureCPU2 = string.Empty;
        internal string SensorTemperatureCPU3 = string.Empty;
        internal string SensorTemperatureCPU4 = string.Empty;
        internal string SensorTemperatureCPUPackage = string.Empty;
        internal string SensorTemperatureGPU = string.Empty;
        internal string SensorTemperatureSystem = string.Empty;
        internal string SensorTemperatureHD0 = string.Empty;
        internal string SensorFanCPU = string.Empty;
        internal string SensorFanCase = string.Empty;
        internal string SensorFanGPU = string.Empty;
        internal string SensorVoltageVCC3V = string.Empty;
        internal string SensorVoltageVSB3V = string.Empty;
        internal string SensorVoltageBattery = string.Empty;
        internal bool SensorsAvailable;
        internal string SensorProviderError = string.Empty;

        // Temperatures of every drive found in the LibreHardwareMonitor data.json.
        // The skin has a single HDD field, so the hottest drive is reported there.
        internal List<KeyValuePair<string, double>> StorageTemperatures = new List<KeyValuePair<string, double>>();
        internal string SensorTemperatureHD0Source = string.Empty;

        internal string ReportText = string.Empty;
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

        private static readonly object Sync = new object();
        private static SystemSnapshot staticSnapshot;
        private static DateTime staticSnapshotTime = DateTime.MinValue;
        private static PerformanceCounter cpuCounter;
        private static PerformanceCounter diskReadCounter;
        private static PerformanceCounter diskWriteCounter;
        private static string externalIp = string.Empty;
        private static DateTime externalIpTime = DateTime.MinValue;

        internal static SystemSnapshot Read(HTPCInfoSettings settings)
        {
            if (settings == null)
            {
                settings = new HTPCInfoSettings();
            }

            SystemSnapshot snapshot;
            lock (Sync)
            {
                if (staticSnapshot == null || (DateTime.UtcNow - staticSnapshotTime).TotalMinutes > 5)
                {
                    staticSnapshot = ReadStatic();
                    staticSnapshotTime = DateTime.UtcNow;
                }
                snapshot = staticSnapshot;
            }

            ReadDynamic(snapshot, settings);
            snapshot.ReportText = BuildReport(snapshot);
            return snapshot;
        }

        private static SystemSnapshot ReadStatic()
        {
            SystemSnapshot snapshot = new SystemSnapshot();
            snapshot.MachineName = Environment.MachineName;

            try
            {
                using (ManagementObject cs = First("SELECT * FROM Win32_ComputerSystem"))
                {
                    if (cs != null)
                    {
                        snapshot.Manufacturer = SafeString(cs, "Manufacturer");
                        snapshot.Model = SafeString(cs, "Model");
                        snapshot.SystemType = SafeString(cs, "SystemType");
                        snapshot.NetworkWorkgroup = SafeString(cs, "Domain");
                        if (string.IsNullOrEmpty(snapshot.NetworkWorkgroup))
                        {
                            snapshot.NetworkWorkgroup = SafeString(cs, "Workgroup");
                        }
                    }
                }
            }
            catch
            {
            }

            try
            {
                using (ManagementObject bios = First("SELECT * FROM Win32_BIOS"))
                {
                    if (bios != null)
                    {
                        snapshot.BiosManufacturer = SafeString(bios, "Manufacturer");
                        snapshot.BiosDescription = SafeString(bios, "SMBIOSBIOSVersion");
                        if (string.IsNullOrEmpty(snapshot.BiosDescription))
                        {
                            snapshot.BiosDescription = SafeString(bios, "Description");
                        }
                    }
                }
            }
            catch
            {
            }

            try
            {
                using (ManagementObject board = First("SELECT * FROM Win32_BaseBoard"))
                {
                    if (board != null)
                    {
                        snapshot.MotherboardManufacturer = SafeString(board, "Manufacturer");
                    }
                }
            }
            catch
            {
            }

            try
            {
                using (ManagementObject os = First("SELECT * FROM Win32_OperatingSystem"))
                {
                    if (os != null)
                    {
                        snapshot.OsDescription = SafeString(os, "Caption");
                        snapshot.OsVersion = SafeString(os, "Version");
                        snapshot.OsArchitecture = SafeString(os, "OSArchitecture");
                        string boot = SafeString(os, "LastBootUpTime");
                        if (!string.IsNullOrEmpty(boot))
                        {
                            try
                            {
                                snapshot.LastBootTime = ManagementDateTimeConverter.ToDateTime(boot);
                            }
                            catch
                            {
                            }
                        }
                        int productType = (int)SafeUInt64(os, "ProductType");
                        snapshot.NetworkServerMode = productType != 1;
                    }
                }
            }
            catch
            {
            }

            snapshot.OsVersionName = BuildOsName(snapshot.OsDescription, snapshot.OsVersion);
            snapshot.OsVersionImage = BuildOsImage(snapshot.OsDescription, snapshot.OsVersion);

            try
            {
                using (ManagementObject cpu = First("SELECT * FROM Win32_Processor"))
                {
                    if (cpu != null)
                    {
                        snapshot.ProcessorName = SafeString(cpu, "Name");
                        snapshot.ProcessorManufacturer = SafeString(cpu, "Manufacturer");
                        snapshot.ProcessorDescription = SafeString(cpu, "Description");
                        snapshot.ProcessorCores = (int)SafeUInt64(cpu, "NumberOfCores");
                        snapshot.ProcessorLogical = (int)SafeUInt64(cpu, "NumberOfLogicalProcessors");
                    }
                }
            }
            catch
            {
            }

            snapshot.ProcessorCount = Environment.ProcessorCount;
            if (snapshot.ProcessorLogical <= 0)
            {
                snapshot.ProcessorLogical = snapshot.ProcessorCount;
            }
            if (snapshot.ProcessorCores <= 0)
            {
                snapshot.ProcessorCores = snapshot.ProcessorCount;
            }

            try
            {
                using (ManagementObject sound = First("SELECT * FROM Win32_SoundDevice"))
                {
                    if (sound != null)
                    {
                        snapshot.SoundDeviceName = SafeString(sound, "Name");
                        snapshot.SoundDeviceManufacturer = SafeString(sound, "Manufacturer");
                    }
                }
            }
            catch
            {
            }

            try
            {
                using (ManagementObject video = First("SELECT * FROM Win32_VideoController"))
                {
                    if (video != null)
                    {
                        snapshot.DisplayDeviceDescription = SafeString(video, "Name");
                        snapshot.DisplayDeviceDriverVersion = SafeString(video, "DriverVersion");
                    }
                }
            }
            catch
            {
            }

            try
            {
                using (ManagementObject keyboard = First("SELECT * FROM Win32_Keyboard"))
                {
                    if (keyboard != null)
                    {
                        snapshot.KeyboardDeviceName = SafeString(keyboard, "Description");
                    }
                }
            }
            catch
            {
            }

            try
            {
                using (ManagementObject pointing = First("SELECT * FROM Win32_PointingDevice"))
                {
                    if (pointing != null)
                    {
                        snapshot.PointingDeviceName = SafeString(pointing, "Description");
                    }
                }
            }
            catch
            {
            }

            try
            {
                List<ManagementObject> optical = All("SELECT * FROM Win32_CDROMDrive");
                if (optical.Count > 0)
                {
                    snapshot.OpticalDrive1Description = SafeString(optical[0], "Caption");
                    snapshot.OpticalDrive1Type = SafeString(optical[0], "MediaType");
                }
                if (optical.Count > 1)
                {
                    snapshot.OpticalDrive2Description = SafeString(optical[1], "Caption");
                    snapshot.OpticalDrive2Type = SafeString(optical[1], "MediaType");
                }
                DisposeAll(optical);
            }
            catch
            {
            }

            try
            {
                List<ManagementObject> physical = All("SELECT * FROM Win32_DiskDrive");
                List<ManagementObject> logical = All("SELECT * FROM Win32_LogicalDisk WHERE DriveType=3");
                int index = 0;
                foreach (ManagementObject disk in logical)
                {
                    if (index >= 4)
                    {
                        break;
                    }
                    DriveStatEx drive = new DriveStatEx();
                    drive.Name = SafeString(disk, "DeviceID").TrimEnd(':');
                    drive.TotalBytes = (long)SafeUInt64(disk, "Size");
                    drive.FreeBytes = (long)SafeUInt64(disk, "FreeSpace");
                    drive.PercentUsed = drive.TotalBytes <= 0 ? 0 :
                        (int)Math.Round((drive.TotalBytes - drive.FreeBytes) * 100.0 / drive.TotalBytes);
                    drive.DriveType = "Local Disk";
                    drive.InterfaceType = "Fixed";
                    if (index < physical.Count)
                    {
                        drive.Model = SafeString(physical[index], "Model");
                        drive.InterfaceType = SafeString(physical[index], "InterfaceType");
                        drive.PartitionCount = (int)SafeUInt64(physical[index], "Partitions");
                    }
                    else
                    {
                        drive.Model = "Logical disk";
                    }
                    if (drive.PartitionCount <= 0)
                    {
                        drive.PartitionCount = 1;
                    }
                    snapshot.Drives.Add(drive);
                    index++;
                }
                DisposeAll(logical);
                DisposeAll(physical);
            }
            catch
            {
            }

            try
            {
                long sent = 0;
                long received = 0;
                foreach (NetworkInterface adapter in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (adapter.OperationalStatus != OperationalStatus.Up)
                    {
                        continue;
                    }
                    IPInterfaceProperties properties = adapter.GetIPProperties();
                    foreach (UnicastIPAddressInformation address in properties.UnicastAddresses)
                    {
                        if (address.Address.AddressFamily == AddressFamily.InterNetwork &&
                            string.IsNullOrEmpty(snapshot.NetworkIPv4Address1))
                        {
                            snapshot.NetworkIPv4Address1 = address.Address.ToString();
                        }
                        if (address.Address.AddressFamily == AddressFamily.InterNetworkV6)
                        {
                            snapshot.NetworkIPv6Enabled = true;
                        }
                    }
                    try
                    {
                        IPv4InterfaceStatistics statistics = adapter.GetIPv4Statistics();
                        sent += statistics.BytesSent;
                        received += statistics.BytesReceived;
                    }
                    catch
                    {
                    }
                }
                snapshot.NetworkTotalSent = sent;
                snapshot.NetworkTotalReceived = received;
            }
            catch
            {
            }

            return snapshot;
        }

        private static void ReadDynamic(SystemSnapshot snapshot, HTPCInfoSettings settings)
        {
            try
            {
                if (cpuCounter == null)
                {
                    cpuCounter = new PerformanceCounter("Processor", "% Processor Time", "_Total", true);
                }
                snapshot.ProcessorUsage = cpuCounter.NextValue();
            }
            catch
            {
                snapshot.ProcessorUsage = 0;
            }

            try
            {
                MEMORYSTATUSEX memory = new MEMORYSTATUSEX();
                if (GlobalMemoryStatusEx(memory))
                {
                    snapshot.MemoryTotalGB = memory.ullTotalPhys / 1024.0 / 1024.0 / 1024.0;
                    snapshot.MemoryAvailableGB = memory.ullAvailPhys / 1024.0 / 1024.0 / 1024.0;
                    snapshot.MemoryPercentUsed = (int)memory.dwMemoryLoad;
                    ulong pageTotal = memory.ullTotalPageFile;
                    ulong pageFree = memory.ullAvailPageFile;
                    snapshot.PagefilePercentUsed = pageTotal <= 0 ? 0 :
                        (int)Math.Round((pageTotal - pageFree) * 100.0 / pageTotal);
                }
            }
            catch
            {
            }

            try
            {
                if (diskReadCounter == null)
                {
                    diskReadCounter = new PerformanceCounter("PhysicalDisk", "Disk Read Bytes/sec", "_Total", true);
                }
                if (diskWriteCounter == null)
                {
                    diskWriteCounter = new PerformanceCounter("PhysicalDisk", "Disk Write Bytes/sec", "_Total", true);
                }
                snapshot.DiskReadBytesPerSecond = diskReadCounter.NextValue();
                snapshot.DiskWriteBytesPerSecond = diskWriteCounter.NextValue();
            }
            catch
            {
            }

            if (settings.ShowSensors)
            {
                SensorProvider.Read(snapshot, settings.SensorProvider, settings.LhmHttpUrl);
            }

            if (settings.ShowTvService)
            {
                TvInfoProvider.Read(snapshot);
            }

            if (settings.ShowExternalIp)
            {
                snapshot.NetworkExternalIPAddress = GetExternalIp();
            }

            try
            {
                long sent = 0;
                long received = 0;
                foreach (NetworkInterface adapter in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (adapter.OperationalStatus != OperationalStatus.Up)
                    {
                        continue;
                    }
                    try
                    {
                        IPv4InterfaceStatistics statistics = adapter.GetIPv4Statistics();
                        sent += statistics.BytesSent;
                        received += statistics.BytesReceived;
                    }
                    catch
                    {
                    }
                }
                snapshot.NetworkTotalSent = sent;
                snapshot.NetworkTotalReceived = received;
            }
            catch
            {
            }
        }

        private static string GetExternalIp()
        {
            if (!string.IsNullOrEmpty(externalIp) && (DateTime.UtcNow - externalIpTime).TotalMinutes < 60)
            {
                return externalIp;
            }
            try
            {
                HttpWebRequest request = (HttpWebRequest)WebRequest.Create("https://api.ipify.org");
                request.Timeout = 2000;
                request.ReadWriteTimeout = 2000;
                request.UserAgent = "HTPCInfo";
                using (HttpWebResponse response = (HttpWebResponse)request.GetResponse())
                using (StreamReader reader = new StreamReader(response.GetResponseStream()))
                {
                    string value = reader.ReadToEnd().Trim();
                    if (value.Length > 0 && value.Length < 64)
                    {
                        externalIp = value;
                        externalIpTime = DateTime.UtcNow;
                    }
                }
            }
            catch
            {
            }
            return externalIp;
        }

        internal static string BuildReport(SystemSnapshot snapshot)
        {
            return BuildReport(snapshot, "Details");
        }

        internal static string BuildReport(SystemSnapshot snapshot, string section)
        {
            switch ((section ?? string.Empty).ToLowerInvariant())
            {
                case "overview":
                    return BuildOverviewReport(snapshot);
                case "gauges":
                    return BuildGaugesReport(snapshot);
                case "summary":
                    return BuildSummaryReport(snapshot);
                default:
                    return BuildDetailsReport(snapshot);
            }
        }

        private static string BuildOverviewReport(SystemSnapshot snapshot)
        {
            StringBuilder text = new StringBuilder();
            text.AppendLine("Machine: " + snapshot.Manufacturer + " " + snapshot.Model);
            text.AppendLine("System type: " + snapshot.SystemType);
            text.AppendLine("OS: " + snapshot.OsDescription + " (" + snapshot.OsVersionName + ")");
            text.AppendLine("Uptime: " + FormatUptime(GetUptime(snapshot)));
            text.AppendLine();
            text.AppendLine("CPU: " + snapshot.ProcessorName);
            text.AppendLine("CPU usage: " + Math.Round(snapshot.ProcessorUsage) + " %   Cores: " +
                            snapshot.ProcessorCores + " / " + snapshot.ProcessorLogical);
            text.AppendLine("Memory: " + snapshot.MemoryTotalGB.ToString("0.0") + " GB   free: " +
                            snapshot.MemoryAvailableGB.ToString("0.0") + " GB   used: " +
                            snapshot.MemoryPercentUsed + " %");
            text.AppendLine("Pagefile used: " + snapshot.PagefilePercentUsed + " %");
            text.AppendLine();
            text.AppendLine("Network: " + snapshot.NetworkIPv4Address1 +
                            "   external: " + snapshot.NetworkExternalIPAddress);
            text.AppendLine("Traffic: sent " + FormatBytes(snapshot.NetworkTotalSent) +
                            "   received " + FormatBytes(snapshot.NetworkTotalReceived));
            text.AppendLine();
            text.AppendLine("Sensors: CPU " + snapshot.SensorTemperatureCPUPackage +
                            "   GPU " + snapshot.SensorTemperatureGPU +
                            "   System " + snapshot.SensorTemperatureSystem +
                            "   HDD " + snapshot.SensorTemperatureHD0);
            text.AppendLine("TV server: " + (snapshot.TvServerConnected ? "connected" : "disconnected") +
                            "   " + snapshot.TvServerDescription + "   " + snapshot.TvServerIpAddress);
            return text.ToString();
        }

        private static string BuildGaugesReport(SystemSnapshot snapshot)
        {
            StringBuilder text = new StringBuilder();
            text.AppendLine("CPU usage: " + Math.Round(snapshot.ProcessorUsage) + " %   " +
                            new string('|', (int)Math.Round(snapshot.ProcessorUsage / 2.0)));
            text.AppendLine("Memory used: " + snapshot.MemoryPercentUsed + " %   " +
                            new string('|', (int)Math.Round(snapshot.MemoryPercentUsed / 2.0)));
            text.AppendLine("Pagefile used: " + snapshot.PagefilePercentUsed + " %   " +
                            new string('|', (int)Math.Round(snapshot.PagefilePercentUsed / 2.0)));
            text.AppendLine();
            for (int i = 0; i < snapshot.Drives.Count; i++)
            {
                DriveStatEx drive = snapshot.Drives[i];
                text.AppendLine(drive.Name + ": " + drive.PercentUsed + " %   " +
                                new string('|', (int)Math.Round(drive.PercentUsed / 2.0)));
            }
            text.AppendLine();
            text.AppendLine("Disk read: " + FormatRate(snapshot.DiskReadBytesPerSecond));
            text.AppendLine("Disk write: " + FormatRate(snapshot.DiskWriteBytesPerSecond));
            return text.ToString();
        }

        private static string BuildSummaryReport(SystemSnapshot snapshot)
        {
            StringBuilder text = new StringBuilder();
            text.AppendLine(snapshot.MachineName + "  " + snapshot.Model);
            text.AppendLine(snapshot.OsVersionName + "  " + snapshot.OsArchitecture);
            text.AppendLine("CPU " + Math.Round(snapshot.ProcessorUsage) + " %   RAM " +
                            snapshot.MemoryPercentUsed + " %   " +
                            snapshot.MemoryAvailableGB.ToString("0.0") + " GB free");
            for (int i = 0; i < snapshot.Drives.Count; i++)
            {
                DriveStatEx drive = snapshot.Drives[i];
                text.AppendLine("Drive " + drive.Name + " " + drive.PercentUsed + " % used, " +
                                FormatBytes(drive.FreeBytes) + " free");
            }
            text.AppendLine("Network " + snapshot.NetworkIPv4Address1 +
                            "   TV " + (snapshot.TvServerConnected ? "connected" : "disconnected"));
            return text.ToString();
        }

        private static string BuildDetailsReport(SystemSnapshot snapshot)
        {
            StringBuilder text = new StringBuilder();
            text.AppendLine("Machine: " + snapshot.Manufacturer + " " + snapshot.Model);
            text.AppendLine("System type: " + snapshot.SystemType);
            text.AppendLine("BIOS: " + snapshot.BiosManufacturer + " " + snapshot.BiosDescription);
            text.AppendLine("Mainboard: " + snapshot.MotherboardManufacturer);
            text.AppendLine("OS: " + snapshot.OsDescription + " (" + snapshot.OsVersionName + ")");
            text.AppendLine("OS version: " + snapshot.OsVersion + "  " + snapshot.OsArchitecture);
            text.AppendLine("Uptime: " + FormatUptime(GetUptime(snapshot)));
            text.AppendLine();
            text.AppendLine("CPU: " + snapshot.ProcessorName);
            text.AppendLine("CPU usage: " + Math.Round(snapshot.ProcessorUsage) + " %   Cores: " +
                            snapshot.ProcessorCores + " / " + snapshot.ProcessorLogical);
            text.AppendLine("Memory: " + snapshot.MemoryTotalGB.ToString("0.0") + " GB   free: " +
                            snapshot.MemoryAvailableGB.ToString("0.0") + " GB   used: " +
                            snapshot.MemoryPercentUsed + " %");
            text.AppendLine("Pagefile used: " + snapshot.PagefilePercentUsed + " %");
            text.AppendLine();
            for (int i = 0; i < snapshot.Drives.Count; i++)
            {
                DriveStatEx drive = snapshot.Drives[i];
                text.AppendLine("Drive " + drive.Name + ": " + drive.Model + "  " +
                                FormatBytes(drive.TotalBytes) + "  free " +
                                FormatBytes(drive.FreeBytes) + "  used " + drive.PercentUsed + " %");
            }
            text.AppendLine();
            text.AppendLine("Network: " + snapshot.NetworkIPv4Address1 +
                            "   external: " + snapshot.NetworkExternalIPAddress);
            text.AppendLine("Traffic: sent " + FormatBytes(snapshot.NetworkTotalSent) +
                            "   received " + FormatBytes(snapshot.NetworkTotalReceived));
            text.AppendLine("Workgroup/domain: " + snapshot.NetworkWorkgroup +
                            "   server mode: " + (snapshot.NetworkServerMode ? "yes" : "no") +
                            "   IPv6: " + (snapshot.NetworkIPv6Enabled ? "yes" : "no"));
            text.AppendLine();
            text.AppendLine("Sensors: CPU " + snapshot.SensorTemperatureCPUPackage +
                            "   GPU " + snapshot.SensorTemperatureGPU +
                            "   System " + snapshot.SensorTemperatureSystem +
                            "   HDD " + snapshot.SensorTemperatureHD0);
            text.AppendLine("Fans: CPU " + snapshot.SensorFanCPU +
                            "   Case " + snapshot.SensorFanCase +
                            "   GPU " + snapshot.SensorFanGPU);
            text.AppendLine("Voltages: VCC3 " + snapshot.SensorVoltageVCC3V +
                            "   VSB3 " + snapshot.SensorVoltageVSB3V +
                            "   Battery " + snapshot.SensorVoltageBattery);
            text.AppendLine();
            text.AppendLine("TV server: " + (snapshot.TvServerConnected ? "connected" : "disconnected") +
                            "   " + snapshot.TvServerDescription + "   " + snapshot.TvServerIpAddress +
                            "   active streams: " + snapshot.TvActiveStreams);
            for (int i = 0; i < snapshot.TvDevices.Count && i < 4; i++)
            {
                TvDeviceStat device = snapshot.TvDevices[i];
                text.AppendLine("TV card " + (i + 1) + ": " + device.Name + "  " + device.Type +
                                "  enabled=" + device.Enabled +
                                "  signal=" + device.SignalLevel + "/" + device.SignalQuality +
                                "  recording=" + device.Recording +
                                "  timeshift=" + device.TimeShifting +
                                (string.IsNullOrEmpty(device.Channel) ? string.Empty : "  channel=" + device.State + device.Channel));
            }
            for (int i = 0; i < snapshot.TvClients.Count && i < 3; i++)
            {
                TvClientStat client = snapshot.TvClients[i];
                text.AppendLine("TV client " + (i + 1) + ": " + client.Name + "  " +
                                client.IpAddress + "  active=" + client.Active +
                                (string.IsNullOrEmpty(client.Stream) ? string.Empty : "  " + client.State + client.Stream));
            }
            text.AppendLine();
            text.AppendLine("Disk I/O: read " + FormatRate(snapshot.DiskReadBytesPerSecond) +
                            "   write " + FormatRate(snapshot.DiskWriteBytesPerSecond));
            return text.ToString();
        }

        internal static TimeSpan GetUptime(SystemSnapshot snapshot)
        {
            if (snapshot.LastBootTime == DateTime.MinValue)
            {
                try
                {
                    return TimeSpan.FromMilliseconds(Environment.TickCount);
                }
                catch
                {
                    return TimeSpan.Zero;
                }
            }
            TimeSpan uptime = DateTime.Now - snapshot.LastBootTime;
            return uptime < TimeSpan.Zero ? TimeSpan.Zero : uptime;
        }

        internal static string FormatBytes(long bytes)
        {
            if (bytes <= 0)
            {
                return "0 B";
            }
            string[] units = { "B", "KB", "MB", "GB", "TB" };
            double value = bytes;
            int unit = 0;
            while (value >= 1024 && unit < units.Length - 1)
            {
                value /= 1024;
                unit++;
            }
            return value.ToString("0.0") + " " + units[unit];
        }

        internal static string FormatRate(double bytesPerSecond)
        {
            if (bytesPerSecond < 0)
            {
                bytesPerSecond = 0;
            }
            return FormatBytes((long)bytesPerSecond) + "/s";
        }

        internal static string FormatUptime(TimeSpan uptime)
        {
            if (uptime < TimeSpan.Zero)
            {
                uptime = TimeSpan.Zero;
            }
            return string.Format("{0}d {1:00}:{2:00}:{3:00}",
                (int)uptime.TotalDays, uptime.Hours, uptime.Minutes, uptime.Seconds);
        }

        private static string BuildOsName(string caption, string version)
        {
            if (string.IsNullOrEmpty(caption))
            {
                return Environment.OSVersion.VersionString;
            }
            string name = caption.Replace("Microsoft ", string.Empty).Trim();
            name = name.Replace(" Insider Preview", string.Empty).Trim();
            if (name.StartsWith("Windows 10", StringComparison.OrdinalIgnoreCase) &&
                Environment.OSVersion.Version.Major >= 10 &&
                Environment.OSVersion.Version.Build >= 22000)
            {
                name = name.Replace("Windows 10", "Windows 11");
            }
            return name;
        }

        private static string BuildOsImage(string caption, string version)
        {
            string text = (caption + " " + version).ToLowerInvariant();
            if (text.Contains("windows 11") || text.Contains("windows 10"))
            {
                return "htpcinfo_win8.png";
            }
            if (text.Contains("windows 8"))
            {
                return "htpcinfo_win8.png";
            }
            if (text.Contains("windows 7"))
            {
                return "htpcinfo_win7.png";
            }
            if (text.Contains("vista"))
            {
                return "htpcinfo_winvista.png";
            }
            if (text.Contains("windows xp"))
            {
                return "htpcinfo_winxp.png";
            }
            return "htpcinfo_system.png";
        }

        private static ManagementObject First(string query)
        {
            using (ManagementObjectSearcher searcher = new ManagementObjectSearcher(query))
            {
                foreach (ManagementObject item in searcher.Get())
                {
                    return item;
                }
            }
            return null;
        }

        private static List<ManagementObject> All(string query)
        {
            List<ManagementObject> items = new List<ManagementObject>();
            using (ManagementObjectSearcher searcher = new ManagementObjectSearcher(query))
            {
                foreach (ManagementObject item in searcher.Get())
                {
                    items.Add(item);
                }
            }
            return items;
        }

        private static void DisposeAll(List<ManagementObject> items)
        {
            foreach (ManagementObject item in items)
            {
                try
                {
                    item.Dispose();
                }
                catch
                {
                }
            }
        }

        internal static string SafeString(ManagementBaseObject item, string property)
        {
            try
            {
                object value = item[property];
                return value == null ? string.Empty : value.ToString().Trim();
            }
            catch
            {
                return string.Empty;
            }
        }

        internal static ulong SafeUInt64(ManagementBaseObject item, string property)
        {
            try
            {
                object value = item[property];
                if (value == null)
                {
                    return 0;
                }
                return Convert.ToUInt64(value, CultureInfo.InvariantCulture);
            }
            catch
            {
                return 0;
            }
        }
    }
}
