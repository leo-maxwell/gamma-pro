using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using GammaPro.WinForms.Models;
using GammaPro.WinForms.Services;

namespace GammaPro.WinForms.Controls
{
    internal sealed class LutPreviewControl : Control
    {
        private const int LogicalPlotPadding = 14;
        private const int LogicalMinimumSide = 160;
        private const float LogicalThinLineWidth = 1f;
        private const float LogicalCurveLineWidth = 2.3f;

        private GammaRamp ramp;
        private string channel;

        public LutPreviewControl()
        {
            ramp = GammaRamp.CreateIdentity();
            channel = GammaSettings.ChannelLinked;
            BackColor = SystemColors.Window;
            DoubleBuffered = true;
            TabStop = false;

            SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw |
                ControlStyles.UserPaint,
                true);

            ApplyDpiMetrics();
            DpiChangedAfterParent += delegate { ApplyDpiMetrics(); };
        }

        public GammaRamp Ramp
        {
            get { return ramp; }
            set { SetRamp(value); }
        }

        public void SetRamp(GammaRamp value)
        {
            SetRamp(value, GammaSettings.ChannelLinked);
        }

        public void SetRamp(GammaRamp value, string selectedChannel)
        {
            ramp = value ?? GammaRamp.CreateIdentity();
            channel = GammaSettings.NormalizeChannel(selectedChannel);
            Invalidate();
        }

        public void SetSettings(GammaSettings settings)
        {
            var safeSettings = (settings ?? GammaSettings.CreateDefault()).ToClamped();
            SetRamp(GammaCalculator.CreateRamp(safeSettings), safeSettings.Channel);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);

            var graphics = e.Graphics;
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            graphics.Clear(BackColor);

            var dpi = DpiHelper.GetDeviceDpi(this);
            var plotBounds = GetPlotBounds(ClientRectangle, DpiHelper.Scale(LogicalPlotPadding, dpi));
            if (plotBounds.Width <= 2 || plotBounds.Height <= 2)
            {
                return;
            }

            var thinLineWidth = Math.Max(1f, DpiHelper.Scale(LogicalThinLineWidth, dpi));
            DrawGrid(graphics, plotBounds, thinLineWidth);

            DrawCurve(
                graphics,
                plotBounds,
                GetSelectedCurve(),
                GetSelectedColor(),
                Math.Max(1f, DpiHelper.Scale(LogicalCurveLineWidth, dpi)));
        }

        private void ApplyDpiMetrics()
        {
            var side = DpiHelper.Scale(LogicalMinimumSide, DpiHelper.GetDeviceDpi(this));
            MinimumSize = new Size(side, side);
            Invalidate();
        }

        private static Rectangle GetPlotBounds(Rectangle clientRectangle, int plotPadding)
        {
            var bounds = Rectangle.Inflate(clientRectangle, -plotPadding, -plotPadding);
            var side = Math.Min(bounds.Width, bounds.Height);
            var left = bounds.Left + ((bounds.Width - side) / 2);
            var top = bounds.Top + ((bounds.Height - side) / 2);
            return new Rectangle(left, top, side, side);
        }

        private static void DrawGrid(Graphics graphics, Rectangle bounds, float penWidth)
        {
            using (var gridPen = new Pen(Color.FromArgb(225, 225, 225), penWidth))
            using (var borderPen = new Pen(Color.FromArgb(170, 170, 170), penWidth))
            using (var identityPen = new Pen(Color.FromArgb(145, 145, 145), penWidth))
            {
                identityPen.DashStyle = DashStyle.Dash;

                for (var index = 1; index < 4; index++)
                {
                    var x = bounds.Left + (bounds.Width * index / 4f);
                    graphics.DrawLine(gridPen, x, bounds.Top, x, bounds.Bottom);

                    var y = bounds.Top + (bounds.Height * index / 4f);
                    graphics.DrawLine(gridPen, bounds.Left, y, bounds.Right, y);
                }

                graphics.DrawLine(identityPen, bounds.Left, bounds.Bottom, bounds.Right, bounds.Top);
                graphics.DrawRectangle(borderPen, bounds);
            }
        }

        private static void DrawCurve(Graphics graphics, Rectangle bounds, ushort[] channel, Color color, float width)
        {
            if (channel == null || channel.Length == 0)
            {
                return;
            }

            var points = new PointF[channel.Length];
            var xMax = Math.Max(0, bounds.Width - 1);
            var yMax = Math.Max(0, bounds.Height - 1);

            for (var index = 0; index < channel.Length; index++)
            {
                var x = channel.Length == 1
                    ? bounds.Left
                    : bounds.Left + (index * xMax / (float)(channel.Length - 1));

                var normalizedOutput = channel[index] / (float)ushort.MaxValue;
                if (normalizedOutput < 0f)
                {
                    normalizedOutput = 0f;
                }
                else if (normalizedOutput > 1f)
                {
                    normalizedOutput = 1f;
                }

                var y = bounds.Top + yMax - (normalizedOutput * yMax);
                points[index] = new PointF(x, y);
            }

            using (var pen = new Pen(color, width))
            {
                pen.LineJoin = LineJoin.Round;
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                graphics.DrawLines(pen, points);
            }
        }

        private ushort[] GetSelectedCurve()
        {
            switch (channel)
            {
                case GammaSettings.ChannelRed:
                    return ramp.Red;
                case GammaSettings.ChannelGreen:
                    return ramp.Green;
                case GammaSettings.ChannelBlue:
                    return ramp.Blue;
                case GammaSettings.ChannelLinked:
                default:
                    return ramp.Red;
            }
        }

        private Color GetSelectedColor()
        {
            switch (channel)
            {
                case GammaSettings.ChannelRed:
                    return Color.FromArgb(210, 190, 52, 62);
                case GammaSettings.ChannelGreen:
                    return Color.FromArgb(210, 35, 150, 85);
                case GammaSettings.ChannelBlue:
                    return Color.FromArgb(210, 45, 115, 205);
                case GammaSettings.ChannelLinked:
                default:
                    return Color.FromArgb(230, 40, 40, 40);
            }
        }
    }
}
