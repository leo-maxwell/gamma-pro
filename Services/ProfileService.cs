using System;
using System.Collections.Generic;
using Gamma_Pro.WinForms.Models;

namespace Gamma_Pro.WinForms.Services
{
    internal sealed class ProfileService
    {
        private readonly PortableConfigService configService;
        private readonly LocalizationService localizationService;
        private AppConfig config;

        public ProfileService(PortableConfigService configService, AppConfig config, LocalizationService localizationService)
        {
            if (configService == null)
            {
                throw new ArgumentNullException("configService");
            }

            this.configService = configService;
            this.localizationService = localizationService ?? new LocalizationService(AppConfig.LanguageEnglish);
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
                statusMessage = localizationService.Text("NoProfileSelected");
                return null;
            }

            var isNormalProfile = activeProfile.IsNormal();
            if (isNormalProfile)
            {
                HotkeyBinding normalHotkey;
                if (!ValidateHotkey(activeProfile.Name, hotkey, out normalHotkey, out statusMessage))
                {
                    return null;
                }

                activeProfile.Name = Profile.DefaultProfileName;
                activeProfile.ApplySettings(GammaSettings.CreateDefault());
                activeProfile.Hotkey = normalHotkey;
                configService.Save(config);
                statusMessage = localizationService.Text("SavedNormalHotkey");
                return activeProfile;
            }

            string normalizedName;
            if (!Profile.IsValidName(requestedName, out normalizedName, out statusMessage))
            {
                statusMessage = localizationService.LocalizeKnownMessage(statusMessage);
                return null;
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
            statusMessage = localizationService.Format("SavedProfile", activeProfile.Name);
            return activeProfile;
        }

        public Profile SaveAsProfile(GammaSettings settings, out string statusMessage)
        {
            statusMessage = string.Empty;
            var name = GetNextProfileName();

            var profile = Profile.Create(name, settings, null);
            config.Profiles.Add(profile);
            configService.Save(config);
            statusMessage = localizationService.Format("CreatedProfile", profile.Name);
            return profile;
        }

        public bool DeleteProfile(Profile profile, out string statusMessage)
        {
            statusMessage = string.Empty;
            if (profile == null)
            {
                statusMessage = localizationService.Text("NoProfileSelected");
                return false;
            }

            if (profile.IsNormal())
            {
                statusMessage = localizationService.Text("NormalCannotBeDeleted");
                return false;
            }

            var existing = FindProfileByName(profile.Name);
            if (existing == null)
            {
                statusMessage = localizationService.Text("SelectedProfileMissing");
                return false;
            }

            config.Profiles.Remove(existing);
            configService.Save(config);
            statusMessage = localizationService.Format("DeletedProfile", profile.Name);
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
                    statusMessage = localizationService.Text("ProfileNamesMustBeUnique");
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

            if (HotkeyBinding.IsReservedAppShortcut(hotkey))
            {
                statusMessage = localizationService.Text("ReservedAppShortcutHotkey");
                return false;
            }

            if (!HotkeyBinding.TryNormalize(hotkey, out normalizedHotkey, out statusMessage))
            {
                statusMessage = localizationService.LocalizeKnownMessage(statusMessage);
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
                    statusMessage = localizationService.Text("HotkeyDuplicateProfile");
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
                var candidate = index == 1
                    ? localizationService.Text("NewProfileName")
                    : localizationService.Format("NewProfileNameWithIndex", index);
                if (System.Text.Encoding.UTF8.GetByteCount(candidate) > Profile.MaximumNameUtf8Bytes)
                {
                    candidate = localizationService.Format("NewShortProfileNameWithIndex", index);
                }

                if (!existingNames.Contains(candidate))
                {
                    return candidate;
                }
            }
        }
    }
}
