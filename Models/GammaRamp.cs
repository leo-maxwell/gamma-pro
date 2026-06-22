using System;

namespace Gamma_Pro.WinForms.Models
{
    internal sealed class GammaRamp
    {
        public const int ChannelLength = 256;

        public GammaRamp(ushort[] red, ushort[] green, ushort[] blue)
        {
            ValidateChannel(red, "red");
            ValidateChannel(green, "green");
            ValidateChannel(blue, "blue");

            Red = (ushort[])red.Clone();
            Green = (ushort[])green.Clone();
            Blue = (ushort[])blue.Clone();
        }

        public ushort[] Red { get; private set; }

        public ushort[] Green { get; private set; }

        public ushort[] Blue { get; private set; }

        public static GammaRamp CreateIdentity()
        {
            var red = new ushort[ChannelLength];
            var green = new ushort[ChannelLength];
            var blue = new ushort[ChannelLength];

            for (var index = 0; index < ChannelLength; index++)
            {
                var value = (ushort)(index * 257);
                red[index] = value;
                green[index] = value;
                blue[index] = value;
            }

            return new GammaRamp(red, green, blue);
        }

        public static void ValidateChannel(ushort[] channel, string channelName)
        {
            if (channel == null)
            {
                throw new ArgumentNullException(channelName);
            }

            if (channel.Length != ChannelLength)
            {
                throw new ArgumentException(
                    string.Format("Gamma ramp channel '{0}' must contain exactly {1} entries.", channelName, ChannelLength),
                    channelName);
            }
        }
    }
}
