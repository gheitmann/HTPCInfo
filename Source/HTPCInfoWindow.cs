using System;
using System.Globalization;
using System.Threading;
using MediaPortal.Dialogs;
using MediaPortal.GUI.Library;

namespace HTPCInfo
{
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
        private bool german;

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
            german = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName.Equals("de", StringComparison.OrdinalIgnoreCase);
            currentSection = settings.SectionView;
            if (string.IsNullOrEmpty(currentSection))
            {
                currentSection = "Overview";
            }

            SetSectionProperties();
            ApplyProperties(new SystemSnapshot());
            Set("Status", T("Lade Systemdaten...", "Loading system data..."));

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
            Set("TranslationActive", T("Aktiv", "Active"));
            Set("TranslationDevice", T("Ger\u00E4t", "Device"));
            Set("TranslationDisplayDevice", T("Grafikkarte", "Display device"));
            Set("TranslationDrive", T("Laufwerke", "Drives"));
            Set("TranslationDriveDevice", T("Laufwerk", "Drive"));
            Set("TranslationDriveInterface", T("Schnittstelle", "Interface"));
            Set("TranslationDrivePartition", T("Partitionen", "Partitions"));
            Set("TranslationDriveRead", T("Lesen", "Read"));
            Set("TranslationDriveType", T("Typ", "Type"));
            Set("TranslationDriveUsage", T("Belegung", "Usage"));
            Set("TranslationDriveWrite", T("Schreiben", "Write"));
            Set("TranslationFree", T("frei", "free"));
            Set("TranslationKeyboardDevice", T("Tastatur", "Keyboard"));
            Set("TranslationMachine", T("Rechner", "Machine"));
            Set("TranslationMachineBIOS", T("BIOS", "BIOS"));
            Set("TranslationMachineModel", T("Modell", "Model"));
            Set("TranslationMachineName", T("Name", "Name"));
            Set("TranslationMemory", T("Arbeitsspeicher", "Memory"));
            Set("TranslationMemoryPagefileUsage", T("Auslagerungsdatei", "Pagefile usage"));
            Set("TranslationMemorySize", T("Gr\u00F6\u00DFe", "Size"));
            Set("TranslationMemoryUsage", T("Auslastung", "Usage"));
            Set("TranslationNetwork", T("Netzwerk", "Network"));
            Set("TranslationNetworkExternalIPAddress", T("Externe IP", "External IP"));
            Set("TranslationNetworkGroup", T("Arbeitsgruppe", "Workgroup"));
            Set("TranslationNetworkIPAddress", T("IP-Adresse", "IP address"));
            Set("TranslationNetworkReceived", T("Empfangen", "Received"));
            Set("TranslationNetworkSent", T("Gesendet", "Sent"));
            Set("TranslationNetworkTraffic", T("Datenverkehr", "Traffic"));
            Set("TranslationOpticalDriveDevice", T("Optisches Laufwerk", "Optical drive"));
            Set("TranslationOS", T("Betriebssystem", "Operating system"));
            Set("TranslationOSVersion", T("Version", "Version"));
            Set("TranslationPointingDevice", T("Zeigeger\u00E4t", "Pointing device"));
            Set("TranslationProcessor", T("Prozessor", "Processor"));
            Set("TranslationProcessorCore", T("Kerne", "Cores"));
            Set("TranslationProcessorType", T("Typ", "Type"));
            Set("TranslationProcessorUsage", T("Auslastung", "Usage"));
            Set("TranslationSensor", T("Sensoren", "Sensors"));
            Set("TranslationSensorFan", T("L\u00FCfter", "Fan"));
            Set("TranslationSensorTemperature", T("Temperatur", "Temperature"));
            Set("TranslationSensorVoltage", T("Spannung", "Voltage"));
            Set("TranslationSoundDevice", T("Soundkarte", "Sound device"));
            Set("TranslationSystem", T("System", "System"));
            Set("TranslationTVClient", T("TV-Client", "TV client"));
            Set("TranslationTVDevice", T("TV-Karte", "TV device"));
            Set("TranslationTVDeviceSignalLevel", T("Signalpegel", "Signal level"));
            Set("TranslationTVDeviceSignalQuality", T("Signalqualit\u00E4t", "Signal quality"));
            Set("TranslationTVDeviceType", T("Typ", "Type"));
            Set("TranslationTVServer", T("TV-Server", "TV server"));
            Set("TranslationUpTime", T("Laufzeit", "Uptime"));
            Set("TranslationUsed", T("belegt", "used"));
            Set("FooterText", T("MENU: Aktionen   INFO: Ansicht   BACK: zur\u00FCck",
                "MENU: actions   INFO: view   BACK: exit"));
        }

        private void SetSectionProperties()
        {
            string name;
            switch (currentSection)
            {
                case "Details":
                    name = T("Details", "Details");
                    break;
                case "Gauges":
                    name = T("Instrumente", "Gauges");
                    break;
                case "Summary":
                    name = T("Zusammenfassung", "Summary");
                    break;
                default:
                    name = T("\u00DCberblick", "Overview");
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
            menu.Add(T("Hauptspeicher leeren", "Flush memory"));
            menu.Add(T("Caches leeren", "Flush caches"));
            menu.Add(T("Papierkorb leeren", "Empty recycle bin"));
            menu.Add(T("Nicht reagierende Prozesse beenden", "Kill not responding processes"));
            menu.Add(T("Zeit synchronisieren", "Synchronize time"));
            menu.Add(T("Computer wecken (WOL)", "Wake computer (WOL)"));
            menu.Add(T("USB-Ger\u00E4te sicher entfernen", "Safely remove USB devices"));
            menu.Add(T("Wiederherstellungspunkt erstellen", "Create restore point"));
            menu.Add(T("Aktualisieren", "Refresh"));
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
                    statusMessage = T("Aktualisiert", "Refreshed");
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

        private string T(string de, string en)
        {
            return german ? de : en;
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
