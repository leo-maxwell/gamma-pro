using System;
using System.Drawing;
using System.Windows.Forms;

namespace Gamma_Pro.WinForms
{
    internal static class DpiHelper
    {
        public const int BaseDpi = 96;

        public static int Scale(int logicalPixels, int dpi)
        {
            return (int)Math.Round(logicalPixels * GetScaleFactor(dpi), MidpointRounding.AwayFromZero);
        }

        public static float Scale(float logicalPixels, int dpi)
        {
            return logicalPixels * (float)GetScaleFactor(dpi);
        }

        public static Size Scale(Size logicalSize, int dpi)
        {
            return new Size(Scale(logicalSize.Width, dpi), Scale(logicalSize.Height, dpi));
        }

        public static int GetDeviceDpi(Control control)
        {
            if (control == null || control.DeviceDpi <= 0)
            {
                return BaseDpi;
            }

            return control.DeviceDpi;
        }

        private static double GetScaleFactor(int dpi)
        {
            return dpi <= 0 ? 1.0 : dpi / (double)BaseDpi;
        }
    }
}
