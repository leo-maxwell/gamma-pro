using System;
using System.Collections.Generic;
using GammaPro.WinForms.Models;

namespace GammaPro.WinForms.Services
{
    internal sealed class ProfileService
    {
        private readonly PortableConfigService configService;
        private AppConfig config;

        public ProfileService(PortableConfigService configService, AppConfig config)
        {
            if (configService == null)
            {
                throw new ArgumentNullException("configService");
            }

            this.configService = configService;
            this.config = config ?? AppConfig.CreateDefault();
        }

        public AppConfig Config
        {
            get { return config; }
        }

        public IList<Profile> ListProfiles()
        {
            return config.Profiles.AsReadOnly();
        }

        public Profile GetNormalProfile()
        {
            return config.GetNormalProfile();
        }

        public Profile FindProfileByName(string profileName)
        {
            return config.FindProfileByName(profileName);
        }

        public void SaveLanguage(string language)
        {
            config.Language = AppConfig.IsKnownLanguage(language) ? language : AppConfig.LanguageEnglish;
            configService.Save(config);
        }

        public Profile SaveProfile(
            Profile activeProfile,
            string requestedName,
            GammaSettings settings,
            HotkeyBinding hotkey,
            out string statusMessage)
        {
            statusMessage = string.Empty;
            if (activeProfile == null)
            {
                statusMessage = "No profile is selected.";
                return null;
            }

            string normalizedName;
            if (!Profile.IsValidName(requestedName, out normalizedName, out statusMessage))
            {
                return null;
            }

            var isNormalProfile = activeProfile.IsNormal();
            if (isNormalProfile)
            {
                if (!string.Equals(requestedName, Profile.DefaultProfileName, StringComparison.Ordinal))
                {
                    statusMessage = "Normal cannot be renamed.";
                    return null;
                }
            }

            if (!ValidateUniqueName(activeProfile.Name, normalizedName, out statusMessage))
            {
                return null;
            }

            HotkeyBinding normalizedHotkey;
            if (!ValidateHotkey(activeProfile.Name, hotkey, out normalizedHotkey, out statusMessage))
            {
                return null;
            }

            activeProfile.Name = isNormalProfile ? Profile.DefaultProfileName : normalizedName;
            activeProfile.ApplySettings(isNormalProfile ? GammaSettings.CreateDefault() : settings);
            activeProfile.Hotkey = normalizedHotkey;
            configService.Save(config);
            statusMessage = "Saved profile \"" + activeProfile.Name + "\".";
            return activeProfile;
        }

        public Profile SaveAsProfile(GammaSettings settings, out string statusMessage)
        {
            statusMessage = string.Empty;
            var name = GetNextProfileName();

            var profile = Profile.Create(name, settings, null);
            config.Profiles.Add(profile);
            configService.Save(config);
            statusMessage = "Created profile \"" + profile.Name + "\".";
            return profile;
        }

        public bool DeleteProfile(Profile profile, out string statusMessage)
        {
            statusMessage = string.Empty;
            if (profile == null)
            {
                statusMessage = "No profile is selected.";
                return false;
            }

            if (profile.IsNormal())
            {
                statusMessage = "Normal cannot be deleted.";
                return false;
            }

            var existing = FindProfileByName(profile.Name);
            if (existing == null)
            {
                statusMessage = "Selected profile no longer exists.";
                return false;
            }

            config.Profiles.Remove(existing);
            configService.Save(config);
            statusMessage = "Deleted profile \"" + profile.Name + "\".";
            return true;
        }

        private bool ValidateUniqueName(string existingProfileName, string requestedName, out string statusMessage)
        {
            foreach (var profile in config.Profiles)
            {
                if (profile == null)
                {
                    continue;
                }

                if (string.Equals(profile.Name, existingProfileName, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                if (string.Equals(profile.Name, requestedName, StringComparison.OrdinalIgnoreCase))
                {
                    statusMessage = "Profile names must be unique.";
                    return false;
                }
            }

            statusMessage = string.Empty;
            return true;
        }

        private bool ValidateHotkey(
            string existingProfileName,
            HotkeyBinding hotkey,
            out HotkeyBinding normalizedHotkey,
            out string statusMessage)
        {
            normalizedHotkey = null;
            statusMessage = string.Empty;

            if (hotkey == null)
            {
                return true;
            }

            if (!HotkeyBinding.TryNormalize(hotkey, out normalizedHotkey, out statusMessage))
            {
                return false;
            }

            foreach (var profile in config.Profiles)
            {
                if (profile == null || profile.Hotkey == null)
                {
                    continue;
                }

                if (!string.IsNullOrWhiteSpace(existingProfileName) &&
                    string.Equals(profile.Name, existingProfileName, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                if (HotkeyBinding.AreEquivalent(profile.Hotkey, normalizedHotkey))
                {
                    statusMessage = "Hotkey is already assigned to another Gamma Pro profile.";
                    return false;
                }
            }

            return true;
        }

        private string GetNextProfileName()
        {
            var existingNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var profile in config.Profiles)
            {
                if (profile != null && !string.IsNullOrWhiteSpace(profile.Name))
                {
                    existingNames.Add(profile.Name);
                }
            }

            for (var index = 1; ; index++)
            {
                var candidate = index == 1 ? "New Profile" : "New Profile " + index;
                if (System.Text.Encoding.UTF8.GetByteCount(candidate) > Profile.MaximumNameUtf8Bytes)
                {
                    candidate = "New " + index;
                }

                if (!existingNames.Contains(candidate))
                {
                    return candidate;
                }
            }
        }
    }
}
