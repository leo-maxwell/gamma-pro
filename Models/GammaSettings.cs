namespace Gamma_Pro.WinForms.Models
{
    internal sealed class GammaSettings
    {
        public const string ChannelLinked = "Linked";
        public const string ChannelRed = "Red";
        public const string ChannelGreen = "Green";
        public const string ChannelBlue = "Blue";

        public const double MinimumGamma = 0.20;
        public const double MaximumGamma = 4.45;
        public const double DefaultGamma = 1.00;

        public const int MinimumBrightness = -50;
        public const int MaximumBrightness = 50;
        public const int DefaultBrightness = 0;

        public const double MinimumContrast = 0.20;
        public const double MaximumContrast = 5.00;
        public const double DefaultContrast = 1.00;

        public GammaSettings()
            : this(ChannelLinked, DefaultGamma, DefaultBrightness, DefaultContrast)
        {
        }

        public GammaSettings(string channel, double gamma, int brightness, double contrast)
        {
            Channel = NormalizeChannel(channel);
            Gamma = gamma;
            Brightness = brightness;
            Contrast = contrast;
        }

        public string Channel { get; set; }

        public double Gamma { get; set; }

        public int Brightness { get; set; }

        public double Contrast { get; set; }

        public static GammaSettings CreateDefault()
        {
            return new GammaSettings();
        }

        public static GammaSettings CreateLinked(double gamma, int brightness, double contrast)
        {
            return new GammaSettings(ChannelLinked, gamma, brightness, contrast).ToClamped();
        }

        public GammaSettings Clone()
        {
            return new GammaSettings(Channel, Gamma, Brightness, Contrast);
        }

        public GammaSettings ToClamped()
        {
            return new GammaSettings(
                NormalizeChannel(Channel),
                ClampGamma(Gamma),
                ClampBrightness(Brightness),
                ClampContrast(Contrast));
        }

        public void ClampInPlace()
        {
            var clamped = ToClamped();
            Channel = clamped.Channel;
            Gamma = clamped.Gamma;
            Brightness = clamped.Brightness;
            Contrast = clamped.Contrast;
        }

        public void ResetToDefault()
        {
            Channel = ChannelLinked;
            Gamma = DefaultGamma;
            Brightness = DefaultBrightness;
            Contrast = DefaultContrast;
        }

        public bool IsDefault()
        {
            var clamped = ToClamped();
            return clamped.Channel == ChannelLinked
                && clamped.Gamma == DefaultGamma
                && clamped.Brightness == DefaultBrightness
                && clamped.Contrast == DefaultContrast;
        }

        public static bool IsKnownChannel(string channel)
        {
            return string.Equals(channel, ChannelLinked, System.StringComparison.Ordinal)
                || string.Equals(channel, ChannelRed, System.StringComparison.Ordinal)
                || string.Equals(channel, ChannelGreen, System.StringComparison.Ordinal)
                || string.Equals(channel, ChannelBlue, System.StringComparison.Ordinal);
        }

        public static string NormalizeChannel(string channel)
        {
            if (string.Equals(channel, ChannelRed, System.StringComparison.OrdinalIgnoreCase))
            {
                return ChannelRed;
            }

            if (string.Equals(channel, ChannelGreen, System.StringComparison.OrdinalIgnoreCase))
            {
                return ChannelGreen;
            }

            if (string.Equals(channel, ChannelBlue, System.StringComparison.OrdinalIgnoreCase))
            {
                return ChannelBlue;
            }

            return ChannelLinked;
        }

        public static double ClampGamma(double value)
        {
            return ClampFinite(value, MinimumGamma, MaximumGamma, DefaultGamma);
        }

        public static int ClampBrightness(int value)
        {
            if (value < MinimumBrightness)
            {
                return MinimumBrightness;
            }

            if (value > MaximumBrightness)
            {
                return MaximumBrightness;
            }

            return value;
        }

        public static double ClampContrast(double value)
        {
            return ClampFinite(value, MinimumContrast, MaximumContrast, DefaultContrast);
        }

        private static double ClampFinite(double value, double minimum, double maximum, double defaultValue)
        {
            if (double.IsNaN(value))
            {
                return defaultValue;
            }

            if (double.IsNegativeInfinity(value))
            {
                return minimum;
            }

            if (double.IsPositiveInfinity(value))
            {
                return maximum;
            }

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
