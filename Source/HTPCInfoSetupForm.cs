using System;
using System.Drawing;
using System.Windows.Forms;

namespace HTPCInfo
{
    internal sealed class HTPCInfoSetupForm : Form
    {
        private readonly HTPCInfoSettings settings;
        private readonly NumericUpDown refreshBox;
        private readonly CheckBox tvBox;

        internal HTPCInfoSetupForm(HTPCInfoSettings settings)
        {
            this.settings = settings;
            Text = "HTPC Info Settings";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterScreen;
            MaximizeBox = false;
            MinimizeBox = false;
            ClientSize = new Size(340, 150);

            Label label = new Label();
            label.Text = "Refresh interval (seconds):";
            label.SetBounds(16, 18, 180, 22);
            Controls.Add(label);

            refreshBox = new NumericUpDown();
            refreshBox.Minimum = 1;
            refreshBox.Maximum = 60;
            refreshBox.Value = Math.Max(1, Math.Min(60, settings.RefreshSeconds));
            refreshBox.SetBounds(200, 16, 100, 24);
            Controls.Add(refreshBox);

            tvBox = new CheckBox();
            tvBox.Text = "Show TV Server service status";
            tvBox.Checked = settings.ShowTvService;
            tvBox.SetBounds(16, 56, 300, 24);
            Controls.Add(tvBox);

            Button ok = new Button();
            ok.Text = "OK";
            ok.SetBounds(140, 106, 90, 28);
            ok.Click += delegate
            {
                settings.RefreshSeconds = (int)refreshBox.Value;
                settings.ShowTvService = tvBox.Checked;
                settings.Save();
                DialogResult = DialogResult.OK;
                Close();
            };
            Controls.Add(ok);

            Button cancel = new Button();
            cancel.Text = "Cancel";
            cancel.SetBounds(240, 106, 90, 28);
            cancel.DialogResult = DialogResult.Cancel;
            Controls.Add(cancel);

            AcceptButton = ok;
            CancelButton = cancel;
        }
    }
}
