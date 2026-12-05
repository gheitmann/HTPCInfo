using System;
using MediaPortal.Profile;

namespace HTPCInfo
{
    internal sealed class HTPCInfoSettings
    {
        private const string Section = "HTPCInfo";

        internal int RefreshSeconds { get; set; }
        internal bool ShowTvService { get; set; }

        internal HTPCInfoSettings()
        {
            RefreshSeconds = 2;
            ShowTvService = true;
        }

        internal static HTPCInfoSettings Load()
        {
            HTPCInfoSettings settings = new HTPCInfoSettings();
            try
            {
                using (Settings reader = new MPSettings())
                {
                    settings.RefreshSeconds = reader.GetValueAsInt(Section, "refreshSeconds", settings.RefreshSeconds);
                    settings.ShowTvService = reader.GetValueAsBool(Section, "showTvService", settings.ShowTvService);
                }
            }
            catch
            {
            }
            if (settings.RefreshSeconds < 1 || settings.RefreshSeconds > 60)
            {
                settings.RefreshSeconds = 2;
            }
            return settings;
        }

        internal void Save()
        {
            using (Settings writer = new MPSettings())
            {
                writer.SetValue(Section, "refreshSeconds", RefreshSeconds);
                writer.SetValueAsBool(Section, "showTvService", ShowTvService);
            }
        }
    }
}
