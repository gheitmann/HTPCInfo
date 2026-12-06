using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Reflection;
using System.Runtime.InteropServices;
using System.ServiceProcess;

namespace HTPCInfo
{
    internal static class HTPCInfoActions
    {
        [DllImport("psapi.dll")]
        private static extern bool EmptyWorkingSet(IntPtr process);

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        private static extern int SHEmptyRecycleBin(IntPtr hwnd, string rootPath, uint flags);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool SetSystemFileCacheSize(IntPtr minimumFileCacheSize, IntPtr maximumFileCacheSize, uint flags);

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct RESTOREPOINTINFO
        {
            public int dwEventType;
            public int dwRestorePtType;
            public long llSequenceNumber;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)]
            public string szDescription;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct STATEMGRSTATUS
        {
            public int nStatus;
            public long llSequenceNumber;
        }

        [DllImport("srclient.dll", CharSet = CharSet.Unicode)]
        private static extern bool SRSetRestorePoint(ref RESTOREPOINTINFO restorePointInfo, out STATEMGRSTATUS status);

        internal static string FlushMemory()
        {
            int count = 0;
            foreach (Process process in Process.GetProcesses())
            {
                try
                {
                    if (process.Id == Process.GetCurrentProcess().Id)
                    {
                        continue;
                    }
                    if (EmptyWorkingSet(process.Handle))
                    {
                        count++;
                    }
                }
                catch
                {
                }
                finally
                {
                    process.Dispose();
                }
            }
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
            return "Working sets trimmed: " + count;
        }

        internal static string FlushCaches()
        {
            try
            {
                SetSystemFileCacheSize(new IntPtr(-1), new IntPtr(-1), 0);
            }
            catch
            {
            }
            return FlushMemory();
        }

        internal static string EmptyRecycleBin()
        {
            try
            {
                int result = SHEmptyRecycleBin(IntPtr.Zero, null, 0x1 | 0x2 | 0x4);
                return result == 0 ? "Recycle bin emptied." : "Recycle bin could not be emptied (0x" + result.ToString("X") + ").";
            }
            catch (Exception ex)
            {
                return "Recycle bin: " + ex.Message;
            }
        }

        internal static string KillNotResponding()
        {
            int killed = 0;
            int current = Process.GetCurrentProcess().Id;
            foreach (Process process in Process.GetProcesses())
            {
                try
                {
                    if (process.Id == current || process.Id <= 4)
                    {
                        continue;
                    }
                    if (!process.Responding)
                    {
                        process.Kill();
                        killed++;
                    }
                }
                catch
                {
                }
                finally
                {
                    process.Dispose();
                }
            }
            return "Not responding processes terminated: " + killed;
        }

        internal static string SyncTime(string timeServer)
        {
            try
            {
                ProcessStartInfo info = new ProcessStartInfo("w32tm", "/resync /force");
                info.UseShellExecute = false;
                info.CreateNoWindow = true;
                info.RedirectStandardOutput = true;
                info.RedirectStandardError = true;
                using (Process process = Process.Start(info))
                {
                    if (process == null)
                    {
                        return "Time synchronization could not be started.";
                    }
                    process.WaitForExit(15000);
                    string output = process.StandardOutput.ReadToEnd();
                    if (process.ExitCode == 0)
                    {
                        return "Time synchronized.";
                    }
                    return "Time synchronization failed: " + output.Trim();
                }
            }
            catch (Exception ex)
            {
                return "Time synchronization: " + ex.Message;
            }
        }

        internal static string WakeOnLan(string macAddress, string broadcast)
        {
            byte[] mac = ParseMac(macAddress);
            if (mac == null)
            {
                return "Wake On LAN: invalid MAC address.";
            }
            try
            {
                byte[] packet = new byte[6 + 16 * mac.Length];
                for (int i = 0; i < 6; i++)
                {
                    packet[i] = 0xFF;
                }
                for (int i = 0; i < 16; i++)
                {
                    Buffer.BlockCopy(mac, 0, packet, 6 + i * mac.Length, mac.Length);
                }

                string target = string.IsNullOrEmpty(broadcast) ? "255.255.255.255" : broadcast;
                using (UdpClient client = new UdpClient())
                {
                    client.EnableBroadcast = true;
                    client.Send(packet, packet.Length, new IPEndPoint(IPAddress.Parse(target), 9));
                }
                return "Wake On LAN packet sent to " + target + ".";
            }
            catch (Exception ex)
            {
                return "Wake On LAN: " + ex.Message;
            }
        }

        private static byte[] ParseMac(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return null;
            }
            string cleaned = text.Replace(":", string.Empty).Replace("-", string.Empty).Replace(" ", string.Empty);
            if (cleaned.Length != 12)
            {
                return null;
            }
            byte[] mac = new byte[6];
            for (int i = 0; i < 6; i++)
            {
                byte value;
                if (!byte.TryParse(cleaned.Substring(i * 2, 2), System.Globalization.NumberStyles.HexNumber,
                    System.Globalization.CultureInfo.InvariantCulture, out value))
                {
                    return null;
                }
                mac[i] = value;
            }
            return mac;
        }

        internal static string SafelyRemoveUsb()
        {
            int removed = 0;
            try
            {
                Type shellType = Type.GetTypeFromProgID("Shell.Application");
                if (shellType == null)
                {
                    return "Shell not available.";
                }
                object shell = Activator.CreateInstance(shellType);
                object drives = shellType.InvokeMember("NameSpace", BindingFlags.InvokeMethod, null, shell,
                    new object[] { 17 });
                if (drives == null)
                {
                    return "No removable drives found.";
                }
                foreach (DriveInfo drive in DriveInfo.GetDrives())
                {
                    if (drive.DriveType != DriveType.Removable)
                    {
                        continue;
                    }
                    try
                    {
                        string root = drive.Name.TrimEnd('\\');
                        object folder = drives.GetType().InvokeMember("ParseName", BindingFlags.InvokeMethod, null,
                            drives, new object[] { root });
                        if (folder != null)
                        {
                            folder.GetType().InvokeMember("InvokeVerb", BindingFlags.InvokeMethod, null,
                                folder, new object[] { "Eject" });
                            removed++;
                        }
                    }
                    catch
                    {
                    }
                }
            }
            catch (Exception ex)
            {
                return "Safely remove: " + ex.Message;
            }
            return "Removable drives ejected: " + removed;
        }

        internal static string CreateRestorePoint()
        {
            try
            {
                RESTOREPOINTINFO info = new RESTOREPOINTINFO();
                info.dwEventType = 100;
                info.dwRestorePtType = 12;
                info.llSequenceNumber = 0;
                info.szDescription = "HTPCInfo restore point";
                STATEMGRSTATUS status;
                bool ok = SRSetRestorePoint(ref info, out status);
                return ok ? "Restore point created." : "Restore point failed (status " + status.nStatus + ").";
            }
            catch (Exception ex)
            {
                return "Restore point: " + ex.Message;
            }
        }
    }
}
