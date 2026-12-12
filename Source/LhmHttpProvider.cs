using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net;
using System.Text;
using System.Threading;

namespace HTPCInfo
{
    /// <summary>
    /// Reads sensors from the LibreHardwareMonitor web server (data.json).
    /// This is the only remaining source for LibreHardwareMonitor 0.9.5 and later,
    /// which dropped the WMI namespace root\LibreHardwareMonitor.
    /// </summary>
    internal static class LhmHttpProvider
    {
        internal const string DefaultUrl = "http://localhost:8085/data.json";
        private const int TimeoutMs = 2500;

        /// <summary>
        /// Fetches data.json and fills the snapshot. Returns false if nothing usable was found.
        /// </summary>
        internal static bool TryRead(SystemSnapshot snapshot, string url, out string error)
        {
            error = null;
            if (string.IsNullOrEmpty(url))
            {
                url = DefaultUrl;
            }

            string json;
            try
            {
                json = Download(url);
            }
            catch (Exception ex)
            {
                error = "HTTP: " + ex.GetType().Name + ": " + ex.Message;
                return false;
            }

            return TryParse(snapshot, json, out error);
        }

        /// <summary>
        /// Parses an already fetched data.json document. Separated from TryRead so it can be
        /// tested without a running LibreHardwareMonitor instance.
        /// </summary>
        internal static bool TryParse(SystemSnapshot snapshot, string json, out string error)
        {
            error = null;
            object root;
            try
            {
                root = LhmJson.Parse(json);
            }
            catch (Exception ex)
            {
                error = "JSON: " + ex.Message;
                return false;
            }

            bool any = false;
            Dictionary<string, object> node = root as Dictionary<string, object>;
            if (node != null)
            {
                Walk(snapshot, node, string.Empty, null, ref any);
            }
            if (!any && error == null)
            {
                error = "keine auswertbaren Sensoren in data.json";
            }
            return any;
        }

        private static string Download(string url)
        {
            string result = null;
            Exception failure = null;
            Thread worker = new Thread(delegate()
            {
                try
                {
                    HttpWebRequest request = (HttpWebRequest)WebRequest.Create(url);
                    // A hanging proxy lookup (WPAD) is the usual reason for a frozen UI,
                    // so keep the request short and never use the system proxy.
                    request.Proxy = null;
                    request.KeepAlive = false;
                    request.Timeout = TimeoutMs;
                    request.ReadWriteTimeout = TimeoutMs;
                    request.UserAgent = "HTPCInfo";
                    using (WebResponse response = request.GetResponse())
                    using (System.IO.Stream stream = response.GetResponseStream())
                    using (System.IO.StreamReader reader = new System.IO.StreamReader(stream, Encoding.UTF8))
                    {
                        result = reader.ReadToEnd();
                    }
                }
                catch (Exception ex)
                {
                    failure = ex;
                }
            });
            worker.IsBackground = true;
            worker.Start();
            if (!worker.Join(TimeoutMs + 500))
            {
                try
                {
                    worker.Abort();
                }
                catch
                {
                }
                throw new TimeoutException("data.json antwortet nicht innerhalb von " + TimeoutMs + " ms");
            }
            if (failure != null)
            {
                throw failure;
            }
            return result;
        }

        private static void Walk(SystemSnapshot snapshot, Dictionary<string, object> node, string path, string group, ref bool any)
        {
            string text = GetString(node, "Text");
            string here = string.IsNullOrEmpty(text) ? path : (path.Length == 0 ? text : path + "/" + text);
            string value = GetString(node, "Value");
            bool isStorage = string.Equals(group, "storage", StringComparison.Ordinal)
                || IsStorageNode(GetString(node, "ImageURL"), text, node);

            if (!string.IsNullOrEmpty(value))
            {
                string kind = group;
                if (string.IsNullOrEmpty(kind))
                {
                    kind = GuessKind(value, here);
                }
                ApplyValue(snapshot, kind, text, here, value, ref any);
            }

            string childGroup = group;
            if (string.IsNullOrEmpty(value) && !string.IsNullOrEmpty(text))
            {
                string normalized = text.ToLowerInvariant();
                if (normalized.Contains("temperature"))
                {
                    childGroup = "temperature";
                }
                else if (normalized.Contains("fan"))
                {
                    childGroup = "fan";
                }
                else if (normalized.Contains("voltage"))
                {
                    childGroup = "voltage";
                }
            }
            if (isStorage)
            {
                childGroup = "storage";
            }

            object children;
            if (node.TryGetValue("Children", out children))
            {
                List<object> list = children as List<object>;
                if (list != null)
                {
                    foreach (object item in list)
                    {
                        Dictionary<string, object> child = item as Dictionary<string, object>;
                        if (child != null)
                        {
                            Walk(snapshot, child, here, childGroup, ref any);
                        }
                    }
                }
            }
        }

        private static void ApplyValue(SystemSnapshot snapshot, string kind, string name, string path, string raw, ref bool any)
        {
            double value;
            if (string.IsNullOrEmpty(name) || !TryParseValue(raw, out value))
            {
                return;
            }

            switch (kind)
            {
                case "temperature":
                    any |= SensorProvider.ApplyTemperature(snapshot, name, value, path);
                    break;
                case "fan":
                    any |= SensorProvider.ApplyFan(snapshot, name, value);
                    break;
                case "voltage":
                    any |= SensorProvider.ApplyVoltage(snapshot, name, value);
                    break;
                case "storage":
                    any |= SensorProvider.ApplyStorageTemperature(snapshot, name, value, path);
                    break;
            }
        }

        /// <summary>
        /// LibreHardwareMonitor lists every drive as its own node below "Storage" (or directly
        /// below the computer). Drive model names like "WDC WD40EFRX" contain none of the
        /// keywords used for the other sensors, so the node is recognised by its icon, its
        /// name or the storage specific children it carries.
        /// </summary>
        private static bool IsStorageNode(string imageUrl, string text, Dictionary<string, object> node)
        {
            string image = (imageUrl ?? string.Empty).ToLowerInvariant();
            if (image.Contains("hdd") || image.Contains("ssd") || image.Contains("nvme"))
            {
                return true;
            }

            string name = (text ?? string.Empty).ToLowerInvariant();
            if (name == "storage" || name.Contains("hard disk") || name.Contains("harddisk"))
            {
                return true;
            }

            object children;
            if (node.TryGetValue("Children", out children))
            {
                List<object> list = children as List<object>;
                if (list != null)
                {
                    bool looksLikeChip = name.Contains("cpu") || name.Contains("gpu") || name.Contains("nvidia")
                        || name.Contains("radeon") || name.Contains("geforce") || name.Contains("mainboard")
                        || name.Contains("motherboard") || name.Contains("superio") || name.Contains("nuvoton")
                        || name.Contains("battery");
                    foreach (object item in list)
                    {
                        Dictionary<string, object> child = item as Dictionary<string, object>;
                        if (child == null)
                        {
                            continue;
                        }
                        string childText = GetString(child, "Text").ToLowerInvariant();
                        if (childText == "used space" || childText == "read activity"
                            || childText == "write activity" || childText == "total activity")
                        {
                            return true;
                        }
                        // A drive carries a single "Temperature" sensor of its own; mainboards
                        // and GPUs group theirs below a "Temperatures" node instead.
                        if (childText == "temperature" && !looksLikeChip)
                        {
                            return true;
                        }
                    }
                }
            }
            return false;
        }

        private static string GuessKind(string raw, string path)
        {
            if (raw.IndexOf('\u00B0') >= 0)
            {
                return "temperature";
            }
            if (raw.IndexOf("RPM", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return "fan";
            }
            if (raw.TrimEnd().EndsWith("V", StringComparison.Ordinal) || path.ToLowerInvariant().Contains("voltage"))
            {
                return "voltage";
            }
            return string.Empty;
        }

        /// <summary>
        /// Parses values like "45,0 °C", "1234 RPM" or "3,31 V"; the decimal separator
        /// depends on the machine culture of the LHM process.
        /// </summary>
        internal static bool TryParseValue(string raw, out double value)
        {
            value = double.NaN;
            if (string.IsNullOrEmpty(raw))
            {
                return false;
            }

            StringBuilder digits = new StringBuilder();
            foreach (char c in raw)
            {
                if (char.IsDigit(c))
                {
                    digits.Append(c);
                }
                else if (c == '.' || c == ',')
                {
                    digits.Append(c);
                }
                else if (digits.Length > 0)
                {
                    break;
                }
            }

            string token = digits.ToString();
            if (token.Length == 0)
            {
                return false;
            }

            int comma = token.IndexOf(',');
            int dot = token.IndexOf('.');
            if (comma >= 0 && dot >= 0)
            {
                // 1.234,5 -> thousands separator dot, decimal comma
                token = comma > dot
                    ? token.Replace(".", string.Empty).Replace(',', '.')
                    : token.Replace(",", string.Empty);
            }
            else if (comma >= 0)
            {
                token = token.Replace(',', '.');
            }

            return double.TryParse(token, NumberStyles.Float, CultureInfo.InvariantCulture, out value);
        }

        private static string GetString(Dictionary<string, object> node, string key)
        {
            object value;
            if (node.TryGetValue(key, out value))
            {
                string text = value as string;
                if (text != null)
                {
                    return text;
                }
            }
            return string.Empty;
        }
    }
}
