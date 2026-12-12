using System;
using MediaPortal.Profile;

namespace HTPCInfo
{
    internal sealed class HTPCInfoSettings
    {
        private const string Section = "HTPCInfo";

        internal int RefreshSeconds { get; set; }
        internal bool ShowSensors { get; set; }
        internal bool ShowTvService { get; set; }
        internal bool ShowNetwork { get; set; }
        internal bool ShowExternalIp { get; set; }
        internal bool ShowDiskIo { get; set; }
        internal string SectionView { get; set; }
        internal string WolMac { get; set; }
        internal string WolBroadcast { get; set; }
        internal string TimeServer { get; set; }
        internal string SensorProvider { get; set; }
        internal string LhmHttpUrl { get; set; }

        internal HTPCInfoSettings()
        {
            RefreshSeconds = 2;
            ShowSensors = true;
            ShowTvService = true;
            ShowNetwork = true;
            ShowExternalIp = true;
            ShowDiskIo = true;
            SectionView = "Overview";
            WolMac = string.Empty;
            WolBroadcast = "255.255.255.255";
            TimeServer = "time.windows.com";
            SensorProvider = "Auto";
            LhmHttpUrl = LhmHttpProvider.DefaultUrl;
        }

        internal static HTPCInfoSettings Load()
        {
            HTPCInfoSettings settings = new HTPCInfoSettings();
            try
            {
                using (Settings reader = new MPSettings())
                {
                    settings.RefreshSeconds = reader.GetValueAsInt(Section, "refreshSeconds", settings.RefreshSeconds);
                    settings.ShowSensors = reader.GetValueAsBool(Section, "showSensors", settings.ShowSensors);
                    settings.ShowTvService = reader.GetValueAsBool(Section, "showTvService", settings.ShowTvService);
                    settings.ShowNetwork = reader.GetValueAsBool(Section, "showNetwork", settings.ShowNetwork);
                    settings.ShowExternalIp = reader.GetValueAsBool(Section, "showExternalIp", settings.ShowExternalIp);
                    settings.ShowDiskIo = reader.GetValueAsBool(Section, "showDiskIo", settings.ShowDiskIo);
                    settings.SectionView = reader.GetValueAsString(Section, "sectionView", settings.SectionView);
                    settings.WolMac = reader.GetValueAsString(Section, "wolMac", settings.WolMac);
                    settings.WolBroadcast = reader.GetValueAsString(Section, "wolBroadcast", settings.WolBroadcast);
                    settings.TimeServer = reader.GetValueAsString(Section, "timeServer", settings.TimeServer);
                    settings.SensorProvider = reader.GetValueAsString(Section, "sensorProvider", settings.SensorProvider);
                    settings.LhmHttpUrl = reader.GetValueAsString(Section, "lhmHttpUrl", settings.LhmHttpUrl);
                }
            }
            catch
            {
            }

            if (settings.RefreshSeconds < 1 || settings.RefreshSeconds > 60)
            {
                settings.RefreshSeconds = 2;
            }
            if (string.IsNullOrEmpty(settings.SectionView))
            {
                settings.SectionView = "Overview";
            }
            if (string.IsNullOrEmpty(settings.WolBroadcast))
            {
                settings.WolBroadcast = "255.255.255.255";
            }
            if (string.IsNullOrEmpty(settings.TimeServer))
            {
                settings.TimeServer = "time.windows.com";
            }
            if (string.IsNullOrEmpty(settings.SensorProvider))
            {
                settings.SensorProvider = "Auto";
            }
            if (string.IsNullOrEmpty(settings.LhmHttpUrl))
            {
                settings.LhmHttpUrl = LhmHttpProvider.DefaultUrl;
            }
            return settings;
        }

        internal void Save()
        {
            using (Settings writer = new MPSettings())
            {
                writer.SetValue(Section, "refreshSeconds", RefreshSeconds);
                writer.SetValueAsBool(Section, "showSensors", ShowSensors);
                writer.SetValueAsBool(Section, "showTvService", ShowTvService);
                writer.SetValueAsBool(Section, "showNetwork", ShowNetwork);
                writer.SetValueAsBool(Section, "showExternalIp", ShowExternalIp);
                writer.SetValueAsBool(Section, "showDiskIo", ShowDiskIo);
                writer.SetValue(Section, "sectionView", SectionView);
                writer.SetValue(Section, "wolMac", WolMac);
                writer.SetValue(Section, "wolBroadcast", WolBroadcast);
                writer.SetValue(Section, "timeServer", TimeServer);
                writer.SetValue(Section, "sensorProvider", SensorProvider);
                writer.SetValue(Section, "lhmHttpUrl", LhmHttpUrl);
            }
        }
    }
}
