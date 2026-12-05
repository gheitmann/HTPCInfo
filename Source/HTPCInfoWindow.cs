using System;
using System.Diagnostics;
using System.Text;
using MediaPortal.GUI.Library;

namespace HTPCInfo
{
    public class HTPCInfoWindow : GUIWindow, ISetupForm
    {
        private const int WindowId = 3365;

        [SkinControl(3)] protected GUITextScrollUpControl infoText = null;
        [SkinControl(4)] protected GUILabelControl headerLabel = null;
        [SkinControl(5)] protected GUILabelControl statusLabel = null;

        private HTPCInfoSettings settings;
        private PerformanceCounter cpuCounter;
        private System.Windows.Forms.Timer timer;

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
            headerLabel.Label = "HTPC Info";
            try
            {
                cpuCounter = new PerformanceCounter("Processor", "% Processor Time", "_Total");
                cpuCounter.NextValue();
            }
            catch
            {
                cpuCounter = null;
            }

            RestartTimer();
            UpdateSnapshot();
        }

        protected override void OnPageDestroy(int newWindowId)
        {
            if (timer != null)
            {
                timer.Stop();
                timer.Dispose();
                timer = null;
            }
            if (cpuCounter != null)
            {
                cpuCounter.Dispose();
                cpuCounter = null;
            }
            base.OnPageDestroy(newWindowId);
        }

        private void RestartTimer()
        {
            if (timer != null)
            {
                timer.Stop();
                timer.Dispose();
            }
            timer = new System.Windows.Forms.Timer();
            timer.Interval = settings.RefreshSeconds * 1000;
            timer.Tick += delegate { UpdateSnapshot(); };
            timer.Start();
        }

        private void UpdateSnapshot()
        {
            SystemSnapshot snapshot = SystemInfo.Read(cpuCounter, settings.ShowTvService);
            StringBuilder text = new StringBuilder();
            text.AppendLine("CPU:       " + snapshot.Cpu);
            text.AppendLine("RAM:       " + snapshot.Memory);
            text.AppendLine("Uptime:    " + snapshot.Uptime);
            text.AppendLine("OS:        " + snapshot.Os);
            text.AppendLine("Processes: " + snapshot.Processes);
            text.AppendLine();
            text.AppendLine("Disks:");
            text.AppendLine(snapshot.Disks);
            if (settings.ShowTvService)
            {
                text.AppendLine();
                text.AppendLine("TV Service: " + snapshot.TvService);
            }
            if (infoText != null)
            {
                infoText.Label = text.ToString();
            }
            if (statusLabel != null)
            {
                statusLabel.Label = "Refresh: " + settings.RefreshSeconds + "s   |   MENU: settings";
            }
        }

        public override void OnAction(MediaPortal.GUI.Library.Action action)
        {
            base.OnAction(action);

            if (action.wID == MediaPortal.GUI.Library.Action.ActionType.ACTION_PREVIOUS_MENU)
            {
                GUIWindowManager.ShowPreviousWindow();
                return;
            }

            if (action.wID == MediaPortal.GUI.Library.Action.ActionType.ACTION_SHOW_INFO)
            {
                UpdateSnapshot();
                return;
            }

            if (action.wID == MediaPortal.GUI.Library.Action.ActionType.ACTION_CONTEXT_MENU ||
                action.wID == MediaPortal.GUI.Library.Action.ActionType.ACTION_SHOW_ACTIONMENU)
            {
                using (HTPCInfoSetupForm form = new HTPCInfoSetupForm(HTPCInfoSettings.Load()))
                {
                    if (form.ShowDialog() == System.Windows.Forms.DialogResult.OK)
                    {
                        settings = HTPCInfoSettings.Load();
                        RestartTimer();
                        UpdateSnapshot();
                    }
                }
            }
        }

        #region ISetupForm

        public string PluginName()
        {
            return "HTPC Info";
        }

        public string Description()
        {
            return "CPU, memory, disk, uptime and TV Server status.";
        }

        public string Author()
        {
            return "Backdrop project";
        }

        public void ShowPlugin()
        {
            using (HTPCInfoSetupForm form = new HTPCInfoSetupForm(HTPCInfoSettings.Load()))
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
