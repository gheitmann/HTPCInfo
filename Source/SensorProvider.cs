using System;
using System.Collections.Generic;
using System.Globalization;
using System.Management;

namespace HTPCInfo
{
    internal static class SensorProvider
    {
        internal static void Read(SystemSnapshot snapshot, string provider)
        {
            Read(snapshot, provider, null);
        }

        internal static void Read(SystemSnapshot snapshot, string provider, string httpUrl)
        {
            bool any = false;
            string mode = (provider ?? "Auto").Trim().ToLowerInvariant();
            mode = mode.Replace(" ", string.Empty).Replace("/", string.Empty);
            int parenthesis = mode.IndexOf('(');
            if (parenthesis > 0)
            {
                mode = mode.Substring(0, parenthesis);
            }

            if (mode == "auto" || mode == "ohm" || mode == "openhardwaremonitor" || mode == "librehardwaremonitor"
                || mode == "lhmhttp" || mode == "lhmdatajson")
            {
                any |= ReadHardwareMonitor(snapshot, @"root\OpenHardwareMonitor");
                any |= ReadHardwareMonitor(snapshot, @"root\LibreHardwareMonitor");
            }

            // LibreHardwareMonitor 0.9.5 and later no longer publish a WMI namespace,
            // so the HTTP server (data.json) is the only remaining source there.
            if (!any && (mode == "auto" || mode == "librehardwaremonitor" || mode == "lhmhttp" || mode == "lhmdatajson"))
            {
                string error;
                any |= LhmHttpProvider.TryRead(snapshot, httpUrl, out error);
                if (!any && !string.IsNullOrEmpty(error) && (mode == "lhmhttp" || mode == "lhmdatajson"))
                {
                    snapshot.SensorProviderError = error;
                }
            }

            if (!any && (mode == "auto" || mode == "acpi" || mode == "wmi" || mode == "acpiwmi"))
            {
                any |= ReadAcpi(snapshot);
                any |= ReadWmiProbes(snapshot);
            }

            snapshot.SensorsAvailable = any;
            FinalizeStorageTemperature(snapshot);
        }

        private static bool ReadHardwareMonitor(SystemSnapshot snapshot, string scope)
        {
            bool any = false;
            try
            {
                using (ManagementObjectSearcher searcher = new ManagementObjectSearcher(scope,
                    "SELECT Name, SensorType, Value FROM Sensor"))
                {
                    foreach (ManagementObject sensor in searcher.Get())
                    {
                        string name = SystemInfo.SafeString(sensor, "Name");
                        string type = SystemInfo.SafeString(sensor, "SensorType");
                        double value = SafeDouble(sensor, "Value");
                        if (string.IsNullOrEmpty(name) || double.IsNaN(value))
                        {
                            continue;
                        }

                        if (type.Equals("Temperature", StringComparison.OrdinalIgnoreCase))
                        {
                            any |= ApplyTemperature(snapshot, name, value, null);
                        }
                        else if (type.Equals("Fan", StringComparison.OrdinalIgnoreCase))
                        {
                            any |= ApplyFan(snapshot, name, value);
                        }
                        else if (type.Equals("Voltage", StringComparison.OrdinalIgnoreCase))
                        {
                            any |= ApplyVoltage(snapshot, name, value);
                        }
                    }
                }
            }
            catch
            {
            }
            return any;
        }

        internal static bool ApplyTemperature(SystemSnapshot snapshot, string name, double value, string context)
        {
            string formatted = value.ToString("0.0", CultureInfo.InvariantCulture) + " \u00B0C";
            string lower = name.ToLowerInvariant();
            string where = (context ?? string.Empty).ToLowerInvariant();

            if (IsThresholdTemperature(lower))
            {
                return false;
            }

            if (lower.Contains("cpu package") || lower.Contains("package"))
            {
                snapshot.SensorTemperatureCPUPackage = formatted;
            }
            else if (lower.Contains("cpu core #1") || lower.Contains("core #1"))
            {
                snapshot.SensorTemperatureCPU1 = formatted;
            }
            else if (lower.Contains("cpu core #2") || lower.Contains("core #2"))
            {
                snapshot.SensorTemperatureCPU2 = formatted;
            }
            else if (lower.Contains("cpu core #3") || lower.Contains("core #3"))
            {
                snapshot.SensorTemperatureCPU3 = formatted;
            }
            else if (lower.Contains("cpu core #4") || lower.Contains("core #4"))
            {
                snapshot.SensorTemperatureCPU4 = formatted;
            }
            else if (lower.Contains("gpu"))
            {
                // "GPU Hot Spot" or memory sensors come after "GPU Core" in data.json;
                // the core temperature is the one users expect here.
                if (!lower.Contains("hot spot") && !lower.Contains("hotspot")
                    && !lower.Contains("junction") && !lower.Contains("memory") && !lower.Contains("vram"))
                {
                    snapshot.SensorTemperatureGPU = formatted;
                }
            }
            else if (lower.Contains("hdd") || lower.Contains("hard") || lower.Contains("drive"))
            {
                snapshot.SensorTemperatureHD0 = formatted;
            }
            else if (lower.Contains("system") || lower.Contains("motherboard") || lower.Contains("mainboard"))
            {
                snapshot.SensorTemperatureSystem = formatted;
            }
            else if (lower.Contains("cpu"))
            {
                if (string.IsNullOrEmpty(snapshot.SensorTemperatureCPUPackage))
                {
                    snapshot.SensorTemperatureCPUPackage = formatted;
                }
            }
            else if (string.IsNullOrEmpty(snapshot.SensorTemperatureHD0)
                && (where.Contains("hdd") || where.Contains("hard disk") || where.Contains("drive")
                    || where.Contains("ssd") || where.Contains("nvme")))
            {
                snapshot.SensorTemperatureHD0 = formatted;
            }
            else if (string.IsNullOrEmpty(snapshot.SensorTemperatureSystem)
                && (where.Contains("mainboard") || where.Contains("motherboard") || where.Contains("superio")))
            {
                snapshot.SensorTemperatureSystem = formatted;
            }
            return true;
        }

        internal static bool ApplyFan(SystemSnapshot snapshot, string name, double value)
        {
            string formatted = value.ToString("0", CultureInfo.InvariantCulture) + " rpm";
            string lower = name.ToLowerInvariant();
            if (lower.Contains("cpu"))
            {
                snapshot.SensorFanCPU = formatted;
            }
            else if (lower.Contains("gpu"))
            {
                snapshot.SensorFanGPU = formatted;
            }
            else if (lower.Contains("case") || lower.Contains("system") || lower.Contains("chassis"))
            {
                snapshot.SensorFanCase = formatted;
            }
            return true;
        }

        internal static bool ApplyVoltage(SystemSnapshot snapshot, string name, double value)
        {
            string formatted = value.ToString("0.00", CultureInfo.InvariantCulture) + " V";
            string lower = name.ToLowerInvariant();
            if (lower.Contains("vcc3") || lower.Contains("3vcc") || lower.Contains("+3.3v") || lower.Contains("3.3v"))
            {
                snapshot.SensorVoltageVCC3V = formatted;
            }
            else if (lower.Contains("vsb3") || lower.Contains("3vsb") || lower.Contains("3.3vsb"))
            {
                snapshot.SensorVoltageVSB3V = formatted;
            }
            else if (lower.Contains("battery") || lower.Contains("vbat"))
            {
                snapshot.SensorVoltageBattery = formatted;
            }
            else if (IsStandbyRail(lower))
            {
                // SuperIO chips usually expose the 3.3 V standby rail simply as "VSB".
                snapshot.SensorVoltageVSB3V = formatted;
            }
            return true;
        }

        /// <summary>
        /// True for "VSB", "+3.3V VSB" or "3VSB", false for the 5 V standby rail ("+5V VSB"/"5VSB").
        /// </summary>
        private static bool IsStandbyRail(string lower)
        {
            string compact = lower.Replace(" ", string.Empty).Replace("+", string.Empty).Replace(".", string.Empty);
            if (!compact.Contains("vsb") && !compact.Contains("vstb"))
            {
                return false;
            }
            return !compact.Contains("5vsb") && !compact.StartsWith("5v");
        }

        /// <summary>
        /// Grenzwerte der Platte (Critical/Warning Temperature, Threshold, Limit)
        /// stehen in data.json unter denselben Knoten wie echte Messwerte und
        /// haben teils Werte weit ueber der realen Temperatur (z. B. 109 °C).
        /// </summary>
        private static bool IsThresholdTemperature(string lowerName)
        {
            if (string.IsNullOrEmpty(lowerName) || !lowerName.Contains("temperature"))
            {
                return false;
            }
            return lowerName.Contains("critical") || lowerName.Contains("warning")
                || lowerName.Contains("threshold") || lowerName.Contains("limit")
                || lowerName.Contains("alarm") || lowerName.Contains("max");
        }

        /// <summary>
        /// Collects the temperature sensors of all drives (LibreHardwareMonitor keeps them
        /// below a node per drive). The skin only has one HDD field, so the hottest drive
        /// is reported there; see FinalizeStorageTemperature.
        /// </summary>
        internal static bool ApplyStorageTemperature(SystemSnapshot snapshot, string name, double value, string context)
        {
            string lower = (name ?? string.Empty).ToLowerInvariant();
            if (!lower.Contains("temperature") || value <= 0 || value > 120)
            {
                return false;
            }
            // Schwellwerte sind keine Messwerte: LHM fuehrt bei NVMe/SSD neben
            // "Composite Temperature" auch "Critical Temperature" / "Warning
            // Temperature" (Grenzwerte der Platte, z. B. 109 °C).
            if (IsThresholdTemperature(lower))
            {
                return false;
            }
            snapshot.StorageTemperatures.Add(new KeyValuePair<string, double>(DriveNameFromContext(context), value));
            return true;
        }

        /// <summary>
        /// Picks the hottest drive once all sensors have been read. An explicit HDD match
        /// from the keyword path wins, so nothing is overwritten there.
        /// </summary>
        internal static void FinalizeStorageTemperature(SystemSnapshot snapshot)
        {
            if (snapshot == null || snapshot.StorageTemperatures.Count == 0
                || !string.IsNullOrEmpty(snapshot.SensorTemperatureHD0))
            {
                return;
            }

            double hottest = double.MinValue;
            string drive = string.Empty;
            foreach (KeyValuePair<string, double> entry in snapshot.StorageTemperatures)
            {
                if (entry.Value > hottest)
                {
                    hottest = entry.Value;
                    drive = entry.Key;
                }
            }
            if (hottest == double.MinValue)
            {
                return;
            }

            snapshot.SensorTemperatureHD0 = hottest.ToString("0.0", CultureInfo.InvariantCulture) + " \u00B0C";
            snapshot.SensorTemperatureHD0Source = drive;
        }

        private static string DriveNameFromContext(string context)
        {
            if (string.IsNullOrEmpty(context))
            {
                return string.Empty;
            }
            string[] parts = context.Split('/');
            for (int i = parts.Length - 1; i >= 0; i--)
            {
                string part = parts[i].Trim();
                if (part.Length == 0 || part.Equals("Temperature", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }
                return part;
            }
            return context;
        }

        private static bool ReadAcpi(SystemSnapshot snapshot)
        {
            bool any = false;
            try
            {
                using (ManagementObjectSearcher searcher = new ManagementObjectSearcher(
                    "SELECT CurrentTemperature FROM MSAcpi_ThermalZoneTemperature"))
                {
                    foreach (ManagementObject sensor in searcher.Get())
                    {
                        double value = SafeDouble(sensor, "CurrentTemperature");
                        if (value <= 0)
                        {
                            continue;
                        }
                        double celsius = value / 10.0 - 273.15;
                        if (celsius > -50 && celsius < 200)
                        {
                            if (string.IsNullOrEmpty(snapshot.SensorTemperatureCPUPackage))
                            {
                                snapshot.SensorTemperatureCPUPackage = celsius.ToString("0.0", CultureInfo.InvariantCulture) + " \u00B0C";
                            }
                            any = true;
                        }
                    }
                }
            }
            catch
            {
            }
            return any;
        }

        private static bool ReadWmiProbes(SystemSnapshot snapshot)
        {
            bool any = false;
            try
            {
                using (ManagementObjectSearcher searcher = new ManagementObjectSearcher(
                    "SELECT Name, CurrentReading FROM Win32_TemperatureProbe"))
                {
                    foreach (ManagementObject probe in searcher.Get())
                    {
                        double value = SafeDouble(probe, "CurrentReading");
                        if (value > 0)
                        {
                            double celsius = value / 10.0 - 273.15;
                            if (celsius > -50 && celsius < 200)
                            {
                                if (string.IsNullOrEmpty(snapshot.SensorTemperatureCPUPackage))
                                {
                                    snapshot.SensorTemperatureCPUPackage = celsius.ToString("0.0", CultureInfo.InvariantCulture) + " \u00B0C";
                                }
                                any = true;
                            }
                        }
                    }
                }
            }
            catch
            {
            }

            try
            {
                using (ManagementObjectSearcher searcher = new ManagementObjectSearcher(
                    "SELECT Name, DesiredSpeed FROM Win32_Fan"))
                {
                    foreach (ManagementObject fan in searcher.Get())
                    {
                        double value = SafeDouble(fan, "DesiredSpeed");
                        if (value > 0)
                        {
                            snapshot.SensorFanCPU = value.ToString("0", CultureInfo.InvariantCulture) + " rpm";
                            any = true;
                            break;
                        }
                    }
                }
            }
            catch
            {
            }

            try
            {
                using (ManagementObjectSearcher searcher = new ManagementObjectSearcher(
                    "SELECT Name, CurrentReading FROM Win32_VoltageProbe"))
                {
                    foreach (ManagementObject probe in searcher.Get())
                    {
                        double value = SafeDouble(probe, "CurrentReading");
                        string name = SystemInfo.SafeString(probe, "Name").ToLowerInvariant();
                        if (value <= 0)
                        {
                            continue;
                        }
                        double volts = value / 1000.0;
                        if (volts > 100)
                        {
                            volts = value / 100.0;
                        }
                        string formatted = volts.ToString("0.00", CultureInfo.InvariantCulture) + " V";
                        if (name.Contains("3.3") || name.Contains("vcc3"))
                        {
                            snapshot.SensorVoltageVCC3V = formatted;
                            any = true;
                        }
                    }
                }
            }
            catch
            {
            }
            return any;
        }

        private static double SafeDouble(ManagementBaseObject item, string property)
        {
            try
            {
                object value = item[property];
                if (value == null)
                {
                    return double.NaN;
                }
                return Convert.ToDouble(value, CultureInfo.InvariantCulture);
            }
            catch
            {
                return double.NaN;
            }
        }
    }
}
