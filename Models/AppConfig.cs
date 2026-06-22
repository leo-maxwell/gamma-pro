using System.Collections.Generic;
using System.Globalization;
using System.Runtime.Serialization;

namespace Gamma_Pro.WinForms.Models
{
    [DataContract]
    internal sealed class AppConfig
    {
        public const int CurrentSchemaVersion = 1;

        public const string LanguageEnglish = "en-US";
        public const string LanguageSimplifiedChinese = "zh-CN";
        public const string LanguageTraditionalChinese = "zh-TW";

        public AppConfig()
        {
            SchemaVersion = CurrentSchemaVersion;
            Language = DetectSystemLanguage();
            Profiles = new List<Profile>();
            Profiles.Add(Profile.CreateDefault());
        }

        [DataMember(Name = "schemaVersion", Order = 1)]
        public int SchemaVersion { get; set; }

        [DataMember(Name = "language", Order = 2)]
        public string Language { get; set; }

        [DataMember(Name = "profiles", Order = 3)]
        public List<Profile> Profiles { get; set; }

        public static AppConfig CreateDefault()
        {
            return new AppConfig();
        }

        public static bool IsKnownLanguage(string value)
        {
            return value == LanguageEnglish
                || value == LanguageSimplifiedChinese
                || value == LanguageTraditionalChinese;
        }

        public static string DetectSystemLanguage()
        {
            var culture = CultureInfo.InstalledUICulture;
            var name = culture == null ? string.Empty : culture.Name;
            var ietf = culture == null ? string.Empty : culture.IetfLanguageTag;

            if (IsSimplifiedChinese(name) || IsSimplifiedChinese(ietf))
            {
                return LanguageSimplifiedChinese;
            }

            if (IsTraditionalChinese(name) || IsTraditionalChinese(ietf))
            {
                return LanguageTraditionalChinese;
            }

            return LanguageEnglish;
        }

        public Profile FindProfileByName(string profileName)
        {
            if (string.IsNullOrWhiteSpace(profileName) || Profiles == null)
            {
                return null;
            }

            foreach (var profile in Profiles)
            {
                if (profile != null && string.Equals(profile.Name, profileName, System.StringComparison.OrdinalIgnoreCase))
                {
                    return profile;
                }
            }

            return null;
        }

        public Profile GetNormalProfile()
        {
            return FindProfileByName(Profile.DefaultProfileName) ?? Profile.CreateDefault();
        }

        private static bool IsSimplifiedChinese(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return false;
            }

            value = value.ToLowerInvariant();
            return value == "zh-cn"
                || value == "zh-sg"
                || value == "zh-hans"
                || value.StartsWith("zh-hans-", System.StringComparison.Ordinal);
        }

        private static bool IsTraditionalChinese(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return false;
            }

            value = value.ToLowerInvariant();
            return value == "zh-tw"
                || value == "zh-hk"
                || value == "zh-mo"
                || value == "zh-hant"
                || value.StartsWith("zh-hant-", System.StringComparison.Ordinal);
        }

        [OnDeserializing]
        private void OnDeserializing(StreamingContext context)
        {
            Profiles = new List<Profile>();
        }
    }
}
