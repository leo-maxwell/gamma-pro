using System;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;
using Gamma_Pro.WinForms.Models;
using Gamma_Pro.WinForms.Services;

namespace Gamma_Pro.WinForms
{
    internal sealed class AboutForm : Form
    {
        private Icon windowIcon;
        private Icon titleIcon;

        public AboutForm(LocalizationService localizationService)
        {
            localizationService = localizationService ?? new LocalizationService(AppConfig.LanguageEnglish);
            windowIcon = AppIcons.CreateAppIcon();
            titleIcon = AppIcons.CreateAppTitleIcon();

            Text = localizationService.Format("AboutTitle", localizationService.Text("AppTitle"));
            Icon = windowIcon;
            AppIcons.ApplyWindowIcons(this, windowIcon, titleIcon);
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            ClientSize = new Size(720, 240);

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

            table.Controls.Add(CreateLabel(localizationService.Format("AboutBy", "Leo Maxwell")), 0, 0);
            table.Controls.Add(CreateLabel(localizationService.Text("AboutLicense")), 0, 1);
            table.Controls.Add(CreateLabel(localizationService.Format("AboutThanks", "Nyaacinth")), 0, 2);

            var sourceLink = new LinkLabel
            {
                AutoSize = false,
                Dock = DockStyle.Fill,
                Text = localizationService.Format("AboutSource", "https://github.com/leo-maxwell/gamma-pro"),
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
            table.Controls.Add(sourceLink, 0, 3);

            Controls.Add(table);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            RefreshWindowIcons();
        }

        protected override void OnDpiChanged(DpiChangedEventArgs e)
        {
            base.OnDpiChanged(e);
            RefreshWindowIcons();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && windowIcon != null)
            {
                windowIcon.Dispose();
                windowIcon = null;
            }

            if (disposing && titleIcon != null)
            {
                titleIcon.Dispose();
                titleIcon = null;
            }

            base.Dispose(disposing);
        }

        private void RefreshWindowIcons()
        {
            var dpi = DpiHelper.GetDeviceDpi(this);
            ReplaceIcon(ref windowIcon, AppIcons.CreateAppIcon(dpi));
            ReplaceIcon(ref titleIcon, AppIcons.CreateAppTitleIcon(dpi));

            Icon = windowIcon;
            AppIcons.ApplyWindowIcons(this, windowIcon, titleIcon);
        }

        private static void ReplaceIcon(ref Icon current, Icon replacement)
        {
            var previous = current;
            current = replacement;

            if (previous != null)
            {
                previous.Dispose();
            }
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
