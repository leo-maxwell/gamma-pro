using System;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;

namespace GammaPro.WinForms
{
    internal sealed class AboutForm : Form
    {
        private readonly Icon windowIcon;
        private readonly Icon titleIcon;

        public AboutForm()
        {
            windowIcon = AppIcons.CreateAppIcon();
            titleIcon = AppIcons.CreateAppTitleIcon();

            Text = "About Gamma Pro";
            Icon = windowIcon;
            AppIcons.ApplyTitleIcon(this, titleIcon);
            AutoScaleMode = AutoScaleMode.Dpi;
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            ClientSize = new Size(360, 150);

            var table = new TableLayoutPanel
            {
                ColumnCount = 1,
                Dock = DockStyle.Fill,
                Padding = new Padding(16),
                RowCount = 4
            };
            table.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
            table.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
            table.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
            table.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            table.Controls.Add(CreateLabel("By: Leo Maxwell"), 0, 0);
            table.Controls.Add(CreateLabel("Under GPL v3"), 0, 1);

            var sourceLink = new LinkLabel
            {
                AutoSize = false,
                Dock = DockStyle.Fill,
                Text = "Source: https://github.com/leo-maxwell/gamma-pro",
                TextAlign = ContentAlignment.MiddleLeft
            };
            sourceLink.LinkClicked += delegate
            {
                try
                {
                    Process.Start("https://github.com/leo-maxwell/gamma-pro");
                }
                catch
                {
                }
            };
            table.Controls.Add(sourceLink, 0, 2);

            Controls.Add(table);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && windowIcon != null)
            {
                windowIcon.Dispose();
            }

            if (disposing && titleIcon != null)
            {
                titleIcon.Dispose();
            }

            base.Dispose(disposing);
        }

        private static Label CreateLabel(string text)
        {
            return new Label
            {
                AutoSize = false,
                Dock = DockStyle.Fill,
                Text = text,
                TextAlign = ContentAlignment.MiddleLeft
            };
        }
    }
}
