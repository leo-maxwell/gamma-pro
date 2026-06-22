using System;
using System.Collections.Generic;
using Gamma_Pro.WinForms.Models;

namespace Gamma_Pro.WinForms.Services
{
    internal static class GammaCalculatorVerification
    {
        public static IList<string> Validate()
        {
            var failures = new List<string>();

            var defaultRamp = GammaCalculator.CreateDefaultRamp();
            ValidateRamp("Default", defaultRamp, failures);
            ValidateIdentityRamp(defaultRamp, failures);

            var linkedSettings = GammaSettings.CreateLinked(1.25, 10, 1.20);
            var linkedRamp = GammaCalculator.CreateRamp(linkedSettings);
            ValidateRamp("Linked", linkedRamp, failures);
            if (!ChannelsMatch(linkedRamp.Red, linkedRamp.Green) ||
                !ChannelsMatch(linkedRamp.Red, linkedRamp.Blue))
            {
                failures.Add("Linked settings must produce identical red, green, and blue ramps.");
            }

            var perChannelSettings = new GammaSettings(GammaSettings.ChannelGreen, 1.40, 0, 1.00);

            var perChannelRamp = GammaCalculator.CreateRamp(perChannelSettings);
            ValidateRamp("Per-channel", perChannelRamp, failures);
            if (!IsIdentity(perChannelRamp.Red) ||
                ChannelsMatch(perChannelRamp.Red, perChannelRamp.Green) ||
                !IsIdentity(perChannelRamp.Blue))
            {
                failures.Add("Green channel mode must generate only the green ramp and keep red/blue identity.");
            }

            ValidateKnownFormulaValue(failures);
            ValidateInvalidInputHandling(failures);

            return failures;
        }

        private static void ValidateInvalidInputHandling(ICollection<string> failures)
        {
            try
            {
                var settings = new GammaSettings("Bogus", double.NaN, 999, double.PositiveInfinity);

                ValidateRamp("Invalid input", GammaCalculator.CreateRamp(settings), failures);
            }
            catch (Exception ex)
            {
                failures.Add("Invalid numeric settings should be clamped without throwing: " + ex.GetType().Name);
            }
        }

        private static void ValidateKnownFormulaValue(ICollection<string> failures)
        {
            var curve = GammaCalculator.CreateCurve(2.00, 10, 1.50);
            var expected = CalculateExpectedValue(128, 2.00, 10, 1.50);
            if (curve[128] != expected)
            {
                failures.Add("Gamma formula mismatch at index 128.");
            }
        }

        private static ushort CalculateExpectedValue(int index, double gamma, int brightnessPercent, double contrast)
        {
            var value = (index - 127.5) * contrast + 127.5;
            value = Math.Max(0.0, Math.Min(255.0, value));
            value = Math.Pow(value / 255.0, 1.0 / gamma) * 255.0;
            value += (brightnessPercent / 100.0) * 255.0;
            value = Math.Max(0.0, Math.Min(255.0, value));
            return (ushort)Math.Round(value * 257.0, MidpointRounding.AwayFromZero);
        }

        private static void ValidateRamp(string name, GammaRamp ramp, ICollection<string> failures)
        {
            if (ramp == null)
            {
                failures.Add(name + " ramp must not be null.");
                return;
            }

            ValidateChannel(name + " red", ramp.Red, failures);
            ValidateChannel(name + " green", ramp.Green, failures);
            ValidateChannel(name + " blue", ramp.Blue, failures);
        }

        private static void ValidateIdentityRamp(GammaRamp ramp, ICollection<string> failures)
        {
            if (ramp.Red[0] != ushort.MinValue ||
                ramp.Green[0] != ushort.MinValue ||
                ramp.Blue[0] != ushort.MinValue)
            {
                failures.Add("Default ramp index 0 must map to 0.");
            }

            if (ramp.Red[GammaRamp.ChannelLength - 1] != ushort.MaxValue ||
                ramp.Green[GammaRamp.ChannelLength - 1] != ushort.MaxValue ||
                ramp.Blue[GammaRamp.ChannelLength - 1] != ushort.MaxValue)
            {
                failures.Add("Default ramp index 255 must map to 65535.");
            }

            for (var index = 0; index < GammaRamp.ChannelLength; index++)
            {
                var expected = (ushort)(index * 257);
                if (ramp.Red[index] != expected ||
                    ramp.Green[index] != expected ||
                    ramp.Blue[index] != expected)
                {
                    failures.Add("Default ramp should be an identity ramp.");
                    return;
                }
            }
        }

        private static bool IsIdentity(ushort[] channel)
        {
            if (channel == null || channel.Length != GammaRamp.ChannelLength)
            {
                return false;
            }

            for (var index = 0; index < channel.Length; index++)
            {
                if (channel[index] != (ushort)(index * 257))
                {
                    return false;
                }
            }

            return true;
        }

        private static void ValidateChannel(string name, ushort[] channel, ICollection<string> failures)
        {
            if (channel == null)
            {
                failures.Add(name + " channel must not be null.");
                return;
            }

            if (channel.Length != GammaRamp.ChannelLength)
            {
                failures.Add(name + " channel must contain exactly 256 entries.");
                return;
            }

            var previousValue = ushort.MinValue;
            for (var index = 0; index < channel.Length; index++)
            {
                if (channel[index] < previousValue)
                {
                    failures.Add(name + " channel must be monotonic.");
                    return;
                }

                previousValue = channel[index];
            }
        }

        private static bool ChannelsMatch(ushort[] first, ushort[] second)
        {
            if (first == null || second == null || first.Length != second.Length)
            {
                return false;
            }

            for (var index = 0; index < first.Length; index++)
            {
                if (first[index] != second[index])
                {
                    return false;
                }
            }

            return true;
        }
    }
}
