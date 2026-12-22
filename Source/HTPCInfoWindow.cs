using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Xml;
using MediaPortal.Configuration;
using System.Threading;
using MediaPortal.Dialogs;
using MediaPortal.GUI.Library;

namespace HTPCInfo
{
    [PluginIcons("HTPCInfo.PluginIcon.png", "HTPCInfo.PluginIconDisabled.png")]
    public class HTPCInfoWindow : GUIWindow, ISetupForm
    {
        private const int WindowId = 7972;

        private HTPCInfoSettings settings;
        private System.Windows.Forms.Timer uiTimer;
        private System.Windows.Forms.Timer refreshTimer;
        private volatile bool refreshing;
        private volatile bool snapshotReady;
        private SystemSnapshot pendingSnapshot;
        private SystemSnapshot lastSnapshot;
        private string currentSection = "Overview";
        private string statusMessage = string.Empty;
        private Dictionary<string, string> translations = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private Dictionary<string, string> englishFallback = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private string languageCode = string.Empty;

        public HTPCInfoWindow()
        {
            GetID = WindowId;
        }

        public override int GetID
        {
            get { return WindowId; }
            set { }
        }

        public override bool Init()
        {
            return Load(GUIGraphicsContext.Skin + @"\HTPCInfo.xml");
        }

        protected override void OnPageLoad()
        {
            base.OnPageLoad();
            settings = HTPCInfoSettings.Load();
            LoadLanguage();
            currentSection = settings.SectionView;
            if (string.IsNullOrEmpty(currentSection))
            {
                currentSection = "Overview";
            }

            SetSectionProperties();
            ApplyProperties(new SystemSnapshot());
            Set("Status", T("Loading system data..."));

            uiTimer = new System.Windows.Forms.Timer();
            uiTimer.Interval = 500;
            uiTimer.Tick += delegate { ApplyPending(); };
            uiTimer.Start();

            refreshTimer = new System.Windows.Forms.Timer();
            refreshTimer.Interval = Math.Max(1000, settings.RefreshSeconds * 1000);
            refreshTimer.Tick += delegate { BeginRefresh(); };
            refreshTimer.Start();

            BeginRefresh();
        }

        protected override void OnPageDestroy(int newWindowId)
        {
            if (uiTimer != null)
            {
                uiTimer.Stop();
                uiTimer.Dispose();
                uiTimer = null;
            }
            if (refreshTimer != null)
            {
                refreshTimer.Stop();
                refreshTimer.Dispose();
                refreshTimer = null;
            }
            base.OnPageDestroy(newWindowId);
        }

        private void BeginRefresh()
        {
            if (refreshing)
            {
                return;
            }
            refreshing = true;
            HTPCInfoSettings localSettings = settings;
            ThreadPool.QueueUserWorkItem(delegate
            {
                SystemSnapshot snapshot = null;
                try
                {
                    snapshot = SystemInfo.Read(localSettings);
                }
                catch (Exception ex)
                {
                    snapshot = new SystemSnapshot();
                    snapshot.ReportText = "HTPCInfo error: " + ex.Message;
                }
                finally
                {
                    pendingSnapshot = snapshot;
                    snapshotReady = true;
                    refreshing = false;
                }
            });
        }

        private void ApplyPending()
        {
            if (!snapshotReady)
            {
                return;
            }
            snapshotReady = false;
            SystemSnapshot snapshot = pendingSnapshot;
            if (snapshot == null)
            {
                return;
            }
            ApplyProperties(snapshot);
        }

        private void ApplyProperties(SystemSnapshot snapshot)
        {
            lastSnapshot = snapshot;
            SetSectionProperties();
            Set("Status", statusMessage);

            Set("MachineName", snapshot.MachineName);
            Set("Manufacturer", snapshot.Manufacturer);
            Set("Model", snapshot.Model);
            Set("SystemType", snapshot.SystemType);
            Set("BIOSManufacturer", snapshot.BiosManufacturer);
            Set("BIOSDescription", snapshot.BiosDescription);
            Set("MotherboardManufacturer", snapshot.MotherboardManufacturer);

            Set("OSDescription", snapshot.OsDescription);
            Set("OSVersionName", snapshot.OsVersionName);
            Set("OSVersionImage", snapshot.OsVersionImage);
            Set("OSVersion", snapshot.OsVersion);
            Set("OSArchitecture", snapshot.OsArchitecture);
            Set("Uptime", SystemInfo.FormatUptime(SystemInfo.GetUptime(snapshot)));

            Set("ProcessorName", snapshot.ProcessorName);
            Set("ProcessorManufacturer", snapshot.ProcessorManufacturer);
            Set("ProcessorDescription", snapshot.ProcessorDescription);
            Set("ProcessorCount", snapshot.ProcessorCount.ToString(CultureInfo.InvariantCulture));
            Set("ProcessorCoresx", snapshot.ProcessorCores + " / " + snapshot.ProcessorLogical);
            Set("ProcessorUsage", Math.Round(snapshot.ProcessorUsage).ToString("0", CultureInfo.InvariantCulture));
            Set("ProcessorUsage%", Math.Round(snapshot.ProcessorUsage).ToString("0", CultureInfo.InvariantCulture));
            Set("ProcessorGauge", GaugePath(snapshot.ProcessorUsage));

            Set("MemoryPhysical", snapshot.MemoryTotalGB.ToString("0.0", CultureInfo.InvariantCulture) + " GB");
            Set("MemoryAvailable", snapshot.MemoryAvailableGB.ToString("0.0", CultureInfo.InvariantCulture) + " GB");
            Set("MemoryPercentUsed", snapshot.MemoryPercentUsed.ToString(CultureInfo.InvariantCulture));
            Set("MemoryPercentUsed%", snapshot.MemoryPercentUsed.ToString(CultureInfo.InvariantCulture));
            Set("PagefileUsed", snapshot.PagefilePercentUsed.ToString(CultureInfo.InvariantCulture));
            Set("PagefileUsed%", snapshot.PagefilePercentUsed.ToString(CultureInfo.InvariantCulture));
            Set("MemoryGauge", GaugePath(snapshot.MemoryPercentUsed));

            for (int i = 0; i < 4; i++)
            {
                string prefix = "Drive" + (i + 1).ToString(CultureInfo.InvariantCulture);
                if (i < snapshot.Drives.Count)
                {
                    DriveStatEx drive = snapshot.Drives[i];
                    Set(prefix + "Name", drive.Name);
                    Set(prefix + "Model", drive.Model);
                    Set(prefix + "InterfaceType", drive.InterfaceType);
                    Set(prefix + "Type", drive.DriveType);
                    Set(prefix + "Size", SystemInfo.FormatBytes(drive.TotalBytes));
                    Set(prefix + "FreeSpace", SystemInfo.FormatBytes(drive.FreeBytes));
                    Set(prefix + "PercentUsedSpace", drive.PercentUsed.ToString(CultureInfo.InvariantCulture));
                    Set(prefix + "PercentUsedSpace%", drive.PercentUsed.ToString(CultureInfo.InvariantCulture));
                    Set(prefix + "PartitionCount", drive.PartitionCount.ToString(CultureInfo.InvariantCulture));
                    Set(prefix + "Gauge", GaugePath(drive.PercentUsed));
                }
                else
                {
                    Set(prefix + "Name", string.Empty);
                    Set(prefix + "Model", string.Empty);
                    Set(prefix + "InterfaceType", string.Empty);
                    Set(prefix + "Type", string.Empty);
                    Set(prefix + "Size", string.Empty);
                    Set(prefix + "FreeSpace", string.Empty);
                    Set(prefix + "PercentUsedSpace", "0");
                    Set(prefix + "PercentUsedSpace%", "0");
                    Set(prefix + "PartitionCount", "0");
                    Set(prefix + "Gauge", GaugePath(0));
                }
            }

            Set("NetworkIPv4Address1", snapshot.NetworkIPv4Address1);
            Set("NetworkExternalIPAddress", snapshot.NetworkExternalIPAddress);
            Set("NetworkWorkgroup", snapshot.NetworkWorkgroup);
            Set("NetworkServerModeIsEnabled", snapshot.NetworkServerMode ? "true" : "false");
            Set("NetworkIPv6Enabled", snapshot.NetworkIPv6Enabled ? "true" : "false");
            Set("NetworkTotalSent", SystemInfo.FormatBytes(snapshot.NetworkTotalSent));
            Set("NetworkTotalReceived", SystemInfo.FormatBytes(snapshot.NetworkTotalReceived));
            Set("DiskRead", SystemInfo.FormatRate(snapshot.DiskReadBytesPerSecond));
            Set("DiskWrite", SystemInfo.FormatRate(snapshot.DiskWriteBytesPerSecond));

            Set("SoundDevice1Name", snapshot.SoundDeviceName);
            Set("SoundDevice1Manufacturer", snapshot.SoundDeviceManufacturer);
            Set("DisplayDevice1Description", snapshot.DisplayDeviceDescription);
            Set("DisplayDevice1DriverVersion", snapshot.DisplayDeviceDriverVersion);
            Set("KeyboardDevice1Name", snapshot.KeyboardDeviceName);
            Set("PointingDevice1Name", snapshot.PointingDeviceName);
            Set("OpticalDrive1Description", snapshot.OpticalDrive1Description);
            Set("OpticalDrive1Type", snapshot.OpticalDrive1Type);
            Set("OpticalDrive2Description", snapshot.OpticalDrive2Description);
            Set("OpticalDrive2Type", snapshot.OpticalDrive2Type);

            SetSensor("SensorTemperatureCPU1", snapshot.SensorTemperatureCPU1);
            SetSensor("SensorTemperatureCPU2", snapshot.SensorTemperatureCPU2);
            SetSensor("SensorTemperatureCPU3", snapshot.SensorTemperatureCPU3);
            SetSensor("SensorTemperatureCPU4", snapshot.SensorTemperatureCPU4);
            SetSensor("SensorTemperatureCPUPackage", snapshot.SensorTemperatureCPUPackage);
            SetSensor("SensorTemperatureGPU", snapshot.SensorTemperatureGPU);
            SetSensor("SensorTemperatureSystem", snapshot.SensorTemperatureSystem);
            SetSensor("SensorTemperatureHD0", snapshot.SensorTemperatureHD0);
            SetSensor("SensorFanCPU", snapshot.SensorFanCPU);
            SetSensor("SensorFanCase", snapshot.SensorFanCase);
            SetSensor("SensorFanGPUFan", snapshot.SensorFanGPU);
            SetSensor("SensorVoltageVCC3V", snapshot.SensorVoltageVCC3V);
            SetSensor("SensorVoltageVSB3V", snapshot.SensorVoltageVSB3V);
            SetSensor("SensorVoltageBattery", snapshot.SensorVoltageBattery);

            Set("TVServerConnectionState", snapshot.TvServerConnected ? "Connected" : "Disconnected");
            Set("TVServerDescription", snapshot.TvServerDescription);
            Set("TVServerIPAddress", snapshot.TvServerIpAddress);
            Set("TVClientConnectionState", snapshot.TvClientConnectionState);
            Set("TVActiveStreams", snapshot.TvActiveStreams.ToString(CultureInfo.InvariantCulture));
            Set("TVDeviceCount", snapshot.TvDevices.Count.ToString(CultureInfo.InvariantCulture));

            for (int i = 0; i < 4; i++)
            {
                string prefix = "TVDevice" + (i + 1).ToString(CultureInfo.InvariantCulture);
                if (i < snapshot.TvDevices.Count)
                {
                    TvDeviceStat device = snapshot.TvDevices[i];
                    // Der State-Marker ("TV: ", "Rec: ", "EPG: ") steht vor dem
                    // Kanal- bzw. Streamnamen, nicht vor dem Geraetenamen:
                    // "<Karte> (DVB-C) Signal: 95/100 TV: Das Erste HD".
                    // Name/ChannelName bleiben sauber, damit Skins selbst
                    // zusammensetzen koennen.
                    Set(prefix + "State", device.State);
                    Set(prefix + "Name", device.Name);
                    Set(prefix + "Type", device.Type);
                    Set(prefix + "Channel", WithState(device.State, device.Channel));
                    Set(prefix + "ChannelName", device.Channel);
                    Set(prefix + "Enabled", device.Enabled ? "true" : "false");
                    Set(prefix + "SignalLevel", device.SignalLevel.ToString(CultureInfo.InvariantCulture));
                    Set(prefix + "SignalQuality", device.SignalQuality.ToString(CultureInfo.InvariantCulture));
                    Set(prefix + "Recording", device.Recording ? "true" : "false");
                    Set(prefix + "TimeShifting", device.TimeShifting ? "true" : "false");
                    Set(prefix + "GrabbingEPG", device.GrabbingEpg ? "true" : "false");
                }
                else
                {
                    Set(prefix + "State", string.Empty);
                    Set(prefix + "Name", string.Empty);
                    Set(prefix + "Type", string.Empty);
                    Set(prefix + "Channel", string.Empty);
                    Set(prefix + "ChannelName", string.Empty);
                    Set(prefix + "Enabled", "false");
                    Set(prefix + "SignalLevel", "0");
                    Set(prefix + "SignalQuality", "0");
                    Set(prefix + "Recording", "false");
                    Set(prefix + "TimeShifting", "false");
                    Set(prefix + "GrabbingEPG", "false");
                }
            }

            for (int i = 0; i < 3; i++)
            {
                string prefix = "TVClient" + (i + 1).ToString(CultureInfo.InvariantCulture);
                if (i < snapshot.TvClients.Count)
                {
                    TvClientStat client = snapshot.TvClients[i];
                    Set(prefix + "State", client.State);
                    Set(prefix + "Name", client.Name);
                    Set(prefix + "IPAddress", client.IpAddress);
                    Set(prefix + "Active", client.Active ? "true" : "false");
                    // Marker vor dem Streamnamen: "<Client> (lokal) TV: Kanal".
                    Set(prefix + "Stream", WithState(client.State, client.Stream));
                    Set(prefix + "StreamName", client.Stream);
                }
                else
                {
                    Set(prefix + "State", string.Empty);
                    Set(prefix + "Name", string.Empty);
                    Set(prefix + "IPAddress", string.Empty);
                    Set(prefix + "Active", "false");
                    Set(prefix + "Stream", string.Empty);
                    Set(prefix + "StreamName", string.Empty);
                }
            }

            SetTranslations();
            Set("ReportText", SystemInfo.BuildReport(snapshot, currentSection));
        }

        private void SetTranslations()
        {
            Set("TranslationActive", T("Active"));
            Set("TranslationDevice", T("Device"));
            Set("TranslationDisplayDevice", T("Display device"));
            Set("TranslationDrive", T("Drives"));
            Set("TranslationDriveDevice", T("Drive"));
            Set("TranslationDriveInterface", T("Interface"));
            Set("TranslationDrivePartition", T("Partitions"));
            Set("TranslationDriveRead", T("Read"));
            Set("TranslationDriveType", T("Type"));
            Set("TranslationDriveUsage", T("Drive usage"));
            Set("TranslationDriveWrite", T("Write"));
            Set("TranslationFree", T("free"));
            Set("TranslationKeyboardDevice", T("Keyboard"));
            Set("TranslationMachine", T("Machine"));
            Set("TranslationMachineBIOS", T("BIOS"));
            Set("TranslationMachineModel", T("Model"));
            Set("TranslationMachineName", T("Name"));
            Set("TranslationMemory", T("Memory"));
            Set("TranslationMemoryPagefileUsage", T("Pagefile usage"));
            Set("TranslationMemorySize", T("Size"));
            Set("TranslationMemoryUsage", T("Memory usage"));
            Set("TranslationNetwork", T("Network"));
            Set("TranslationNetworkExternalIPAddress", T("External IP"));
            Set("TranslationNetworkGroup", T("Workgroup"));
            Set("TranslationNetworkIPAddress", T("IP address"));
            Set("TranslationNetworkReceived", T("Received"));
            Set("TranslationNetworkSent", T("Sent"));
            Set("TranslationNetworkTraffic", T("Traffic"));
            Set("TranslationOpticalDriveDevice", T("Optical drive"));
            Set("TranslationOS", T("Operating system"));
            Set("TranslationOSVersion", T("Version"));
            Set("TranslationPointingDevice", T("Pointing device"));
            Set("TranslationProcessor", T("Processor"));
            Set("TranslationProcessorCore", T("Cores"));
            Set("TranslationProcessorType", T("Type"));
            Set("TranslationProcessorUsage", T("Processor usage"));
            Set("TranslationSensor", T("Sensors"));
            Set("TranslationSensorFan", T("Fan"));
            Set("TranslationSensorTemperature", T("Temperature"));
            Set("TranslationSensorVoltage", T("Voltage"));
            Set("TranslationSoundDevice", T("Sound device"));
            Set("TranslationSystem", T("System"));
            Set("TranslationTVClient", T("TV client"));
            Set("TranslationTVDevice", T("TV device"));
            Set("TranslationTVDeviceSignalLevel", T("Signal level"));
            Set("TranslationTVDeviceSignalQuality", T("Signal quality"));
            Set("TranslationTVDeviceType", T("Type"));
            Set("TranslationTVServer", T("TV server"));
            Set("TranslationUpTime", T("Uptime"));
            Set("TranslationUptime", T("Uptime"));
            Set("TranslationUsed", T("used"));
            Set("FooterText", T("MENU: actions   INFO: view   BACK: exit"));

            // Jede Kennung aus den Sprachdateien zusaetzlich als
            // #HTPCInfo.Translation<id> bereitstellen (z. B. TranslationModel,
            // TranslationCores). Schluessel mit Leerzeichen werden zusaetzlich
            // ohne Leerzeichen angeboten.
            var keys = new HashSet<string>(translations.Keys, StringComparer.OrdinalIgnoreCase);
            foreach (string key in englishFallback.Keys)
            {
                keys.Add(key);
            }
            foreach (string key in keys)
            {
                string compact = key.Replace(" ", string.Empty);
                if (compact.Length == 0)
                {
                    continue;
                }
                bool usable = true;
                for (int i = 0; i < compact.Length; i++)
                {
                    char c = compact[i];
                    if (!char.IsLetterOrDigit(c) && c != '_')
                    {
                        usable = false;
                        break;
                    }
                }
                if (!usable)
                {
                    continue;
                }
                string value = T(key);
                Set("Translation" + compact, value);
                if (!string.Equals(compact, key, StringComparison.Ordinal))
                {
                    Set("Translation" + key, value);
                }
            }
        }

        private void SetSectionProperties()
        {
            string name;
            switch (currentSection)
            {
                case "Details":
                    name = T("Details");
                    break;
                case "Gauges":
                    name = T("Gauges");
                    break;
                case "Summary":
                    name = T("Summary");
                    break;
                default:
                    name = T("Overview");
                    break;
            }
            Set("SectionView", currentSection);
            Set("SectionName", name);
        }

        private void CycleSection(int delta)
        {
            string[] sections = { "Overview", "Details", "Gauges", "Summary" };
            int index = 0;
            for (int i = 0; i < sections.Length; i++)
            {
                if (sections[i] == currentSection)
                {
                    index = i;
                    break;
                }
            }
            index += delta;
            if (index < 0)
            {
                index = sections.Length - 1;
            }
            else if (index >= sections.Length)
            {
                index = 0;
            }
            currentSection = sections[index];
            settings.SectionView = currentSection;
            settings.Save();
            SetSectionProperties();
            if (lastSnapshot != null)
            {
                ApplyProperties(lastSnapshot);
            }
        }

        private void RunAction(Func<string> action)
        {
            try
            {
                statusMessage = action();
            }
            catch (Exception ex)
            {
                statusMessage = ex.Message;
            }
            statusMessage = NormalizeStatus(statusMessage);
            Set("Status", statusMessage);
            BeginRefresh();
        }

        private static string NormalizeStatus(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return string.Empty;
            }
            string value = text.Replace("\r", " ").Replace("\n", " ").Trim();
            while (value.Contains("  "))
            {
                value = value.Replace("  ", " ");
            }
            if (value.Length > 110)
            {
                value = value.Substring(0, 107) + "...";
            }
            return value;
        }

        private void ShowActionsMenu()
        {
            GUIDialogMenu menu = (GUIDialogMenu)GUIWindowManager.GetWindow((int)GUIWindow.Window.WINDOW_DIALOG_MENU);
            if (menu == null)
            {
                return;
            }
            menu.Reset();
            menu.SetHeading("HTPC Info");
            menu.Add(T("Flush memory"));
            menu.Add(T("Flush caches"));
            menu.Add(T("Empty recycle bin"));
            menu.Add(T("Kill not responding processes"));
            menu.Add(T("Synchronize time"));
            menu.Add(T("Wake computer (WOL)"));
            menu.Add(T("Safely remove USB devices"));
            menu.Add(T("Create restore point"));
            menu.Add(T("Refresh"));
            menu.DoModal(GetID);

            switch (menu.SelectedLabel)
            {
                case 0:
                    RunAction(HTPCInfoActions.FlushMemory);
                    break;
                case 1:
                    RunAction(HTPCInfoActions.FlushCaches);
                    break;
                case 2:
                    RunAction(HTPCInfoActions.EmptyRecycleBin);
                    break;
                case 3:
                    RunAction(HTPCInfoActions.KillNotResponding);
                    break;
                case 4:
                    RunAction(delegate { return HTPCInfoActions.SyncTime(settings.TimeServer); });
                    break;
                case 5:
                    RunAction(delegate { return HTPCInfoActions.WakeOnLan(settings.WolMac, settings.WolBroadcast); });
                    break;
                case 6:
                    RunAction(HTPCInfoActions.SafelyRemoveUsb);
                    break;
                case 7:
                    RunAction(HTPCInfoActions.CreateRestorePoint);
                    break;
                case 8:
                    statusMessage = T("Refreshed");
                    Set("Status", statusMessage);
                    BeginRefresh();
                    break;
            }
        }

        public override void OnAction(MediaPortal.GUI.Library.Action action)
        {
            if (action.wID == MediaPortal.GUI.Library.Action.ActionType.ACTION_PREVIOUS_MENU)
            {
                GUIWindowManager.ShowPreviousWindow();
                return;
            }

            if (action.wID == MediaPortal.GUI.Library.Action.ActionType.ACTION_SHOW_INFO)
            {
                CycleSection(1);
                return;
            }

            if (action.wID == MediaPortal.GUI.Library.Action.ActionType.ACTION_CONTEXT_MENU ||
                action.wID == MediaPortal.GUI.Library.Action.ActionType.ACTION_SHOW_ACTIONMENU)
            {
                ShowActionsMenu();
                return;
            }

            if (action.wID == MediaPortal.GUI.Library.Action.ActionType.ACTION_MOVE_LEFT)
            {
                CycleSection(-1);
                return;
            }

            if (action.wID == MediaPortal.GUI.Library.Action.ActionType.ACTION_MOVE_RIGHT)
            {
                CycleSection(1);
                return;
            }

            base.OnAction(action);
        }

        protected override void OnClicked(int controlId, GUIControl control,
            MediaPortal.GUI.Library.Action.ActionType actionType)
        {
            switch (controlId)
            {
                case 2:
                    RunAction(HTPCInfoActions.FlushMemory);
                    return;
                case 8:
                    RunAction(HTPCInfoActions.FlushCaches);
                    return;
                case 3:
                    RunAction(HTPCInfoActions.EmptyRecycleBin);
                    return;
                case 4:
                    RunAction(HTPCInfoActions.KillNotResponding);
                    return;
                case 5:
                    RunAction(delegate { return HTPCInfoActions.SyncTime(settings.TimeServer); });
                    return;
                case 7:
                    RunAction(delegate { return HTPCInfoActions.WakeOnLan(settings.WolMac, settings.WolBroadcast); });
                    return;
                case 9:
                    RunAction(HTPCInfoActions.SafelyRemoveUsb);
                    return;
                case 10:
                    RunAction(HTPCInfoActions.CreateRestorePoint);
                    return;
                case 6:
                case 99:
                case 9999:
                    CycleSection(1);
                    return;
            }
            base.OnClicked(controlId, control, actionType);
        }

        private void Set(string name, string value)
        {
            GUIPropertyManager.SetProperty("#HTPCInfo." + name, value ?? string.Empty);
        }

        private void SetSensor(string name, string value)
        {
            Set(name, string.IsNullOrEmpty(value) ? "n/a" : value);
        }

        // Setzt den State-Marker vor den Kanal-/Streamnamen. Fehlt der Name,
        // bleibt das Feld leer - ein einzelnes "TV: " am Zeilenende waere nur
        // Rauschen.
        private static string WithState(string state, string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return string.Empty;
            }
            return string.IsNullOrEmpty(state) ? value : state + value;
        }

        private string T(string en)
        {
            string value;
            if (translations.TryGetValue(en, out value) && !string.IsNullOrEmpty(value))
            {
                return value;
            }
            if (englishFallback.TryGetValue(en, out value) && !string.IsNullOrEmpty(value))
            {
                return value;
            }
            return en;
        }

        private void LoadLanguage()
        {
            translations = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            englishFallback = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            languageCode = string.Empty;
            string configured = string.Empty;
            try
            {
                string langDir = Config.GetFolder(Config.Dir.Language);
                string pluginDir = Path.Combine(langDir, "HTPCInfo");
                configured = ReadConfiguredLanguage();
                string code = ResolveLanguageCode(langDir, pluginDir, configured);
                string[] candidates = new string[] { code, TwoLetter(code), "en" };
                var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (string candRaw in candidates)
                {
                    string cand = candRaw == null ? string.Empty : candRaw.Trim();
                    if (cand.Length == 0 || !seen.Add(cand))
                    {
                        continue;
                    }
                    string file = Path.Combine(pluginDir, "strings_" + cand + ".xml");
                    if (!File.Exists(file))
                    {
                        continue;
                    }
                    LoadStrings(file, translations);
                    if (translations.Count > 0)
                    {
                        languageCode = cand;
                        break;
                    }
                }
                string englishFile = Path.Combine(pluginDir, "strings_en.xml");
                if (File.Exists(englishFile))
                {
                    LoadStrings(englishFile, englishFallback);
                }
            }
            catch (Exception ex)
            {
                Log.Warn("HTPCInfo: language files not loaded: {0}", ex.Message);
            }
            Log.Info("HTPCInfo: language {0} ({1} strings{2}); samples: {3} / {4}",
                languageCode.Length == 0 ? "built-in keys" : languageCode,
                translations.Count,
                string.IsNullOrEmpty(configured) ? string.Empty : ", MediaPortal setting '" + configured + "'",
                T("Network"), T("Operating system"));
        }

        private static void LoadStrings(string file, Dictionary<string, string> target)
        {
            var doc = new XmlDocument();
            doc.Load(file);
            XmlNodeList nodes = doc.SelectNodes("/Language/Strings/String");
            if (nodes == null)
            {
                return;
            }
            foreach (XmlNode node in nodes)
            {
                XmlAttribute id = node.Attributes != null ? node.Attributes["id"] : null;
                if (id == null)
                {
                    continue;
                }
                string val = (node.InnerText ?? string.Empty).Trim();
                if (val.Length > 0)
                {
                    target[id.Value] = val;
                }
            }
        }

        private static string TwoLetter(string code)
        {
            if (string.IsNullOrEmpty(code))
            {
                return string.Empty;
            }
            int i = code.IndexOf('-');
            return i > 0 ? code.Substring(0, i) : code;
        }

        private static string ReadConfiguredLanguage()
        {
            try
            {
                string mp = Config.GetFile(Config.Dir.Config, "MediaPortal.xml");
                if (!File.Exists(mp))
                {
                    return string.Empty;
                }
                var doc = new XmlDocument();
                doc.Load(mp);
                XmlNode n = doc.SelectSingleNode("/profile/section[@name='gui']/entry[@name='language']");
                return n != null ? (n.InnerText ?? string.Empty).Trim() : string.Empty;
            }
            catch (Exception)
            {
                return string.Empty;
            }
        }

        // MediaPortal.xml speichert den Anzeigenamen der Sprache ("German",
        // "English (United Kingdom)", "French"), die Dateien heissen nach Code
        // (strings_de.xml, strings_en-GB.xml, strings_fr.xml). Aufloesung:
        // 1. MP-Sprachdatei im language-Ordner mit demselben Namen -> ihr Code,
        // 2. Plugin-Sprachdatei mit passendem name/code-Attribut,
        // 3. bekannte Anzeigenamen, falls der MP-Ordner fehlt,
        // 4. UI-Kultur, sonst "en".
        private static string ResolveLanguageCode(string langDir, string pluginDir, string configured)
        {
            if (!string.IsNullOrEmpty(configured))
            {
                string code = CodeFromLanguageFiles(langDir, configured);
                if (code.Length > 0)
                {
                    return code;
                }
                code = CodeFromLanguageFiles(pluginDir, configured);
                if (code.Length > 0)
                {
                    return code;
                }
                code = KnownLanguageName(configured);
                if (code.Length > 0)
                {
                    return code;
                }
                // Code-Form wie "fr-FR" oder "pt" uebernehmen; unbekannte Namen
                // laufen in der Kandidatenliste auf "en" aus, nie auf die OS-Kultur.
                return TwoLetter(configured.Trim());
            }
            CultureInfo ui = CultureInfo.CurrentUICulture;
            if (ui != null)
            {
                if (!string.IsNullOrEmpty(ui.Name))
                {
                    return ui.Name;
                }
                return ui.TwoLetterISOLanguageName;
            }
            return "en";
        }

        private static string CodeFromLanguageFiles(string dir, string configured)
        {
            if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir))
            {
                return string.Empty;
            }
            try
            {
                foreach (string f in Directory.GetFiles(dir, "strings_*.xml"))
                {
                    try
                    {
                        string code = Path.GetFileNameWithoutExtension(f).Substring("strings_".Length);
                        var doc = new XmlDocument();
                        doc.Load(f);
                        XmlElement root = doc.DocumentElement;
                        if (root == null)
                        {
                            continue;
                        }
                        string name = root.GetAttribute("name");
                        string langCode = root.GetAttribute("code");
                        if ((!string.IsNullOrEmpty(name) && name.Equals(configured, StringComparison.OrdinalIgnoreCase)) ||
                            (!string.IsNullOrEmpty(langCode) && langCode.Equals(configured, StringComparison.OrdinalIgnoreCase)) ||
                            code.Equals(configured, StringComparison.OrdinalIgnoreCase))
                        {
                            return code;
                        }
                    }
                    catch (Exception)
                    {
                    }
                }
            }
            catch (Exception)
            {
            }
            return string.Empty;
        }

        private static string KnownLanguageName(string configured)
        {
            switch (configured.Trim().ToLowerInvariant())
            {
                case "english": return "en";
                case "english (united kingdom)": return "en-GB";
                case "english (us)": return "en-US";
                case "german": return "de";
                case "spanish": return "es";
                case "french": return "fr";
                case "italian": return "it";
                case "dutch": return "nl";
                case "danish": return "da";
                case "greek": return "el";
                case "hungarian": return "hu";
                case "swedish": return "sv";
            }
            return string.Empty;
        }

        private static string GaugePath(double percent)
        {
            int bucket = (int)(Math.Round(percent / 5.0) * 5);
            if (bucket < 0)
            {
                bucket = 0;
            }
            else if (bucket > 100)
            {
                bucket = 100;
            }
            return "HTPCInfo/Bar/" + bucket.ToString("000", CultureInfo.InvariantCulture) + ".png";
        }

        #region ISetupForm

        public string PluginName()
        {
            return "HTPC Info";
        }

        public string Description()
        {
            return "System, sensor, drive, network and TV Server information with actions.";
        }

        public string Author()
        {
            return "Backdrop project";
        }

        public void ShowPlugin()
        {
            HTPCInfoSettings current = HTPCInfoSettings.Load();
            using (HTPCInfoSetupForm form = new HTPCInfoSetupForm(current))
            {
                form.ShowDialog();
            }
        }

        public bool CanEnable()
        {
            return true;
        }

        public int GetWindowId()
        {
            return WindowId;
        }

        public bool DefaultEnabled()
        {
            return true;
        }

        public bool HasSetup()
        {
            return true;
        }

        public bool GetHome(out string strButtonText, out string strButtonImage,
            out string strButtonImageFocus, out string strPictureImage)
        {
            strButtonText = PluginName();
            strButtonImage = string.Empty;
            strButtonImageFocus = string.Empty;
            strPictureImage = string.Empty;
            return true;
        }

        #endregion
    }
}
