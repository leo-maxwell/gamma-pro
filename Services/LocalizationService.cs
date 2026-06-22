using System;
using System.Collections.Generic;
using System.Globalization;
using Gamma_Pro.WinForms.Models;

namespace Gamma_Pro.WinForms.Services
{
    internal sealed class LocalizationService
    {
        private static readonly Dictionary<string, string> KnownMessageKeys = CreateKnownMessageKeys();
        private readonly Dictionary<string, Dictionary<string, string>> strings;

        public LocalizationService(string language)
        {
            strings = CreateStrings();
            Language = AppConfig.IsKnownLanguage(language) ? language : AppConfig.LanguageEnglish;
        }

        public string Language { get; private set; }

        public void SetLanguage(string language)
        {
            Language = AppConfig.IsKnownLanguage(language) ? language : AppConfig.LanguageEnglish;
        }

        public string Text(string key)
        {
            Dictionary<string, string> languageStrings;
            if (strings.TryGetValue(Language, out languageStrings) && languageStrings.ContainsKey(key))
            {
                return languageStrings[key];
            }

            languageStrings = strings[AppConfig.LanguageEnglish];
            return languageStrings.ContainsKey(key) ? languageStrings[key] : key;
        }

        public string Format(string key, params object[] args)
        {
            return string.Format(CultureInfo.CurrentCulture, Text(key), args);
        }

        public string LocalizeKnownMessage(string message)
        {
            if (string.IsNullOrWhiteSpace(message))
            {
                return message;
            }

            var trimmed = message.Trim();

            string key;
            if (KnownMessageKeys.TryGetValue(trimmed, out key))
            {
                return Text(key);
            }

            const string invalidConfigPrefix = "Invalid config was renamed to ";
            const string invalidConfigSuffix = "; created a fresh portable config.";
            if (trimmed.StartsWith(invalidConfigPrefix, StringComparison.Ordinal)
                && trimmed.EndsWith(invalidConfigSuffix, StringComparison.Ordinal))
            {
                var fileName = trimmed.Substring(
                    invalidConfigPrefix.Length,
                    trimmed.Length - invalidConfigPrefix.Length - invalidConfigSuffix.Length);
                return Format("ConfigRecovered", fileName);
            }

            if (trimmed.StartsWith("Repaired portable config:", StringComparison.Ordinal))
            {
                return Text("ConfigRepaired");
            }

            const string cannotPreservePrefix = "Gamma Pro could not preserve the invalid configuration file. ";
            if (trimmed.StartsWith(cannotPreservePrefix, StringComparison.Ordinal))
            {
                return Format("ConfigCannotPreserveInvalid", trimmed.Substring(cannotPreservePrefix.Length));
            }

            const string cannotWritePrefix = "Gamma Pro cannot write ";
            if (trimmed.StartsWith(cannotWritePrefix, StringComparison.Ordinal))
            {
                var details = trimmed.Substring(cannotWritePrefix.Length);
                var separatorIndex = details.IndexOf(": ", StringComparison.Ordinal);
                if (separatorIndex >= 0)
                {
                    return Format(
                        "ConfigCannotWrite",
                        details.Substring(0, separatorIndex),
                        details.Substring(separatorIndex + 2));
                }
            }

            const string cannotUpdatePrefix = "Gamma Pro cannot ";
            if (trimmed.StartsWith(cannotUpdatePrefix, StringComparison.Ordinal))
            {
                var details = trimmed.Substring(cannotUpdatePrefix.Length);
                var separatorIndex = details.IndexOf(": ", StringComparison.Ordinal);
                if (separatorIndex >= 0)
                {
                    return Format("ConfigCannotUpdate", details.Substring(separatorIndex + 2));
                }
            }

            return trimmed;
        }

        private static Dictionary<string, string> CreateKnownMessageKeys()
        {
            return new Dictionary<string, string>(StringComparer.Ordinal)
            {
                { "Created portable config.", "ConfigCreated" },
                { "Loaded portable config.", "ConfigLoaded" },
                { "No profile is selected.", "NoProfileSelected" },
                { "ProfileNameEmpty", "ProfileNameEmpty" },
                { "ProfileNameTooLong", "ProfileNameTooLong" },
                { "Profile name cannot be empty.", "ProfileNameEmpty" },
                { "Profile name must not exceed 32 UTF-8 bytes.", "ProfileNameTooLong" },
                { "ReservedAppShortcutHotkey", "ReservedAppShortcutHotkey" },
                { "Gamma Pro shortcuts cannot be assigned as profile hotkeys.", "ReservedAppShortcutHotkey" },
                { "HotkeyKeyInvalid", "HotkeyKeyInvalid" },
                { "Hotkey key must be a Windows virtual-key name.", "HotkeyKeyInvalid" },
                { "HotkeyNeedsNonModifier", "HotkeyNeedsNonModifier" },
                { "Hotkey must include one non-modifier key.", "HotkeyNeedsNonModifier" },
                { "HotkeyEscReserved", "HotkeyEscReserved" },
                { "Esc is reserved for canceling hotkey recording.", "HotkeyEscReserved" },
                { "HotkeyRequiresModifierRule", "HotkeyRequiresModifierRule" },
                { "Hotkeys without modifiers are allowed only for F1 through F24, media keys, browser keys, launch keys, and Pause.", "HotkeyRequiresModifierRule" },
                { "CommonEditingShortcutHotkey", "CommonEditingShortcutHotkey" },
                { "Common editing shortcuts cannot be assigned as profile hotkeys.", "CommonEditingShortcutHotkey" },
                { "HotkeyModifierInvalid", "HotkeyModifierInvalid" },
                { "Hotkey modifier must be Ctrl, Alt, Shift, or Win.", "HotkeyModifierInvalid" },
                { "HotkeyDuplicateProfile", "HotkeyDuplicateProfile" },
                { "Hotkey is already assigned to another Gamma Pro profile.", "HotkeyDuplicateProfile" },
                { "Normal cannot be deleted.", "NormalCannotBeDeleted" },
                { "Selected profile no longer exists.", "SelectedProfileMissing" },
                { "Profile names must be unique.", "ProfileNamesMustBeUnique" },
                { "Skipped duplicate Normal profile.", "ConfigSkippedDuplicateNormal" },
                { "Repaired Normal profile color settings.", "ConfigRepairedNormalColorSettings" },
                { "Config did not contain a profiles array.", "ConfigNoProfilesArray" },
                { "Created missing Normal profile.", "ConfigCreatedMissingNormal" },
                { "Created default profile set.", "ConfigCreatedDefaultProfileSet" },
                { "Detected language setting.", "ConfigDetectedLanguage" },
                { "Repaired invalid language setting.", "ConfigRepairedInvalidLanguage" },
                { "Skipped null profile.", "ConfigSkippedNullProfile" }
            };
        }

        private static Dictionary<string, Dictionary<string, string>> CreateStrings()
        {
            return new Dictionary<string, Dictionary<string, string>>
            {
                {
                    AppConfig.LanguageEnglish,
                    new Dictionary<string, string>
                    {
                        { "AppTitle", "Gamma Pro" },
                        { "ColorAdjustment", "Color Adjustment" },
                        { "Channels", "Channels" },
                        { "LutPreview", "LUT Preview" },
                        { "Gamma", "Gamma" },
                        { "Brightness", "Brightness" },
                        { "Contrast", "Contrast" },
                        { "Linked", "Linked" },
                        { "Red", "Red" },
                        { "Green", "Green" },
                        { "Blue", "Blue" },
                        { "Monitor", "Monitor" },
                        { "ApplyTo", "Apply to" },
                        { "Display", "Display" },
                        { "Profiles", "Profiles" },
                        { "ColorProfile", "Color profile" },
                        { "Hotkey", "Hotkey" },
                        { "Unassigned", "Unassigned" },
                        { "Recording", "Recording" },
                        { "Save", "Save" },
                        { "SaveAs", "New" },
                        { "Delete", "Delete" },
                        { "Reset", "Reset" },
                        { "About", "About" },
                        { "Hide", "Hide" },
                        { "Exit", "Exit" },
                        { "Settings", "Settings" },
                        { "RestoreDefaults", "Restore defaults" },
                        { "Ready", "Ready" },
                        { "Debug", "Debug" },
                        { "English", "English" },
                        { "SimplifiedChinese", "简体中文" },
                        { "TraditionalChinese", "繁體中文" },
                        { "AboutTitle", "About {0}" },
                        { "AboutBy", "By: {0}" },
                        { "AboutLicense", "Under GPL v3" },
                        { "AboutThanks", "Special thanks to {0}!" },
                        { "AboutSource", "Source: {0}" },
                        { "InvalidInputTitle", "Invalid input" },
                        { "HotkeyErrorTitle", "Hotkey error" },
                        { "NormalEditBlockedTitle", "Normal cannot be edited" },
                        { "NormalEditBlockedMessage", "Normal cannot save name or color adjustments. Use New to create a custom profile. Any hotkey change has been saved." },
                        { "UnsupportedRangeTitle", "Range not supported" },
                        { "UnsupportedRangeMessage", "This gamma, brightness, and contrast combination is outside the range supported by the selected display. Gamma Pro has restored the last successfully applied setting." },
                        { "ConfigErrorTitle", "Configuration error" },
                        { "ConfigErrorMessage", "Gamma Pro encountered a configuration error." },
                        { "NoMonitorsDetectedShort", "No monitors detected" },
                        { "NoMonitorsDetected", "No monitors detected." },
                        { "UnknownMonitor", "Unknown monitor" },
                        { "AppliedTo", "Applied to {0}." },
                        { "EnterNumericValue", "Enter a numeric value." },
                        { "BrightnessRangeError", "Brightness must be between -50 and 50." },
                        { "GammaRangeError", "Gamma must be between 0.20 and 4.45." },
                        { "ContrastRangeError", "Contrast must be between 0.20 and 5.00." },
                        { "NoMonitorSelected", "No monitor selected." },
                        { "ApplyFailed", "Apply failed." },
                        { "HotkeyCleared", "Hotkey cleared." },
                        { "HotkeyRecorded", "Hotkey recorded." },
                        { "InvalidInputFallback", "Invalid input." },
                        { "InvalidHotkeyFallback", "Invalid hotkey." },
                        { "NoProfileSelected", "No profile is selected." },
                        { "SavedNormalHotkey", "Saved Normal hotkey." },
                        { "SavedProfile", "Saved profile \"{0}\"." },
                        { "CreatedProfile", "Created profile \"{0}\"." },
                        { "DeletedProfile", "Deleted profile \"{0}\"." },
                        { "NormalCannotBeDeleted", "Normal cannot be deleted." },
                        { "SelectedProfileMissing", "Selected profile no longer exists." },
                        { "ProfileNamesMustBeUnique", "Profile names must be unique." },
                        { "HotkeyDuplicateProfile", "Hotkey is already assigned to another Gamma Pro profile." },
                        { "NewProfileName", "New Profile" },
                        { "NewProfileNameWithIndex", "New Profile {0}" },
                        { "NewShortProfileNameWithIndex", "New {0}" },
                        { "ProfileNameEmpty", "Profile name cannot be empty." },
                        { "ProfileNameTooLong", "Profile name must not exceed 32 UTF-8 bytes." },
                        { "ReservedAppShortcutHotkey", "Gamma Pro shortcuts cannot be assigned as profile hotkeys." },
                        { "HotkeyKeyInvalid", "Hotkey key must be a Windows virtual-key name." },
                        { "HotkeyNeedsNonModifier", "Hotkey must include one non-modifier key." },
                        { "HotkeyEscReserved", "Esc is reserved for canceling hotkey recording." },
                        { "HotkeyRequiresModifierRule", "Hotkeys without modifiers are allowed only for F1 through F24, media keys, browser keys, launch keys, and Pause." },
                        { "CommonEditingShortcutHotkey", "Common editing shortcuts cannot be assigned as profile hotkeys." },
                        { "HotkeyModifierInvalid", "Hotkey modifier must be Ctrl, Alt, Shift, or Win." },
                        { "SavedHotkeyDuplicatesAnotherProfile", "Hotkey duplicates another profile." },
                        { "RegisterHotkeyFailed", "{0} failed." },
                        { "RegisterHotkeyFailedWithCode", "{0} failed with Win32 error {1}: {2}" },
                        { "ConfigCreated", "Created portable config." },
                        { "ConfigLoaded", "Loaded portable config." },
                        { "ConfigRepaired", "Repaired portable config." },
                        { "ConfigRecovered", "Invalid config was renamed to {0}; created a fresh portable config." },
                        { "ConfigCannotWrite", "Gamma Pro cannot write {0}: {1}" },
                        { "ConfigCannotUpdate", "Gamma Pro cannot update the configuration file: {0}" },
                        { "ConfigCannotPreserveInvalid", "Gamma Pro could not preserve the invalid configuration file. {0}" },
                        { "ConfigSkippedDuplicateNormal", "Skipped duplicate Normal profile." },
                        { "ConfigRepairedNormalColorSettings", "Repaired Normal profile color settings." },
                        { "ConfigNoProfilesArray", "Config did not contain a profiles array." },
                        { "ConfigCreatedMissingNormal", "Created missing Normal profile." },
                        { "ConfigCreatedDefaultProfileSet", "Created default profile set." },
                        { "ConfigDetectedLanguage", "Detected language setting." },
                        { "ConfigRepairedInvalidLanguage", "Repaired invalid language setting." },
                        { "ConfigSkippedNullProfile", "Skipped null profile." }
                    }
                },
                {
                    AppConfig.LanguageSimplifiedChinese,
                    new Dictionary<string, string>
                    {
                        { "AppTitle", "Gamma Pro" },
                        { "ColorAdjustment", "颜色调整" },
                        { "Channels", "通道" },
                        { "LutPreview", "LUT 预览" },
                        { "Gamma", "伽马" },
                        { "Brightness", "亮度" },
                        { "Contrast", "对比度" },
                        { "Linked", "联动" },
                        { "Red", "红色" },
                        { "Green", "绿色" },
                        { "Blue", "蓝色" },
                        { "Monitor", "显示器" },
                        { "ApplyTo", "应用到" },
                        { "Display", "显示器" },
                        { "Profiles", "配置文件" },
                        { "ColorProfile", "颜色配置" },
                        { "Hotkey", "快捷键" },
                        { "Unassigned", "未分配" },
                        { "Recording", "录制中" },
                        { "Save", "保存" },
                        { "SaveAs", "新建" },
                        { "Delete", "删除" },
                        { "Reset", "重置" },
                        { "About", "关于" },
                        { "Hide", "隐藏" },
                        { "Exit", "退出" },
                        { "Settings", "设置" },
                        { "RestoreDefaults", "恢复默认" },
                        { "Ready", "就绪" },
                        { "Debug", "调试" },
                        { "English", "英语" },
                        { "SimplifiedChinese", "简体中文" },
                        { "TraditionalChinese", "繁體中文" },
                        { "AboutTitle", "关于 {0}" },
                        { "AboutBy", "作者：{0}" },
                        { "AboutLicense", "采用 GPL v3 许可证" },
                        { "AboutThanks", "特别感谢 {0}！" },
                        { "AboutSource", "源代码：{0}" },
                        { "InvalidInputTitle", "输入无效" },
                        { "HotkeyErrorTitle", "快捷键错误" },
                        { "NormalEditBlockedTitle", "无法编辑 Normal" },
                        { "NormalEditBlockedMessage", "Normal 不能保存名称或颜色调整。请使用“新建”创建新的配置文件。任何快捷键更改已保存。" },
                        { "UnsupportedRangeTitle", "范围不受支持" },
                        { "UnsupportedRangeMessage", "当前伽马、亮度和对比度组合超出了所选显示器支持的范围。Gamma Pro 已恢复上一次成功应用的设置。" },
                        { "ConfigErrorTitle", "配置错误" },
                        { "ConfigErrorMessage", "Gamma Pro 遇到配置错误。" },
                        { "NoMonitorsDetectedShort", "未检测到显示器" },
                        { "NoMonitorsDetected", "未检测到显示器。" },
                        { "UnknownMonitor", "未知显示器" },
                        { "AppliedTo", "已应用到 {0}。" },
                        { "EnterNumericValue", "请输入数字。" },
                        { "BrightnessRangeError", "亮度必须介于 -50 和 50 之间。" },
                        { "GammaRangeError", "伽马必须介于 0.20 和 4.45 之间。" },
                        { "ContrastRangeError", "对比度必须介于 0.20 和 5.00 之间。" },
                        { "NoMonitorSelected", "未选择显示器。" },
                        { "ApplyFailed", "应用失败。" },
                        { "HotkeyCleared", "已清除快捷键。" },
                        { "HotkeyRecorded", "已录制快捷键。" },
                        { "InvalidInputFallback", "输入无效。" },
                        { "InvalidHotkeyFallback", "快捷键无效。" },
                        { "NoProfileSelected", "未选择配置文件。" },
                        { "SavedNormalHotkey", "已保存 Normal 的快捷键。" },
                        { "SavedProfile", "已保存配置文件“{0}”。" },
                        { "CreatedProfile", "已创建配置文件“{0}”。" },
                        { "DeletedProfile", "已删除配置文件“{0}”。" },
                        { "NormalCannotBeDeleted", "Normal 不能删除。" },
                        { "SelectedProfileMissing", "所选配置文件已不存在。" },
                        { "ProfileNamesMustBeUnique", "配置文件名称不能重复。" },
                        { "HotkeyDuplicateProfile", "该快捷键已分配给另一个 Gamma Pro 配置文件。" },
                        { "NewProfileName", "新配置" },
                        { "NewProfileNameWithIndex", "新配置 {0}" },
                        { "NewShortProfileNameWithIndex", "新 {0}" },
                        { "ProfileNameEmpty", "配置文件名称不能为空。" },
                        { "ProfileNameTooLong", "配置文件名称不能超过 32 个 UTF-8 字节。" },
                        { "ReservedAppShortcutHotkey", "Gamma Pro 的快捷键不能分配给配置文件。" },
                        { "HotkeyKeyInvalid", "快捷键按键必须是 Windows 虚拟键名称。" },
                        { "HotkeyNeedsNonModifier", "快捷键必须包含一个非修饰键。" },
                        { "HotkeyEscReserved", "Esc 已保留用于取消快捷键录制。" },
                        { "HotkeyRequiresModifierRule", "无修饰键快捷键仅允许 F1 到 F24、媒体键、浏览器键、启动键和 Pause。" },
                        { "CommonEditingShortcutHotkey", "常见编辑快捷键不能分配给配置文件。" },
                        { "HotkeyModifierInvalid", "快捷键修饰键必须是 Ctrl、Alt、Shift 或 Win。" },
                        { "SavedHotkeyDuplicatesAnotherProfile", "快捷键与另一个配置文件重复。" },
                        { "RegisterHotkeyFailed", "{0} 注册失败。" },
                        { "RegisterHotkeyFailedWithCode", "{0} 注册失败，Win32 错误 {1}：{2}" },
                        { "ConfigCreated", "已创建便携配置。" },
                        { "ConfigLoaded", "已加载便携配置。" },
                        { "ConfigRepaired", "已修复便携配置。" },
                        { "ConfigRecovered", "无效配置已重命名为 {0}；已创建新的便携配置。" },
                        { "ConfigCannotWrite", "Gamma Pro 无法写入 {0}：{1}" },
                        { "ConfigCannotUpdate", "Gamma Pro 无法更新配置文件：{0}" },
                        { "ConfigCannotPreserveInvalid", "Gamma Pro 无法保留无效配置文件。{0}" },
                        { "ConfigSkippedDuplicateNormal", "已跳过重复的 Normal 配置文件。" },
                        { "ConfigRepairedNormalColorSettings", "已修复 Normal 配置文件的颜色设置。" },
                        { "ConfigNoProfilesArray", "配置未包含配置文件数组。" },
                        { "ConfigCreatedMissingNormal", "已创建缺失的 Normal 配置文件。" },
                        { "ConfigCreatedDefaultProfileSet", "已创建默认配置文件集。" },
                        { "ConfigDetectedLanguage", "已检测语言设置。" },
                        { "ConfigRepairedInvalidLanguage", "已修复无效的语言设置。" },
                        { "ConfigSkippedNullProfile", "已跳过空配置文件。" }
                    }
                },
                {
                    AppConfig.LanguageTraditionalChinese,
                    new Dictionary<string, string>
                    {
                        { "AppTitle", "Gamma Pro" },
                        { "ColorAdjustment", "色彩調整" },
                        { "Channels", "通道" },
                        { "LutPreview", "LUT 預覽" },
                        { "Gamma", "伽瑪" },
                        { "Brightness", "亮度" },
                        { "Contrast", "對比度" },
                        { "Linked", "連動" },
                        { "Red", "紅色" },
                        { "Green", "綠色" },
                        { "Blue", "藍色" },
                        { "Monitor", "顯示器" },
                        { "ApplyTo", "套用到" },
                        { "Display", "顯示器" },
                        { "Profiles", "設定檔" },
                        { "ColorProfile", "色彩設定檔" },
                        { "Hotkey", "快捷鍵" },
                        { "Unassigned", "未指定" },
                        { "Recording", "錄製中" },
                        { "Save", "儲存" },
                        { "SaveAs", "新增" },
                        { "Delete", "刪除" },
                        { "Reset", "重設" },
                        { "About", "關於" },
                        { "Hide", "隱藏" },
                        { "Exit", "結束" },
                        { "Settings", "設定" },
                        { "RestoreDefaults", "還原預設" },
                        { "Ready", "就緒" },
                        { "Debug", "偵錯" },
                        { "English", "英文" },
                        { "SimplifiedChinese", "简体中文" },
                        { "TraditionalChinese", "繁體中文" },
                        { "AboutTitle", "關於 {0}" },
                        { "AboutBy", "作者：{0}" },
                        { "AboutLicense", "採用 GPL v3 授權" },
                        { "AboutThanks", "特別感謝 {0}！" },
                        { "AboutSource", "原始碼：{0}" },
                        { "InvalidInputTitle", "輸入無效" },
                        { "HotkeyErrorTitle", "快捷鍵錯誤" },
                        { "NormalEditBlockedTitle", "無法編輯 Normal" },
                        { "NormalEditBlockedMessage", "Normal 不能儲存名稱或色彩調整。請使用「新增」建立新的設定檔。任何快捷鍵變更已儲存。" },
                        { "UnsupportedRangeTitle", "範圍不受支援" },
                        { "UnsupportedRangeMessage", "目前的伽瑪、亮度和對比度組合超出了所選顯示器支援的範圍。Gamma Pro 已還原上一次成功套用的設定。" },
                        { "ConfigErrorTitle", "設定錯誤" },
                        { "ConfigErrorMessage", "Gamma Pro 發生設定錯誤。" },
                        { "NoMonitorsDetectedShort", "未偵測到顯示器" },
                        { "NoMonitorsDetected", "未偵測到顯示器。" },
                        { "UnknownMonitor", "未知顯示器" },
                        { "AppliedTo", "已套用到 {0}。" },
                        { "EnterNumericValue", "請輸入數字。" },
                        { "BrightnessRangeError", "亮度必須介於 -50 和 50 之間。" },
                        { "GammaRangeError", "伽瑪必須介於 0.20 和 4.45 之間。" },
                        { "ContrastRangeError", "對比度必須介於 0.20 和 5.00 之間。" },
                        { "NoMonitorSelected", "未選擇顯示器。" },
                        { "ApplyFailed", "套用失敗。" },
                        { "HotkeyCleared", "已清除快捷鍵。" },
                        { "HotkeyRecorded", "已錄製快捷鍵。" },
                        { "InvalidInputFallback", "輸入無效。" },
                        { "InvalidHotkeyFallback", "快捷鍵無效。" },
                        { "NoProfileSelected", "未選擇設定檔。" },
                        { "SavedNormalHotkey", "已儲存 Normal 的快捷鍵。" },
                        { "SavedProfile", "已儲存設定檔「{0}」。" },
                        { "CreatedProfile", "已建立設定檔「{0}」。" },
                        { "DeletedProfile", "已刪除設定檔「{0}」。" },
                        { "NormalCannotBeDeleted", "Normal 不能刪除。" },
                        { "SelectedProfileMissing", "所選設定檔已不存在。" },
                        { "ProfileNamesMustBeUnique", "設定檔名稱不能重複。" },
                        { "HotkeyDuplicateProfile", "該快捷鍵已指定給另一個 Gamma Pro 設定檔。" },
                        { "NewProfileName", "新設定檔" },
                        { "NewProfileNameWithIndex", "新設定檔 {0}" },
                        { "NewShortProfileNameWithIndex", "新 {0}" },
                        { "ProfileNameEmpty", "設定檔名稱不能空白。" },
                        { "ProfileNameTooLong", "設定檔名稱不能超過 32 個 UTF-8 位元組。" },
                        { "ReservedAppShortcutHotkey", "Gamma Pro 的快捷鍵不能指定給設定檔。" },
                        { "HotkeyKeyInvalid", "快捷鍵按鍵必須是 Windows 虛擬鍵名稱。" },
                        { "HotkeyNeedsNonModifier", "快捷鍵必須包含一個非輔助按鍵。" },
                        { "HotkeyEscReserved", "Esc 已保留用於取消快捷鍵錄製。" },
                        { "HotkeyRequiresModifierRule", "無輔助鍵快捷鍵僅允許 F1 到 F24、媒體鍵、瀏覽器鍵、啟動鍵和 Pause。" },
                        { "CommonEditingShortcutHotkey", "常見編輯快捷鍵不能指定給設定檔。" },
                        { "HotkeyModifierInvalid", "快捷鍵輔助鍵必須是 Ctrl、Alt、Shift 或 Win。" },
                        { "SavedHotkeyDuplicatesAnotherProfile", "快捷鍵與另一個設定檔重複。" },
                        { "RegisterHotkeyFailed", "{0} 註冊失敗。" },
                        { "RegisterHotkeyFailedWithCode", "{0} 註冊失敗，Win32 錯誤 {1}：{2}" },
                        { "ConfigCreated", "已建立可攜設定。" },
                        { "ConfigLoaded", "已載入可攜設定。" },
                        { "ConfigRepaired", "已修復可攜設定。" },
                        { "ConfigRecovered", "無效設定已重新命名為 {0}；已建立新的可攜設定。" },
                        { "ConfigCannotWrite", "Gamma Pro 無法寫入 {0}：{1}" },
                        { "ConfigCannotUpdate", "Gamma Pro 無法更新設定檔：{0}" },
                        { "ConfigCannotPreserveInvalid", "Gamma Pro 無法保留無效設定檔。{0}" },
                        { "ConfigSkippedDuplicateNormal", "已略過重複的 Normal 設定檔。" },
                        { "ConfigRepairedNormalColorSettings", "已修復 Normal 設定檔的色彩設定。" },
                        { "ConfigNoProfilesArray", "設定未包含設定檔陣列。" },
                        { "ConfigCreatedMissingNormal", "已建立缺少的 Normal 設定檔。" },
                        { "ConfigCreatedDefaultProfileSet", "已建立預設設定檔集。" },
                        { "ConfigDetectedLanguage", "已偵測語言設定。" },
                        { "ConfigRepairedInvalidLanguage", "已修復無效的語言設定。" },
                        { "ConfigSkippedNullProfile", "已略過空設定檔。" }
                    }
                }
            };
        }
    }
}
