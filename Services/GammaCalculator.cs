using System;
using Gamma_Pro.WinForms.Models;

namespace Gamma_Pro.WinForms.Services
{
    internal static class GammaCalculator
    {
        private const double Midpoint = 127.5;

        public static GammaRamp CreateDefaultRamp()
        {
            return CreateRamp(GammaSettings.CreateDefault());
        }

        public static GammaRamp CreateRamp(GammaSettings settings)
        {
            var safeSettings = (settings ?? GammaSettings.CreateDefault()).ToClamped();
            var generated = CreateCurve(safeSettings.Gamma, safeSettings.Brightness, safeSettings.Contrast);
            var identity = GammaRamp.CreateIdentity();

            switch (safeSettings.Channel)
            {
                case GammaSettings.ChannelRed:
                    return new GammaRamp(generated, identity.Green, identity.Blue);
                case GammaSettings.ChannelGreen:
                    return new GammaRamp(identity.Red, generated, identity.Blue);
                case GammaSettings.ChannelBlue:
                    return new GammaRamp(identity.Red, identity.Green, generated);
                case GammaSettings.ChannelLinked:
                default:
                    return new GammaRamp(generated, generated, generated);
            }
        }

        public static ushort[] CreateCurve(double gamma, int brightnessPercent, double contrast)
        {
            gamma = GammaSettings.ClampGamma(gamma);
            brightnessPercent = GammaSettings.ClampBrightness(brightnessPercent);
            contrast = GammaSettings.ClampContrast(contrast);

            var values = new ushort[GammaRamp.ChannelLength];

            for (var index = 0; index < GammaRamp.ChannelLength; index++)
            {
                var value = (index - Midpoint) * contrast + Midpoint;
                value = Clamp(value, 0.0, 255.0);
                value = Math.Pow(value / 255.0, 1.0 / gamma) * 255.0;
                value += (brightnessPercent / 100.0) * 255.0;
                value = Clamp(value, 0.0, 255.0);
                values[index] = ToRampValue(value);
            }

            return values;
        }

        private static ushort ToRampValue(double value)
        {
            if (double.IsNaN(value) || double.IsNegativeInfinity(value))
            {
                value = 0.0;
            }
            else if (double.IsPositiveInfinity(value))
            {
                value = 255.0;
            }

            value = Clamp(value, 0.0, 255.0);

            var scaled = Math.Round(value * 257.0, MidpointRounding.AwayFromZero);
            if (scaled <= ushort.MinValue)
            {
                return ushort.MinValue;
            }

            if (scaled >= ushort.MaxValue)
            {
                return ushort.MaxValue;
            }

            return (ushort)scaled;
        }

        private static double Clamp(double value, double minimum, double maximum)
        {
            if (value < minimum)
            {
                return minimum;
            }

            if (value > maximum)
            {
                return maximum;
            }

            return value;
        }
    }
}
