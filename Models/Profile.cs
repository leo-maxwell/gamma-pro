using System;
using System.Runtime.Serialization;
using System.Text;

namespace GammaPro.WinForms.Models
{
    [DataContract]
    internal sealed class Profile
    {
        public const string DefaultProfileName = "Normal";
        public const int MaximumNameUtf8Bytes = 32;

        public Profile()
        {
            Name = DefaultProfileName;
            Channel = GammaSettings.ChannelLinked;
            Gamma = GammaSettings.DefaultGamma;
            Brightness = GammaSettings.DefaultBrightness;
            Contrast = GammaSettings.DefaultContrast;
            Hotkey = null;
        }

        [DataMember(Name = "name", Order = 1)]
        public string Name { get; set; }

        [DataMember(Name = "channel", Order = 2)]
        public string Channel { get; set; }

        [DataMember(Name = "gamma", Order = 3)]
        public double Gamma { get; set; }

        [DataMember(Name = "brightness", Order = 4)]
        public int Brightness { get; set; }

        [DataMember(Name = "contrast", Order = 5)]
        public double Contrast { get; set; }

        [DataMember(Name = "hotkey", Order = 6, EmitDefaultValue = true)]
        public HotkeyBinding Hotkey { get; set; }

        public static Profile CreateDefault()
        {
            return Create(DefaultProfileName, GammaSettings.CreateDefault(), null);
        }

        public static Profile Create(string name, GammaSettings settings, HotkeyBinding hotkey)
        {
            var safeSettings = (settings ?? GammaSettings.CreateDefault()).ToClamped();
            var profile = new Profile
            {
                Name = string.IsNullOrWhiteSpace(name) ? DefaultProfileName : name.Trim(),
                Channel = safeSettings.Channel,
                Gamma = safeSettings.Gamma,
                Brightness = safeSettings.Brightness,
                Contrast = safeSettings.Contrast,
                Hotkey = hotkey == null ? null : hotkey.Clone()
            };

            if (IsNormalName(profile.Name))
            {
                profile.Name = DefaultProfileName;
            }

            return profile;
        }

        public Profile Clone()
        {
            return new Profile
            {
                Name = Name,
                Channel = Channel,
                Gamma = Gamma,
                Brightness = Brightness,
                Contrast = Contrast,
                Hotkey = Hotkey == null ? null : Hotkey.Clone()
            };
        }

        public GammaSettings ToSettings()
        {
            return new GammaSettings(Channel, Gamma, Brightness, Contrast).ToClamped();
        }

        public void ApplySettings(GammaSettings settings)
        {
            var safeSettings = (settings ?? GammaSettings.CreateDefault()).ToClamped();
            Channel = safeSettings.Channel;
            Gamma = safeSettings.Gamma;
            Brightness = safeSettings.Brightness;
            Contrast = safeSettings.Contrast;
        }

        public bool IsNormal()
        {
            return IsNormalName(Name);
        }

        public static bool IsNormalName(string value)
        {
            return string.Equals(value == null ? null : value.Trim(), DefaultProfileName, StringComparison.OrdinalIgnoreCase);
        }

        public static bool IsValidName(string value, out string normalizedName, out string errorMessage)
        {
            normalizedName = string.IsNullOrWhiteSpace(value) ? string.Empty : value.Trim();
            if (normalizedName.Length == 0)
            {
                errorMessage = "Profile name cannot be empty.";
                return false;
            }

            if (Encoding.UTF8.GetByteCount(normalizedName) > MaximumNameUtf8Bytes)
            {
                errorMessage = "Profile name must not exceed 32 UTF-8 bytes.";
                return false;
            }

            errorMessage = string.Empty;
            return true;
        }

        public override string ToString()
        {
            return Name;
        }
    }
}
