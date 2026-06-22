using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;
using System.Xml;
using Gamma_Pro.WinForms.Models;

namespace Gamma_Pro.WinForms.Services
{
    internal sealed class PortableConfigException : Exception
    {
        public PortableConfigException(string message)
            : base(message)
        {
        }

        public PortableConfigException(string message, Exception innerException)
            : base(message, innerException)
        {
        }
    }

    internal sealed class PortableConfigService
    {
        public PortableConfigService()
        {
            CurrentConfig = AppConfig.CreateDefault();
        }

        public AppConfig CurrentConfig { get; private set; }

        public string ConfigFilePath
        {
            get { return AppPaths.ConfigFilePath; }
        }

        public AppConfig Load(out string statusMessage)
        {
            if (!File.Exists(ConfigFilePath))
            {
                CurrentConfig = AppConfig.CreateDefault();
                SaveRequiredConfig(CurrentConfig, "create");
                statusMessage = "Created portable config.";
                return CurrentConfig;
            }

            AppConfig loadedConfig;
            try
            {
                loadedConfig = ReadConfigFile();
                ValidateRoot(loadedConfig);
            }
            catch (Exception ex)
            {
                CurrentConfig = RecoverInvalidConfig(ex, out statusMessage);
                return CurrentConfig;
            }

            var repairMessages = new List<string>();
            var repairedConfig = RepairConfig(loadedConfig, repairMessages);
            CurrentConfig = repairedConfig;

            if (repairMessages.Count > 0)
            {
                SaveRequiredConfig(CurrentConfig, "repair");
                statusMessage = "Repaired portable config: " + string.Join(" ", repairMessages.ToArray());
                return CurrentConfig;
            }

            statusMessage = "Loaded portable config.";
            return CurrentConfig;
        }

        public void Save(AppConfig config)
        {
            CurrentConfig = RepairConfig(config ?? AppConfig.CreateDefault(), new List<string>());
            SaveRequiredConfig(CurrentConfig, "save");
        }

        public AppConfig Reload(out string statusMessage)
        {
            return Load(out statusMessage);
        }

        private AppConfig ReadConfigFile()
        {
            using (var stream = new FileStream(ConfigFilePath, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                var serializer = CreateSerializer();
                var config = serializer.ReadObject(stream) as AppConfig;
                if (config == null)
                {
                    throw new SerializationException("Config file did not contain a valid Gamma Pro config object.");
                }

                return config;
            }
        }

        private static void ValidateRoot(AppConfig config)
        {
            if (config == null)
            {
                throw new SerializationException("Config file did not contain a valid Gamma Pro config object.");
            }

            if (config.SchemaVersion != AppConfig.CurrentSchemaVersion)
            {
                throw new SerializationException("Config schemaVersion is missing or unsupported.");
            }
        }

        private AppConfig RecoverInvalidConfig(Exception exception, out string statusMessage)
        {
            var backupPath = BuildInvalidConfigPath();
            try
            {
                File.Move(ConfigFilePath, backupPath);
            }
            catch (Exception ex)
            {
                throw new PortableConfigException(
                    "Gamma Pro could not preserve the invalid configuration file. " + ex.Message,
                    ex);
            }

            var config = AppConfig.CreateDefault();
            SaveRequiredConfig(config, "replace invalid config");
            statusMessage = "Invalid config was renamed to " + Path.GetFileName(backupPath) + "; created a fresh portable config.";
            return config;
        }

        private AppConfig RepairConfig(AppConfig config, IList<string> repairMessages)
        {
            var repaired = new AppConfig
            {
                SchemaVersion = AppConfig.CurrentSchemaVersion,
                Language = NormalizeLanguage(config == null ? null : config.Language, repairMessages),
                Profiles = new List<Profile>()
            };

            var usedNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var usedHotkeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var sawNormal = false;

            if (config != null && config.Profiles != null)
            {
                foreach (var profile in config.Profiles)
                {
                    Profile repairedProfile;
                    string reason;
                    if (!TryRepairProfile(profile, usedNames, usedHotkeys, out repairedProfile, out reason))
                    {
                        repairMessages.Add(reason);
                        continue;
                    }

                    if (repairedProfile.IsNormal())
                    {
                        if (sawNormal)
                        {
                            repairMessages.Add("Skipped duplicate Normal profile.");
                            continue;
                        }

                        repairedProfile.Name = Profile.DefaultProfileName;
                        if (!HasDefaultNormalSettings(repairedProfile))
                        {
                            repairedProfile.ApplySettings(GammaSettings.CreateDefault());
                            repairMessages.Add("Repaired Normal profile color settings.");
                        }

                        sawNormal = true;
                    }

                    usedNames.Add(repairedProfile.Name);
                    if (repairedProfile.Hotkey != null)
                    {
                        usedHotkeys.Add(repairedProfile.Hotkey.GetSignature());
                    }

                    repaired.Profiles.Add(repairedProfile);
                }
            }
            else
            {
                repairMessages.Add("Config did not contain a profiles array.");
            }

            if (!sawNormal)
            {
                repaired.Profiles.Insert(0, Profile.CreateDefault());
                repairMessages.Add("Created missing Normal profile.");
            }

            if (repaired.Profiles.Count == 0)
            {
                repaired.Profiles.Add(Profile.CreateDefault());
                repairMessages.Add("Created default profile set.");
            }

            return repaired;
        }

        private static string NormalizeLanguage(string language, IList<string> repairMessages)
        {
            if (string.IsNullOrWhiteSpace(language))
            {
                repairMessages.Add("Detected language setting.");
                return AppConfig.DetectSystemLanguage();
            }

            language = language.Trim();
            if (AppConfig.IsKnownLanguage(language))
            {
                return language;
            }

            repairMessages.Add("Repaired invalid language setting.");
            return AppConfig.DetectSystemLanguage();
        }

        private static bool TryRepairProfile(
            Profile profile,
            ISet<string> usedNames,
            ISet<string> usedHotkeys,
            out Profile repairedProfile,
            out string reason)
        {
            repairedProfile = null;
            reason = string.Empty;

            if (profile == null)
            {
                reason = "Skipped null profile.";
                return false;
            }

            string normalizedName;
            if (!Profile.IsValidName(profile.Name, out normalizedName, out reason))
            {
                reason = "Skipped invalid profile: " + reason;
                return false;
            }

            if (usedNames.Contains(normalizedName))
            {
                reason = "Skipped duplicate profile \"" + normalizedName + "\".";
                return false;
            }

            var settings = new GammaSettings(profile.Channel, profile.Gamma, profile.Brightness, profile.Contrast);
            if (!IsProfileSettingRangeValid(profile))
            {
                reason = "Skipped profile \"" + normalizedName + "\" because its color values were out of range.";
                return false;
            }

            if (!GammaSettings.IsKnownChannel(profile.Channel))
            {
                reason = "Skipped profile \"" + normalizedName + "\" because its channel was invalid.";
                return false;
            }

            HotkeyBinding hotkey = null;
            if (profile.Hotkey != null)
            {
                string hotkeyError;
                if (!HotkeyBinding.TryNormalize(profile.Hotkey, out hotkey, out hotkeyError))
                {
                    reason = "Skipped profile \"" + normalizedName + "\" because its hotkey was invalid.";
                    return false;
                }

                if (hotkey != null && usedHotkeys.Contains(hotkey.GetSignature()))
                {
                    reason = "Skipped profile \"" + normalizedName + "\" because its hotkey duplicates another profile.";
                    return false;
                }
            }

            repairedProfile = Profile.Create(normalizedName, settings.ToClamped(), hotkey);
            return true;
        }

        private static bool HasDefaultNormalSettings(Profile profile)
        {
            if (profile == null)
            {
                return false;
            }

            return string.Equals(profile.Channel, GammaSettings.ChannelLinked, StringComparison.Ordinal)
                && profile.Gamma == GammaSettings.DefaultGamma
                && profile.Brightness == GammaSettings.DefaultBrightness
                && profile.Contrast == GammaSettings.DefaultContrast;
        }

        private static bool IsProfileSettingRangeValid(Profile profile)
        {
            if (profile == null)
            {
                return false;
            }

            return IsFinite(profile.Gamma)
                && IsFinite(profile.Contrast)
                && profile.Gamma >= GammaSettings.MinimumGamma
                && profile.Gamma <= GammaSettings.MaximumGamma
                && profile.Brightness >= GammaSettings.MinimumBrightness
                && profile.Brightness <= GammaSettings.MaximumBrightness
                && profile.Contrast >= GammaSettings.MinimumContrast
                && profile.Contrast <= GammaSettings.MaximumContrast;
        }

        private static bool IsFinite(double value)
        {
            return !double.IsNaN(value) && !double.IsInfinity(value);
        }

        private void SaveRequiredConfig(AppConfig config, string operation)
        {
            string writeError;
            if (!AppPaths.CanWriteExecutableDirectory(out writeError))
            {
                throw new PortableConfigException(
                    "Gamma Pro cannot " + operation + " " + ConfigFilePath + ": " + writeError);
            }

            var tempPath = Path.Combine(
                AppPaths.ExecutableDirectory,
                AppPaths.ConfigFileName + ".tmp." + Guid.NewGuid().ToString("N"));

            try
            {
                SerializeToFile(config, tempPath);

                if (File.Exists(ConfigFilePath))
                {
                    File.Replace(tempPath, ConfigFilePath, null);
                }
                else
                {
                    File.Move(tempPath, ConfigFilePath);
                }
            }
            catch (UnauthorizedAccessException ex)
            {
                throw new PortableConfigException("Gamma Pro cannot write " + ConfigFilePath + ": " + ex.Message, ex);
            }
            catch (IOException ex)
            {
                throw new PortableConfigException("Gamma Pro cannot write " + ConfigFilePath + ": " + ex.Message, ex);
            }
            finally
            {
                TryDeleteTempFile(tempPath);
            }
        }

        private static DataContractJsonSerializer CreateSerializer()
        {
            return new DataContractJsonSerializer(typeof(AppConfig));
        }

        private static void SerializeToFile(AppConfig config, string path)
        {
            using (var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            using (var writer = JsonReaderWriterFactory.CreateJsonWriter(stream, Encoding.UTF8, false, true, "  "))
            {
                CreateSerializer().WriteObject(writer, config);
            }
        }

        private static string BuildInvalidConfigPath()
        {
            var directory = AppPaths.ExecutableDirectory;
            var candidate = Path.Combine(directory, "Gamma Pro (old).json");
            if (!File.Exists(candidate))
            {
                return candidate;
            }

            for (var index = 2; ; index++)
            {
                candidate = Path.Combine(directory, "Gamma Pro (old " + index + ").json");
                if (!File.Exists(candidate))
                {
                    return candidate;
                }
            }
        }

        private static void TryDeleteTempFile(string tempPath)
        {
            try
            {
                if (File.Exists(tempPath))
                {
                    File.Delete(tempPath);
                }
            }
            catch
            {
            }
        }
    }
}
