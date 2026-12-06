using System;
using System.Globalization;
using System.Management;

namespace HTPCInfo
{
    internal static class SensorProvider
    {
        internal static void Read(SystemSnapshot snapshot, string provider)
        {
            bool any = false;
            string mode = (provider ?? "Auto").Trim().ToLowerInvariant();
            if (mode == "auto" || mode == "ohm" || mode == "openhardwaremonitor" || mode == "librehardwaremonitor")
            {
                any |= ReadHardwareMonitor(snapshot, @"root\OpenHardwareMonitor");
                any |= ReadHardwareMonitor(snapshot, @"root\LibreHardwareMonitor");
            }

            if (!any && (mode == "auto" || mode == "acpi" || mode == "wmi"))
            {
                any |= ReadAcpi(snapshot);
                any |= ReadWmiProbes(snapshot);
            }

            snapshot.SensorsAvailable = any;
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
                            string formatted = value.ToString("0.0", CultureInfo.InvariantCulture) + " \u00B0C";
                            string lower = name.ToLowerInvariant();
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
                                snapshot.SensorTemperatureGPU = formatted;
                            }
                            else if (lower.Contains("hdd") || lower.Contains("hard") || lower.Contains("drive"))
                            {
                                snapshot.SensorTemperatureHD0 = formatted;
                            }
                            else if (lower.Contains("system") || lower.Contains("motherboard") || lower.Contains("mainboard"))
                            {
                                snapshot.SensorTemperatureSystem = formatted;
                            }
                            else if (string.IsNullOrEmpty(snapshot.SensorTemperatureCPUPackage) && lower.Contains("cpu"))
                            {
                                snapshot.SensorTemperatureCPUPackage = formatted;
                            }
                            any = true;
                        }
                        else if (type.Equals("Fan", StringComparison.OrdinalIgnoreCase))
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
                            any = true;
                        }
                        else if (type.Equals("Voltage", StringComparison.OrdinalIgnoreCase))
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
