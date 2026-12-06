using System;
using System.Drawing;
using System.Windows.Forms;

namespace HTPCInfo
{
    internal sealed class HTPCInfoSetupForm : Form
    {
        private readonly HTPCInfoSettings settings;
        private readonly NumericUpDown refreshBox;
        private readonly CheckBox sensorsBox;
        private readonly CheckBox tvBox;
        private readonly CheckBox networkBox;
        private readonly CheckBox externalIpBox;
        private readonly CheckBox diskIoBox;
        private readonly ComboBox sectionBox;
        private readonly ComboBox sensorBox;
        private readonly TextBox wolMacBox;
        private readonly TextBox wolBroadcastBox;
        private readonly TextBox timeServerBox;

        internal HTPCInfoSetupForm(HTPCInfoSettings settings)
        {
            this.settings = settings;
            Text = "HTPC Info Settings";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterScreen;
            MaximizeBox = false;
            MinimizeBox = false;
            ClientSize = new Size(520, 430);

            Label refreshLabel = new Label();
            refreshLabel.Text = "Refresh interval (seconds):";
            refreshLabel.SetBounds(16, 18, 180, 22);
            Controls.Add(refreshLabel);

            refreshBox = new NumericUpDown();
            refreshBox.Minimum = 1;
            refreshBox.Maximum = 60;
            refreshBox.Value = Math.Max(1, Math.Min(60, settings.RefreshSeconds));
            refreshBox.SetBounds(200, 15, 80, 24);
            Controls.Add(refreshBox);

            sensorsBox = new CheckBox();
            sensorsBox.Text = "Read hardware sensors (OpenHardwareMonitor, LibreHardwareMonitor, ACPI/WMI)";
            sensorsBox.Checked = settings.ShowSensors;
            sensorsBox.SetBounds(16, 50, 480, 24);
            Controls.Add(sensorsBox);

            tvBox = new CheckBox();
            tvBox.Text = "Read TV Server, TV cards and TV clients";
            tvBox.Checked = settings.ShowTvService;
            tvBox.SetBounds(16, 78, 480, 24);
            Controls.Add(tvBox);

            networkBox = new CheckBox();
            networkBox.Text = "Read network addresses and traffic";
            networkBox.Checked = settings.ShowNetwork;
            networkBox.SetBounds(16, 106, 480, 24);
            Controls.Add(networkBox);

            externalIpBox = new CheckBox();
            externalIpBox.Text = "Resolve external IP address (api.ipify.org, cached for one hour)";
            externalIpBox.Checked = settings.ShowExternalIp;
            externalIpBox.SetBounds(16, 134, 480, 24);
            Controls.Add(externalIpBox);

            diskIoBox = new CheckBox();
            diskIoBox.Text = "Read disk read/write throughput";
            diskIoBox.Checked = settings.ShowDiskIo;
            diskIoBox.SetBounds(16, 162, 480, 24);
            Controls.Add(diskIoBox);

            Label sectionLabel = new Label();
            sectionLabel.Text = "Default section:";
            sectionLabel.SetBounds(16, 200, 120, 22);
            Controls.Add(sectionLabel);

            sectionBox = new ComboBox();
            sectionBox.DropDownStyle = ComboBoxStyle.DropDownList;
            sectionBox.SetBounds(140, 197, 180, 24);
            sectionBox.Items.Add("Overview");
            sectionBox.Items.Add("Details");
            sectionBox.Items.Add("Gauges");
            sectionBox.Items.Add("Summary");
            sectionBox.SelectedItem = settings.SectionView;
            if (sectionBox.SelectedIndex < 0)
            {
                sectionBox.SelectedIndex = 0;
            }
            Controls.Add(sectionBox);

            Label sensorLabel = new Label();
            sensorLabel.Text = "Sensor provider:";
            sensorLabel.SetBounds(16, 234, 120, 22);
            Controls.Add(sensorLabel);

            sensorBox = new ComboBox();
            sensorBox.DropDownStyle = ComboBoxStyle.DropDownList;
            sensorBox.SetBounds(140, 231, 180, 24);
            sensorBox.Items.Add("Auto");
            sensorBox.Items.Add("OpenHardwareMonitor");
            sensorBox.Items.Add("LibreHardwareMonitor");
            sensorBox.Items.Add("ACPI/WMI");
            sensorBox.SelectedItem = settings.SensorProvider;
            if (sensorBox.SelectedIndex < 0)
            {
                sensorBox.SelectedIndex = 0;
            }
            Controls.Add(sensorBox);

            Label wolLabel = new Label();
            wolLabel.Text = "Wake On LAN MAC:";
            wolLabel.SetBounds(16, 272, 120, 22);
            Controls.Add(wolLabel);

            wolMacBox = new TextBox();
            wolMacBox.SetBounds(140, 269, 180, 24);
            wolMacBox.Text = settings.WolMac;
            Controls.Add(wolMacBox);

            Label broadcastLabel = new Label();
            broadcastLabel.Text = "Broadcast:";
            broadcastLabel.SetBounds(330, 272, 70, 22);
            Controls.Add(broadcastLabel);

            wolBroadcastBox = new TextBox();
            wolBroadcastBox.SetBounds(400, 269, 100, 24);
            wolBroadcastBox.Text = settings.WolBroadcast;
            Controls.Add(wolBroadcastBox);

            Label timeLabel = new Label();
            timeLabel.Text = "Time server:";
            timeLabel.SetBounds(16, 310, 120, 22);
            Controls.Add(timeLabel);

            timeServerBox = new TextBox();
            timeServerBox.SetBounds(140, 307, 360, 24);
            timeServerBox.Text = settings.TimeServer;
            Controls.Add(timeServerBox);

            Label hint = new Label();
            hint.Text = "Actions are available from the MENU key or the action buttons in the skin.";
            hint.SetBounds(16, 344, 480, 22);
            hint.ForeColor = Color.DimGray;
            Controls.Add(hint);

            Button ok = new Button();
            ok.Text = "OK";
            ok.SetBounds(312, 388, 90, 28);
            ok.Click += delegate { Commit(); };
            Controls.Add(ok);

            Button cancel = new Button();
            cancel.Text = "Cancel";
            cancel.SetBounds(408, 388, 90, 28);
            cancel.DialogResult = DialogResult.Cancel;
            Controls.Add(cancel);

            AcceptButton = ok;
            CancelButton = cancel;
        }

        private void Commit()
        {
            settings.RefreshSeconds = (int)refreshBox.Value;
            settings.ShowSensors = sensorsBox.Checked;
            settings.ShowTvService = tvBox.Checked;
            settings.ShowNetwork = networkBox.Checked;
            settings.ShowExternalIp = externalIpBox.Checked;
            settings.ShowDiskIo = diskIoBox.Checked;
            settings.SectionView = sectionBox.SelectedItem == null ? "Overview" : sectionBox.SelectedItem.ToString();
            settings.SensorProvider = sensorBox.SelectedItem == null ? "Auto" : sensorBox.SelectedItem.ToString();
            settings.WolMac = wolMacBox.Text.Trim();
            settings.WolBroadcast = string.IsNullOrEmpty(wolBroadcastBox.Text.Trim())
                ? "255.255.255.255"
                : wolBroadcastBox.Text.Trim();
            settings.TimeServer = string.IsNullOrEmpty(timeServerBox.Text.Trim())
                ? "time.windows.com"
                : timeServerBox.Text.Trim();
            settings.Save();
            DialogResult = DialogResult.OK;
            Close();
        }
    }
}
